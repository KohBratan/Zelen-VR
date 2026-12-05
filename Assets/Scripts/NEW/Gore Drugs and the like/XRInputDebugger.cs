// XRInputDebugger.cs
// Runtime debugger for all XR input actions. Requires the Input System package (com.unity.inputsystem).
// Works with XRI 2.x / 3.x, OpenXR, Oculus/Meta, WindowsMR, SteamVR layouts, project-wide actions (Unity 6).
// Console output is Collapse-friendly by default: identical text per action, single uniform call stack.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

[DisallowMultipleComponent]
[AddComponentMenu("XR/Debug/XR Input Debugger")]
[DefaultExecutionOrder(-1000)]


public sealed class XRInputDebugger : MonoBehaviour
{

    [ContextMenu("Log unmapped actions (no resolved controls)")]
    public void LogUnmappedActions()
    {
        sb.Clear();
        sb.AppendLine("[XRInput] === unmapped / dead actions ===");
        int unmapped = 0, dead = 0;

        foreach (var e in rows)
        {
            var a = e.Action;

            // 1) No controls resolved at all.
            if (a.controls.Count == 0)
            {
                unmapped++;
                sb.AppendLine($"UNMAPPED  {e.Label}  [{a.type}, expects '{a.expectedControlType}']");
                if (a.bindings.Count == 0) sb.AppendLine("    no bindings defined");
                foreach (var b in a.bindings)
                {
                    if (b.isPartOfComposite) continue;
                    sb.AppendLine($"    path='{b.effectivePath}'  groups='{b.groups}'");
                }
                FlushIfBig();
                continue;
            }

            // 2) Mapped, but every control's device is disabled or untracked.
            bool anyAlive = false;
            foreach (var c in a.controls)
            {
                if (!c.device.enabled) continue;
                if (c.device is TrackedDevice td) continue;
                anyAlive = true;
                break;
            }
            if (!anyAlive)
            {
                dead++;
                sb.AppendLine($"DEAD      {e.Label}  bound to: {ControlsOf(a)}");
                FlushIfBig();
            }
        }

        sb.AppendLine($"=> {unmapped} unmapped, {dead} dead, out of {rows.Count} registered actions");
        Flush();
    }

    [ContextMenu("Log quiet actions (bound but never fired)")]
    public void LogQuietActions()
    {
        var s = new StringBuilder(4096);
        s.AppendLine("[XRInput] === actions with 0 events so far ===");
        foreach (var e in rows)
        {
            if (e.Events != 0) continue;
            s.AppendLine($"{e.Label}  enabled={e.Action.enabled}  controls={e.Action.controls.Count}  ({ControlsOf(e.Action)})");
        }
        Debug.Log(s.ToString(), this);
    }
    [Flags]
    public enum Phases { None = 0, Started = 1, Performed = 2, Canceled = 4, All = Started | Performed | Canceled }
    public enum ConsoleFormat { Collapsible, Detailed }
    public enum LogIdentity { Action, ActionAndPhase, ActionPhaseAndControl }

    [Header("Scope")]
    [Tooltip("Optional. Assets listed here get direct callbacks, can be auto-enabled, polled per frame and dumped with bindings. " +
             "Leave empty to rely purely on the global hook (which still sees every action).")]
    [SerializeField] private InputActionAsset[] assets = Array.Empty<InputActionAsset>();
    [Tooltip("Also pre-register Unity 6 project-wide actions and every InputActionAsset already loaded in memory.")]
    [SerializeField] private bool autoDiscoverAssets = true;
    [Tooltip("Ignore actions not bound to an XR device (keyboard/mouse/gamepad).")]
    [SerializeField] private bool xrActionsOnly = true;
    [Tooltip("Case-insensitive substring filter on 'Map/Action'. Empty = all. e.g. 'LeftHand', 'Trigger', 'Teleport'.")]
    [SerializeField] private string nameFilter = "";

    [Header("Console logging")]
    [SerializeField] private bool logToConsole = true;
    [SerializeField] private Phases logPhases = Phases.Performed | Phases.Canceled;
    [Tooltip("Collapsible = identical text per action so Unity's Collapse button groups + counts it. " +
             "Detailed = format with value/time/frame (will NOT collapse).")]
    [SerializeField] private ConsoleFormat consoleFormat = ConsoleFormat.Collapsible;
    [Tooltip("What counts as 'the same line'. Action = one row per action. " +
             "ActionAndPhase = one row per phase. ActionPhaseAndControl = also splits per hand/device.")]
    [SerializeField] private LogIdentity logIdentity = LogIdentity.Action;
    [SerializeField] private bool logControlAndDevice = true;
    [Tooltip("Read + log every action's value each frame. Very noisy; combine with nameFilter.")]
    [SerializeField] private bool logValuesEveryFrame = false;
    [SerializeField] private bool logOnlyChangedValues = true;
    [SerializeField] private float changeThreshold = 0.001f;
    [SerializeField] private bool logEnableDisable = false;
    [Tooltip("Log when an action's bindings re-resolve (controllers connecting / waking up).")]
    [SerializeField] private bool logBindingChanges = true;
    [SerializeField] private bool logDeviceChanges = true;
    [SerializeField] private bool warnUnboundActions = true;

    [Header("Behaviour")]
    [Tooltip("Enable actions from the assets above that are currently disabled. Restored on destroy.")]
    [SerializeField] private bool enableAssetActionsOnStart = true;
    [SerializeField] private bool developmentBuildsOnly = true;

    [Header("Game-view overlay (IMGUI = desktop/mirror view, not in-headset)")]
    [SerializeField] private bool showOverlay = true;
    [SerializeField] private Key overlayKey = Key.F1;
    [SerializeField] private Key muteKey = Key.F2;
    [SerializeField] private bool activeOnly = false;
    [SerializeField] private Rect overlayRect = new Rect(8, 8, 780, 430);
    [SerializeField, Range(9, 20)] private int fontSize = 12;

    // ---------------------------------------------------------------- state

    sealed class Entry
    {
        public InputAction Action;
        public string Label, Type;
        public bool Direct, ReadFailed, Bound;
        public object Value;
        public string ValueText = "-";
        public InputActionPhase Phase;
        public string ControlPath = "", Device = "";
        public float LastChange;
        public int Events;
    }

    readonly Dictionary<InputAction, Entry> map = new Dictionary<InputAction, Entry>();
    readonly List<Entry> rows = new List<Entry>();
    readonly List<InputAction> enabledByUs = new List<InputAction>();
    readonly HashSet<InputAction> ignored = new HashSet<InputAction>();
    readonly Dictionary<InputDevice, string> deviceNames = new Dictionary<InputDevice, string>();
    readonly Queue<string> logQueue = new Queue<string>();
    readonly StringBuilder sb = new StringBuilder(8192);

    Vector2 scroll;
    string search = "";
    bool muted, sortDirty, unboundChecked;
    float startRealtime;
    int totalEvents, styleSize = -1;
    GUIStyle rowStyle, headStyle;

    bool Active => !developmentBuildsOnly || Application.isEditor || Debug.isDebugBuild;

    // ---------------------------------------------------------------- lifecycle

    void OnEnable()
    {
        if (!Active) { enabled = false; return; }
        startRealtime = Time.realtimeSinceStartup;
        InputSystem.onActionChange += OnGlobalActionChange;
        InputSystem.onDeviceChange += OnDeviceChange;
        Rebuild();
    }

    void OnDisable()
    {
        InputSystem.onActionChange -= OnGlobalActionChange;
        InputSystem.onDeviceChange -= OnDeviceChange;
        foreach (var e in rows) if (e.Direct) Unsubscribe(e.Action);
        foreach (var a in enabledByUs) if (a.enabled) a.Disable();
        enabledByUs.Clear(); map.Clear(); rows.Clear(); ignored.Clear(); deviceNames.Clear();
        logQueue.Clear();
    }

    [ContextMenu("Rebuild / Re-scan actions")]
    public void Rebuild()
    {
        foreach (var e in rows) if (e.Direct) Unsubscribe(e.Action);
        map.Clear(); rows.Clear(); ignored.Clear();

        foreach (var asset in EnumerateAssets())
            foreach (var m in asset.actionMaps)
                foreach (var a in m.actions)
                    Register(a, true);

        sortDirty = true;
        if (logToConsole)
            Debug.Log($"[XRInput] watching {rows.Count} pre-registered actions + global hook for everything else. " +
                      $"{overlayKey} = overlay, {muteKey} = mute console.", this);
        LogDevices();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (overlayKey != Key.None && kb[overlayKey].wasPressedThisFrame) showOverlay = !showOverlay;
            if (muteKey != Key.None && kb[muteKey].wasPressedThisFrame)
            {
                muted = !muted;
                Debug.Log($"[XRInput] console logging {(muted ? "muted" : "resumed")}", this);
            }
        }

        if (showOverlay || logValuesEveryFrame) Sample();

        if (sortDirty) { rows.Sort((x, y) => string.CompareOrdinal(x.Label, y.Label)); sortDirty = false; }

        // Controllers usually connect a moment after startup, so check late to avoid false warnings.
        if (warnUnboundActions && !unboundChecked && Time.realtimeSinceStartup - startRealtime > 3f)
        {
            unboundChecked = true;
            WarnUnbound();
        }

        FlushLogQueue();
    }

    // ---------------------------------------------------------------- log queue (Collapse support)

    void Enqueue(string message)
    {
        if (logQueue.Count < 8192) logQueue.Enqueue(message);
    }

    // IMPORTANT: this must be the ONLY Debug.Log call for action events, and it must only be
    // called from Update(). Unity's Collapse keys on message + stack trace, so every event log
    // needs the exact same call stack: Update -> FlushLogQueue -> Debug.Log.
    void FlushLogQueue()
    {
        while (logQueue.Count > 0) Debug.Log(logQueue.Dequeue(), this);
    }

    // ---------------------------------------------------------------- registration

    IEnumerable<InputActionAsset> EnumerateAssets()
    {
        var seen = new HashSet<InputActionAsset>();
        if (assets != null)
            foreach (var a in assets) if (a != null && seen.Add(a)) yield return a;

        if (!autoDiscoverAssets) yield break;

        var pw = ProjectWideActions();
        if (pw != null && seen.Add(pw)) yield return pw;

        foreach (var a in Resources.FindObjectsOfTypeAll<InputActionAsset>())
            if (a != null && a.hideFlags == HideFlags.None && seen.Add(a)) yield return a;
    }

    // Reflection so this compiles on Input System versions without project-wide actions.
    static InputActionAsset ProjectWideActions()
    {
        try
        {
            var p = typeof(InputSystem).GetProperty("actions",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            return p?.GetValue(null) as InputActionAsset;
        }
        catch { return null; }
    }

    Entry Register(InputAction a, bool direct)
    {
        if (a == null) return null;
        if (map.TryGetValue(a, out var e))
        {
            if (direct && !e.Direct) { Subscribe(a); e.Direct = true; }
            return e;
        }

        var label = LabelOf(a);
        if (!PassesNameFilter(label)) return null;

        e = new Entry
        {
            Action = a,
            Label = label,
            Direct = direct,
            Type = $"{a.type}/{a.expectedControlType}",
            Phase = a.phase,
            Bound = a.controls.Count > 0
        };
        if (direct) Subscribe(a);
        map.Add(a, e); rows.Add(e); sortDirty = true;

        if (direct && enableAssetActionsOnStart && !a.enabled) { a.Enable(); enabledByUs.Add(a); }
        return e;
    }

    static string LabelOf(InputAction a) => a.actionMap != null ? $"{a.actionMap.name}/{a.name}" : a.name;
    void Subscribe(InputAction a) { a.started += OnDirect; a.performed += OnDirect; a.canceled += OnDirect; }
    void Unsubscribe(InputAction a) { a.started -= OnDirect; a.performed -= OnDirect; a.canceled -= OnDirect; }

    // ---------------------------------------------------------------- events

    void OnDirect(InputAction.CallbackContext ctx)
    {
        if (!map.TryGetValue(ctx.action, out var e)) return;
        object v;
        try { v = ctx.ReadValueAsObject(); } catch { v = SafeRead(e); }
        HandlePhase(e, ctx.phase, ctx.control, v, ctx.time);
    }

    void OnGlobalActionChange(object obj, InputActionChange change)
    {
        if (obj is InputAction a)
        {
            switch (change)
            {
                case InputActionChange.ActionStarted:
                case InputActionChange.ActionPerformed:
                case InputActionChange.ActionCanceled:
                    HandleGlobalPhase(a, change);
                    break;

                case InputActionChange.BoundControlsChanged:
                    ignored.Remove(a); // may have become an XR action now
                    if (logBindingChanges && map.TryGetValue(a, out var b))
                    {
                        b.Bound = a.controls.Count > 0;
                        Debug.Log($"[XRInput] {b.Label} bindings re-resolved -> {ControlsOf(a)}", this);
                    }
                    break;

                case InputActionChange.ActionEnabled:
                case InputActionChange.ActionDisabled:
                    if (logEnableDisable && map.TryGetValue(a, out var d))
                        Debug.Log($"[XRInput] {d.Label} {change}", this);
                    break;
            }
        }
        else if (obj is InputActionMap m && logEnableDisable &&
                 (change == InputActionChange.ActionMapEnabled || change == InputActionChange.ActionMapDisabled))
        {
            Debug.Log($"[XRInput] map '{m.name}' {change}", this);
        }
    }

    void HandleGlobalPhase(InputAction a, InputActionChange change)
    {
        if (map.TryGetValue(a, out var e) && e.Direct) return; // direct callback already reports it
        if (ignored.Contains(a)) return;

        if (e == null)
        {
            if (xrActionsOnly && !LooksLikeXR(a)) { ignored.Add(a); return; }
            e = Register(a, false);
            if (e == null) { ignored.Add(a); return; }
        }

        var phase = change == InputActionChange.ActionStarted ? InputActionPhase.Started
                  : change == InputActionChange.ActionPerformed ? InputActionPhase.Performed
                  : InputActionPhase.Canceled;

        HandlePhase(e, phase, a.activeControl, SafeRead(e), Time.realtimeSinceStartup);
    }

    void HandlePhase(Entry e, InputActionPhase phase, InputControl control, object value, double time)
    {
        e.Phase = phase;
        e.Value = value;
        e.ValueText = Fmt(value);
        e.LastChange = Time.realtimeSinceStartup;
        e.Bound = e.Action.controls.Count > 0;
        e.Events++; totalEvents++;

        var c = control != null ? control : e.Action.activeControl;
        if (c != null) { e.ControlPath = c.path; e.Device = DescribeDevice(c.device); }

        if (!logToConsole || muted || !PhaseEnabled(phase)) return;

        Enqueue(consoleFormat == ConsoleFormat.Collapsible
            ? BuildStable(e, phase)
            : BuildDetailed(e, phase, time));
    }

    void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        deviceNames.Clear();
        if (!logDeviceChanges || !logToConsole || muted) return;
        if (xrActionsOnly && !IsXRDevice(device)) return;

        switch (change)
        {
            case InputDeviceChange.Added:
            case InputDeviceChange.Removed:
            case InputDeviceChange.Disconnected:
            case InputDeviceChange.Reconnected:
            case InputDeviceChange.Enabled:
            case InputDeviceChange.Disabled:
            case InputDeviceChange.ConfigurationChanged:
                Enqueue($"[XRInput] device {change}: {DescribeDevice(device)} (layout={device.layout})");
                break;
        }
    }

    // ---------------------------------------------------------------- message builders

    // Nothing in here may vary between repeats: no value, no time, no frame, no counters.
    // That is what makes Unity's Collapse button group and count these lines.
    string BuildStable(Entry e, InputActionPhase phase)
    {
        sb.Clear();
        sb.Append("[XRInput] ").Append(e.Label);
        if (logIdentity != LogIdentity.Action)
            sb.Append(' ').Append(phase.ToString().ToUpperInvariant());
        sb.Append("  type=").Append(e.Type);
        if (logIdentity == LogIdentity.ActionPhaseAndControl && logControlAndDevice)
            sb.Append("  control=").Append(e.ControlPath).Append("  device=").Append(e.Device);
        return sb.ToString();
    }

    string BuildDetailed(Entry e, InputActionPhase phase, double time)
    {
        sb.Clear();
        sb.Append("[XRInput] ").Append(e.Label)
          .Append(' ').Append(phase.ToString().ToUpperInvariant())
          .Append("  value=").Append(e.ValueText)
          .Append("  type=").Append(e.Type);
        if (logControlAndDevice)
            sb.Append("  control=").Append(e.ControlPath).Append("  device=").Append(e.Device);
        sb.Append("  t=").Append(time.ToString("F3", CultureInfo.InvariantCulture))
          .Append("  frame=").Append(Time.frameCount);
        if (!e.Bound) sb.Append("  (NO BOUND CONTROLS)");
        return sb.ToString();
    }

    // ---------------------------------------------------------------- sampling

    void Sample()
    {
        float now = Time.realtimeSinceStartup;
        for (int i = 0; i < rows.Count; i++)
        {
            var e = rows[i];
            var v = SafeRead(e);
            bool changed = !Same(e.Value, v, changeThreshold);
            if (changed) { e.Value = v; e.ValueText = Fmt(v); e.LastChange = now; }
            e.Phase = e.Action.phase;
            e.Bound = e.Action.controls.Count > 0;

            if (logValuesEveryFrame && logToConsole && !muted &&
                (!logOnlyChangedValues || changed) && PassesNameFilter(e.Label))
            {
                Enqueue(consoleFormat == ConsoleFormat.Collapsible
                    ? BuildStable(e, e.Phase)
                    : BuildDetailed(e, e.Phase, now));
            }
        }
    }

    object SafeRead(Entry e)
    {
        if (e.ReadFailed) return e.Value;
        try { return e.Action.ReadValueAsObject(); }
        catch { e.ReadFailed = true; return null; } // e.g. unsupported value format
    }

    void WarnUnbound()
    {
        var bad = rows.Where(r => r.Action.controls.Count == 0).Select(r => r.Label).ToList();
        if (bad.Count == 0) return;
        Debug.LogWarning($"[XRInput] {bad.Count} action(s) have NO bound controls. Usually: controllers not connected/tracked, " +
                         "wrong interaction profile, or a binding mask filtering everything out.\n  " +
                         string.Join("\n  ", bad), this);
    }

    // ---------------------------------------------------------------- dumps (also available via inspector ⋮ menu)

    [ContextMenu("Log XR devices")]
    public void LogDevices()
    {
        sb.Clear();
        sb.AppendLine("[XRInput] === devices ===");
        foreach (var d in InputSystem.devices)
        {
            bool xr = IsXRDevice(d);
            if (xrActionsOnly && !xr) continue;
            sb.AppendLine($"{(xr ? "XR  " : "    ")}{DescribeDevice(d)}  layout={d.layout}  class={d.description.deviceClass}  " +
                          $"enabled={d.enabled}  usages=[{string.Join(",", d.usages)}]  controls={d.allControls.Count}");
            if (d is TrackedDevice td)
                sb.AppendLine($"       tracked={td.isTracked.ReadValue()}  pos={Fmt(td.devicePosition.ReadValue())}  rot={Fmt(td.deviceRotation.ReadValue())}");
            FlushIfBig();
        }
        Flush();
    }

    [ContextMenu("Log XR device controls + current values")]
    public void LogDeviceControls()
    {
        sb.Clear();
        sb.AppendLine("[XRInput] === raw XR control values ===");
        foreach (var d in InputSystem.devices)
        {
            if (!IsXRDevice(d)) continue;
            sb.AppendLine($"-- {DescribeDevice(d)}");
            foreach (var c in d.allControls)
            {
                if (c is ButtonControl || c is AxisControl || c is Vector2Control || c is Vector3Control ||
                    c is QuaternionControl || c is IntegerControl || c is DpadControl)
                {
                    object v = null;
                    try { v = c.ReadValueAsObject(); } catch { }
                    sb.AppendLine($"   {c.path} = {Fmt(v)}");
                }
                FlushIfBig();
            }
        }
        Flush();
    }

    [ContextMenu("Log all actions + bindings")]
    public void LogBindings()
    {
        sb.Clear();
        sb.AppendLine($"[XRInput] === bindings ({rows.Count} actions) ===");
        foreach (var e in rows)
        {
            var a = e.Action;
            sb.AppendLine($"{e.Label}  [{a.type}, expects '{a.expectedControlType}']  enabled={a.enabled}  phase={a.phase}  controls={a.controls.Count}");
            for (int i = 0; i < a.bindings.Count; i++)
            {
                var b = a.bindings[i];
                sb.AppendLine($"    #{i} path='{b.path}' effective='{b.effectivePath}' groups='{b.groups}'" +
                              (b.isComposite ? " [composite]" : "") + (b.isPartOfComposite ? " [part]" : ""));
            }
            if (a.controls.Count > 0) sb.AppendLine("    resolved: " + ControlsOf(a));
            FlushIfBig();
        }
        Flush();
    }

    [ContextMenu("Log live value snapshot")]
    public void LogSnapshot() => Debug.Log(GetLiveReport(), this);

    [ContextMenu("Log per-action event counts")]
    public void LogEventCounts()
    {
        var s = new StringBuilder(4096);
        s.AppendLine("[XRInput] === event counts ===");
        foreach (var e in rows.OrderByDescending(r => r.Events))
            if (e.Events > 0) s.AppendLine($"{e.Events,7}  {e.Label}  last={e.ValueText}  {e.Device}");
        Debug.Log(s.ToString(), this);
    }

    /// <summary>Plain-text live table. Feed this to a TextMeshPro text for an in-headset panel.</summary>
    public string GetLiveReport()
    {
        var s = new StringBuilder(4096);
        s.AppendLine($"XR INPUT  actions:{rows.Count}  events:{totalEvents}");
        foreach (var e in rows)
        {
            if (!Visible(e)) continue;
            s.AppendLine($"{e.Label,-46} {e.ValueText,-24} {e.Phase,-9} {e.Device}");
        }
        return s.ToString();
    }

    static string ControlsOf(InputAction a) =>
        a.controls.Count == 0 ? "<none>" : string.Join(", ", a.controls.Select(c => c.path));

    void FlushIfBig() { if (sb.Length > 8000) Flush(); }
    void Flush() { if (sb.Length > 0) { Debug.Log(sb.ToString(), this); sb.Clear(); } }

    // ---------------------------------------------------------------- overlay

    void EnsureStyles()
    {
        if (rowStyle != null && styleSize == fontSize) return;
        styleSize = fontSize;
        rowStyle = new GUIStyle(GUI.skin.label) { fontSize = fontSize, wordWrap = false, clipping = TextClipping.Clip };
        headStyle = new GUIStyle(rowStyle) { fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        if (!showOverlay || rows.Count == 0) return;
        EnsureStyles();

        var r = overlayRect;
        r.width = Mathf.Max(200, Mathf.Min(r.width, Screen.width - r.x - 4));
        r.height = Mathf.Max(120, Mathf.Min(r.height, Screen.height - r.y - 4));

        GUILayout.BeginArea(r, GUI.skin.box);
        GUILayout.Label($"XR INPUT DEBUG   actions:{rows.Count}   events:{totalEvents}   " +
                        $"console:{(logToConsole && !muted ? "ON" : "OFF")}   {overlayKey}=hide  {muteKey}=mute", headStyle);

        GUILayout.BeginHorizontal();
        GUILayout.Label("filter", rowStyle, GUILayout.Width(38));
        search = GUILayout.TextField(search, GUILayout.Width(170));
        activeOnly = GUILayout.Toggle(activeOnly, "active only", GUILayout.Width(90));
        logValuesEveryFrame = GUILayout.Toggle(logValuesEveryFrame, "log values", GUILayout.Width(90));
        if (GUILayout.Button("devices", GUILayout.Width(70))) LogDevices();
        if (GUILayout.Button("controls", GUILayout.Width(70))) LogDeviceControls();
        if (GUILayout.Button("bindings", GUILayout.Width(70))) LogBindings();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("MAP/ACTION", headStyle, GUILayout.Width(250));
        GUILayout.Label("VALUE", headStyle, GUILayout.Width(165));
        GUILayout.Label("PHASE", headStyle, GUILayout.Width(75));
        GUILayout.Label("DEVICE / CONTROL", headStyle);
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll);
        float now = Time.realtimeSinceStartup;
        foreach (var e in rows) if (Visible(e)) DrawRow(e, now);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    void DrawRow(Entry e, float now)
    {
        var old = GUI.color;
        GUI.color = !e.Bound ? new Color(1f, 0.55f, 0.45f)
                  : now - e.LastChange < 0.25f ? Color.yellow
                  : e.Action.enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f);

        GUILayout.BeginHorizontal();
        GUILayout.Label(e.Label, rowStyle, GUILayout.Width(250));
        GUILayout.Label(e.ValueText, rowStyle, GUILayout.Width(165));
        GUILayout.Label(e.Phase.ToString(), rowStyle, GUILayout.Width(75));
        GUILayout.Label(string.IsNullOrEmpty(e.ControlPath) ? e.Device : $"{e.Device}  {e.ControlPath}", rowStyle);
        GUILayout.EndHorizontal();

        GUI.color = old;
    }

    bool Visible(Entry e)
    {
        if (!string.IsNullOrEmpty(search) && e.Label.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) return false;
        if (activeOnly && !(e.Phase == InputActionPhase.Started || e.Phase == InputActionPhase.Performed || !IsDefault(e.Value)))
            return false;
        return true;
    }

    // ---------------------------------------------------------------- helpers

    bool PassesNameFilter(string label) =>
        string.IsNullOrEmpty(nameFilter) || label.IndexOf(nameFilter, StringComparison.OrdinalIgnoreCase) >= 0;

    bool PhaseEnabled(InputActionPhase p)
    {
        switch (p)
        {
            case InputActionPhase.Started: return (logPhases & Phases.Started) != 0;
            case InputActionPhase.Performed: return (logPhases & Phases.Performed) != 0;
            case InputActionPhase.Canceled: return (logPhases & Phases.Canceled) != 0;
            default: return false;
        }
    }

    static bool IsXRDevice(InputDevice d)
    {
        if (d == null) return false;
        if (d is TrackedDevice || d is XRController || d is XRHMD) return true;
        if (string.Equals(d.description.deviceClass, "XR", StringComparison.OrdinalIgnoreCase)) return true;
        return d.usages.Contains(CommonUsages.LeftHand) || d.usages.Contains(CommonUsages.RightHand);
    }

    static bool LooksLikeXR(InputAction a)
    {
        if (a.activeControl != null && IsXRDevice(a.activeControl.device)) return true;
        foreach (var c in a.controls) if (IsXRDevice(c.device)) return true;
        foreach (var b in a.bindings)
        {
            var p = b.effectivePath ?? b.path;
            if (string.IsNullOrEmpty(p)) continue;
            if (p.IndexOf("XR", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (p.IndexOf("{LeftHand}", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (p.IndexOf("{RightHand}", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    string DescribeDevice(InputDevice d)
    {
        if (d == null) return "<none>";
        if (deviceNames.TryGetValue(d, out var cached)) return cached;

        string hand = d.usages.Contains(CommonUsages.LeftHand) ? " [L]"
                    : d.usages.Contains(CommonUsages.RightHand) ? " [R]" : "";
        var name = $"{d.displayName}{hand}";
        deviceNames[d] = name;
        return name;
    }

    static bool IsDefault(object v)
    {
        switch (v)
        {
            case null: return true;
            case float f: return Mathf.Abs(f) < 0.0001f;
            case int i: return i == 0;
            case bool b: return !b;
            case Vector2 v2: return v2 == Vector2.zero;
            case Vector3 v3: return v3 == Vector3.zero;
            case Quaternion q: return q == Quaternion.identity;
            default: return false;
        }
    }

    static bool Same(object a, object b, float eps)
    {
        if (a is null) return b is null;
        if (b is null || a.GetType() != b.GetType()) return false;
        switch (a)
        {
            case float fa: return Mathf.Abs(fa - (float)b) <= eps;
            case Vector2 va: return (va - (Vector2)b).sqrMagnitude <= eps * eps;
            case Vector3 v3: return (v3 - (Vector3)b).sqrMagnitude <= eps * eps;
            case Quaternion qa: return Mathf.Abs(Quaternion.Dot(qa, (Quaternion)b)) >= 1f - eps;
            default: return a.Equals(b);
        }
    }

    static string Fmt(object v)
    {
        var c = CultureInfo.InvariantCulture;
        switch (v)
        {
            case null: return "-";
            case float f: return f.ToString("F3", c);
            case double d: return d.ToString("F3", c);
            case bool b: return b ? "true" : "false";
            case Vector2 p: return $"({p.x.ToString("F3", c)}, {p.y.ToString("F3", c)})";
            case Vector3 p: return $"({p.x.ToString("F3", c)}, {p.y.ToString("F3", c)}, {p.z.ToString("F3", c)})";
            case Quaternion q: return $"({q.x.ToString("F3", c)}, {q.y.ToString("F3", c)}, {q.z.ToString("F3", c)}, {q.w.ToString("F3", c)})";
            default: return v.ToString();
        }
    }
}