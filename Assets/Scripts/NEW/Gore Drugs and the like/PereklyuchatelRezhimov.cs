using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.EventSystems;

public class PereklyuchatelRezhimov : MonoBehaviour
{
    [Header("Панели режимов (включается ровно одна)")]
    public GameObject panelInventarya;
    public GameObject panelInstrumentov;

    [Header("Весь asset с действиями")]
    public InputActionAsset naborDeistvii;

    [Header("Карта и действия кнопок режимов")]
    public string imyaKarty = "XRI Right Interaction";
    public string imyaDeistviyaInventarya = "ModeInventory";
    public string imyaDeistviyaInstrumentov = "ModeTools";
    [SerializeField] private InputActionReference modeInventoryRef;
    [SerializeField] private InputActionReference modeToolsRef;

    [Header("Инвентарь (гасим режим поворота при переключении)")]
    public InventarDeystviy inventar;

    [Header("Что выключать, пока открыто любое меню (interactor'ы правой руки)")]
    public Behaviour[] komponentyZahvata;

    [Header("Повторное нажатие активной кнопки закрывает меню?")]
    public bool zakryvatPoVtornomuNazhatiyu = true;

    [Header("Авто-закрытие меню при выборе инструмента")]
    public bool zakryvatPriVyboreInstrumenta = true;

    // ==================== ДИАГНОСТИКА ====================
    [Header("ДИАГНОСТИКА (после починки выключить галочки)")]
    public bool logDiagnostika = true;
    public bool logVseDeistviyaPrimarySecondary = true;
    public bool logSyryeKnopkiUstroystv = true;
    public bool logKnopkiVsehUstroystv = false;   // мышь/клавиатура/геймпад тоже
    public bool logSlezhenieZaEnabled = true;
    public float intervalProverkiEnabled = 0.5f;

    const string TEG = "[VR-DIAG] ";

    private InputAction deistvieInventarya;
    private InputAction deistvieInstrumentov;
    private GameObject posledniyPrefab;

    private readonly List<InputAction> nablyudaemye = new List<InputAction>();
    private float taymerProverki;
    private bool? byloInvEnabled, byloToolsEnabled, byloKartyEnabled;

    void L(string tekst) { if (logDiagnostika) Debug.Log(TEG + tekst, this); }

    [ContextMenu("Диагностика: кратко")]
    void DampKratko()
    {
        var sb = new StringBuilder();
        foreach (var d in InputSystem.devices)
        {
            if (d is XRHMD) continue;
            if (!(d is XRController) && (d.layout ?? "").IndexOf("Vive", StringComparison.OrdinalIgnoreCase) < 0) continue;

            string u = string.Join(",", d.usages);
            string ruka = u.Contains("RightHand") ? "R" : (u.Contains("LeftHand") ? "L" : "НЕТ-РУКИ");
            sb.Append($"\n[{ruka}] isXRController={d is XRController} layout={d.layout} кнопки: ");
            foreach (var c in d.allControls)
                if (c is ButtonControl) sb.Append(c.name).Append('{').Append(string.Join("/", c.usages)).Append("} ");
        }
        L(sb.ToString());

        string[] puti =
        {
            "<XRController>{RightHand}/trigger",
            "*/{RightHand}/menu",
            "*{RightHand}/menu",
            "<XRInputV1::HTC::HTCViveControllerOpenXR>{RightHand}/menu",
            "<XRInputV1::HTC::HTCViveControllerOpenXR>{LeftHand}/menu",
            "<XRInputV1::HTC::HTCViveControllerOpenXR>{RightHand}/trackpadclicked",
        };
        var sb2 = new StringBuilder("ПУТИ: ");
        foreach (var p in puti)
        {
            int n = -1;
            try { n = InputSystem.FindControls(p).Count; } catch { }
            sb2.Append(n).Append("='").Append(p).Append("'  ");
        }
        L(sb2.ToString());
    }

    // ==================== AWAKE ====================
    void Awake()
    {
        L($"Awake на '{name}', activeInHierarchy={gameObject.activeInHierarchy}");

        // Оба меню скрыты до первого открытия.
        if (panelInventarya != null) panelInventarya.SetActive(false);
        if (panelInstrumentov != null) panelInstrumentov.SetActive(false);

        if (naborDeistvii == null)
        {
            Debug.LogWarning(TEG + "naborDeistvii не назначен!", this);
            return;
        }

        L($"asset='{naborDeistvii.name}' instanceID={naborDeistvii.GetEntityId()} карт={naborDeistvii.actionMaps.Count}");
        L("КАРТЫ В АССЕТЕ: " + string.Join(" | ", naborDeistvii.actionMaps.Select(m => m.name + (m.enabled ? "(on)" : "(off)"))));

        var karta = naborDeistvii.FindActionMap(imyaKarty);
        if (karta == null)
        {
            Debug.LogError(TEG + $"Карта '{imyaKarty}' НЕ найдена! Сравни со списком карт выше (в XRI 3.x карты переименованы).", this);
            foreach (var m in naborDeistvii.actionMaps)
                L($"  карта '{m.name}': " + string.Join(", ", m.actions.Select(a => a.name)));
            return;
        }

        L($"карта '{karta.name}' enabled={karta.enabled}, действий={karta.actions.Count}");
        L($"ДЕЙСТВИЯ КАРТЫ: " + string.Join(", ", karta.actions.Select(a => a.name)));

        deistvieInventarya = karta.FindAction(imyaDeistviyaInventarya);
        deistvieInstrumentov = karta.FindAction(imyaDeistviyaInstrumentov);

        if (deistvieInventarya == null)
            Debug.LogError(TEG + $"Действие '{imyaDeistviyaInventarya}' не найдено в карте '{karta.name}'.", this);
        if (deistvieInstrumentov == null)
            Debug.LogError(TEG + $"Действие '{imyaDeistviyaInstrumentov}' не найдено в карте '{karta.name}'.", this);

        OpisanieDeistviya(deistvieInventarya, imyaDeistviyaInventarya);
        OpisanieDeistviya(deistvieInstrumentov, imyaDeistviyaInstrumentov);
    }

    void OpisanieDeistviya(InputAction a, string metka)
    {
        if (a == null) return;

        L($"{metka}: {a.actionMap.name}/{a.name} type={a.type} expected='{a.expectedControlType}' " +
          $"enabled={a.enabled} mapEnabled={a.actionMap.enabled} bindings={a.bindings.Count} controls={a.controls.Count}");

        for (int i = 0; i < a.bindings.Count; i++)
        {
            var b = a.bindings[i];
            L($"   binding[{i}] path='{b.path}' effective='{b.effectivePath}' override='{b.overridePath}' " +
              $"groups='{b.groups}' interactions='{b.interactions}' processors='{b.processors}' " +
              $"composite={b.isComposite}/{b.isPartOfComposite}");
        }

        foreach (var c in a.controls)
            L($"   control: {c.path} (device={c.device?.displayName})");

        if (a.controls.Count == 0)
            Debug.LogWarning(TEG + $"{metka}: ни один контрол не привязан! Биндинг не разрешается — " +
                                 "проверь путь (<XRController>{RightHand}/primaryButton), Interaction Profiles в OpenXR " +
                                 "и не потерялся ли биндинг при переимпорте Starter Assets.", this);
    }

    // ==================== ENABLE / DISABLE ====================
    void OnEnable()
    {
        if (deistvieInventarya != null)
        {
            deistvieInventarya.started += LogStarted;
            deistvieInventarya.canceled += LogCanceled;
            deistvieInventarya.performed += NazhatieInventarya;
            deistvieInventarya.Enable();
            L($"'{imyaDeistviyaInventarya}' подписан + Enable(): enabled={deistvieInventarya.enabled}, map.enabled={deistvieInventarya.actionMap.enabled}");
        }

        if (deistvieInstrumentov != null)
        {
            deistvieInstrumentov.started += LogStarted;
            deistvieInstrumentov.canceled += LogCanceled;
            deistvieInstrumentov.performed += NazhatieInstrumenty;
            deistvieInstrumentov.Enable();
            L($"'{imyaDeistviyaInstrumentov}' подписан + Enable(): enabled={deistvieInstrumentov.enabled}, map.enabled={deistvieInstrumentov.actionMap.enabled}");
        }

        if (logVseDeistviyaPrimarySecondary) PodpiskaNaVseKnopki();

        if (logSyryeKnopkiUstroystv)
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            SpisokUstroystv();
        }

        ProverkaKlonovAsseta();
    }

    void OnDisable()
    {
        L("OnDisable — снимаю подписки");

        if (deistvieInventarya != null)
        {
            deistvieInventarya.started -= LogStarted;
            deistvieInventarya.canceled -= LogCanceled;
            deistvieInventarya.performed -= NazhatieInventarya;
        }
        if (deistvieInstrumentov != null)
        {
            deistvieInstrumentov.started -= LogStarted;
            deistvieInstrumentov.canceled -= LogCanceled;
            deistvieInstrumentov.performed -= NazhatieInstrumenty;
        }

        foreach (var a in nablyudaemye)
        {
            if (a == null) continue;
            a.started -= LogStarted;
            a.performed -= LogPerformed;
            a.canceled -= LogCanceled;
        }
        nablyudaemye.Clear();

        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    // подписка на ЛЮБОЕ действие, связанное с primary/secondary
    void PodpiskaNaVseKnopki()
    {
        if (naborDeistvii == null) return;

        foreach (var map in naborDeistvii.actionMaps)
            foreach (var act in map.actions)
            {
                if (act == deistvieInventarya || act == deistvieInstrumentov) continue;
                if (!InteresnoeDeistvie(act)) continue;

                act.started += LogStarted;
                act.performed += LogPerformed;
                act.canceled += LogCanceled;
                nablyudaemye.Add(act);

                L($"наблюдаю {map.name}/{act.name} enabled={act.enabled} map.enabled={map.enabled} " +
                  $"bindings=[{string.Join(" ; ", act.bindings.Select(b => b.effectivePath))}]");
            }
    }

    bool InteresnoeDeistvie(InputAction a)
    {
        if (a.name.IndexOf("primary", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (a.name.IndexOf("secondary", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (a.name.IndexOf("mode", StringComparison.OrdinalIgnoreCase) >= 0) return true;

        foreach (var b in a.bindings)
        {
            string p = (b.effectivePath ?? b.path ?? "");
            if (p.IndexOf("primaryButton", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (p.IndexOf("secondaryButton", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    void ProverkaKlonovAsseta()
    {
        if (naborDeistvii == null) return;
        foreach (var pi in FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
        {
            var ego = pi.actions;
            L($"PlayerInput на '{pi.gameObject.name}': asset='{(ego ? ego.name : "null")}' id={(ego ? ego.GetEntityId() : 0)} " +
              $"(наш id={naborDeistvii.GetEntityId()})");
            if (ego != null && ego.GetEntityId() != naborDeistvii.GetEntityId())
                Debug.LogWarning(TEG + "PlayerInput использует ДРУГОЙ экземпляр ассета (клон)! " +
                                       "Ты включаешь действия на оригинале, а работает копия — отсюда 'не регистрируется'.", this);
        }
    }

    // ==================== ЛОГИ CALLBACK'ОВ ====================
    string Imya(InputAction.CallbackContext ctx) => $"{ctx.action.actionMap?.name}/{ctx.action.name}";
    string Znachenie(InputAction.CallbackContext ctx)
    {
        try { return ctx.ReadValueAsObject()?.ToString() ?? "null"; }
        catch { return "<не читается>"; }
    }

    void LogStarted(InputAction.CallbackContext ctx) =>
        L($"STARTED   {Imya(ctx)} value={Znachenie(ctx)} control={ctx.control?.path} interaction={ctx.interaction?.GetType().Name ?? "-"}");

    void LogPerformed(InputAction.CallbackContext ctx) =>
        L($"PERFORMED {Imya(ctx)} value={Znachenie(ctx)} control={ctx.control?.path}");

    void LogCanceled(InputAction.CallbackContext ctx) =>
        L($"CANCELED  {Imya(ctx)} value={Znachenie(ctx)}");

    // ==================== СЫРЫЕ КНОПКИ УСТРОЙСТВ ====================
    bool InteresnoeUstroystvo(InputDevice d)
    {
        if (logKnopkiVsehUstroystv) return true;
        if (d is XRController) return true;                       // XRControllerWithRumble тоже сюда
        if ((d.description.deviceClass ?? "").IndexOf("XR", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if ((d.layout ?? "").IndexOf("XR", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    void SpisokUstroystv()
    {
        L($"устройств в системе: {InputSystem.devices.Count}");
        foreach (var d in InputSystem.devices)
        {
            if (!InteresnoeUstroystvo(d)) continue;
            var sb = new StringBuilder();
            sb.Append(d.displayName).Append(" [").Append(d.GetType().Name).Append("] layout=").Append(d.layout)
              .Append(" interface=").Append(d.description.interfaceName)
              .Append(" product=").Append(d.description.product)
              .Append(" | кнопки: ");
            foreach (var c in d.allControls)
                if (c is ButtonControl) sb.Append(c.name).Append(' ');
            L(sb.ToString());
        }
    }

    void OnDeviceChange(InputDevice d, InputDeviceChange change)
    {
        if (change != InputDeviceChange.Added && change != InputDeviceChange.Removed &&
            change != InputDeviceChange.Reconnected && change != InputDeviceChange.Disconnected) return;

        L($"DEVICE {change}: {d.displayName} ({d.GetType().Name}, layout={d.layout})");

        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
        {
            SpisokUstroystv();
            OpisanieDeistviya(deistvieInventarya, imyaDeistviyaInventarya + " (после подключения)");
            OpisanieDeistviya(deistvieInstrumentov, imyaDeistviyaInstrumentov + " (после подключения)");
        }
    }

    void LogSyryeKnopki()
    {
        foreach (var d in InputSystem.devices)
        {
            if (!InteresnoeUstroystvo(d)) continue;
            foreach (var c in d.allControls)
            {
                if (c is ButtonControl b && b.wasPressedThisFrame)
                    L($"RAW PRESS  {d.displayName} :: {c.name} path={c.path} value={b.ReadValue():F2}");
            }
        }
    }

    // ==================== СЛЕЖКА ЗА ENABLED ====================
    void SleditZaEnabled()
    {
        taymerProverki -= Time.unscaledDeltaTime;
        if (taymerProverki > 0f) return;
        taymerProverki = intervalProverkiEnabled;

        if (deistvieInventarya != null)
        {
            bool e = deistvieInventarya.enabled;
            if (byloInvEnabled != e)
            {
                L($"!!! {imyaDeistviyaInventarya}.enabled: {(byloInvEnabled.HasValue ? byloInvEnabled.ToString() : "?")} -> {e}");
                if (!e) Debug.LogWarning(TEG + "Действие ВЫКЛЮЧЕНО извне. Ищи .Disable() у InputActionManager (Starter Assets), " +
                                               "своих скриптов (InventarDeystviy) или компонент, который ты гасишь в komponentyZahvata.", this);
                byloInvEnabled = e;
            }
            bool me = deistvieInventarya.actionMap.enabled;
            if (byloKartyEnabled != me)
            {
                L($"!!! карта '{deistvieInventarya.actionMap.name}'.enabled: {(byloKartyEnabled.HasValue ? byloKartyEnabled.ToString() : "?")} -> {me}");
                byloKartyEnabled = me;
            }
        }

        if (deistvieInstrumentov != null)
        {
            bool e = deistvieInstrumentov.enabled;
            if (byloToolsEnabled != e)
            {
                L($"!!! {imyaDeistviyaInstrumentov}.enabled: {(byloToolsEnabled.HasValue ? byloToolsEnabled.ToString() : "?")} -> {e}");
                byloToolsEnabled = e;
            }
        }
    }

    [ContextMenu("Диагностика: дамп состояния")]
    void DampSostoyaniya()
    {
        if (naborDeistvii != null)
            L("КАРТЫ: " + string.Join(" | ", naborDeistvii.actionMaps.Select(m => m.name + (m.enabled ? "(on)" : "(off)"))));
        OpisanieDeistviya(deistvieInventarya, imyaDeistviyaInventarya);
        OpisanieDeistviya(deistvieInstrumentov, imyaDeistviyaInstrumentov);
        SpisokUstroystv();
    }

    // ==================== UPDATE ====================
    void Update()
    {
        if (logSyryeKnopkiUstroystv) LogSyryeKnopki();
        if (logSlezhenieZaEnabled) SleditZaEnabled();

        if (!zakryvatPriVyboreInstrumenta) return;

        GameObject tekushiy = VyborInstrumenta.TekushiyPrefab;
        if (tekushiy == posledniyPrefab) return;

        if (tekushiy != null && SostoyanieMenyu.AnyMenuOpen) ZakrytVsyo();
        posledniyPrefab = tekushiy;
    }

    // ==================== ОБРАБОТКА РЕЖИМОВ ====================
    private void NazhatieInventarya(InputAction.CallbackContext context)
    {
        bool uzheOtkryto = panelInventarya != null && panelInventarya.activeInHierarchy;
        L($"PERFORMED {Imya(context)} -> обработчик ИНВЕНТАРЯ. panel={(panelInventarya ? panelInventarya.name : "NULL")} " +
          $"active={uzheOtkryto} AnyMenuOpen={SostoyanieMenyu.AnyMenuOpen}");

        if (panelInventarya == null) Debug.LogError(TEG + "panelInventarya не назначена в инспекторе!", this);

        if (uzheOtkryto && zakryvatPoVtornomuNazhatiyu) { ZakrytVsyo(); return; }
        OtkrytRezhim(panelInventarya);
    }

    private void NazhatieInstrumenty(InputAction.CallbackContext context)
    {
        bool uzheOtkryto = panelInstrumentov != null && panelInstrumentov.activeInHierarchy;
        L($"PERFORMED {Imya(context)} -> обработчик ИНСТРУМЕНТЫ. panel={(panelInstrumentov ? panelInstrumentov.name : "NULL")} " +
          $"active={uzheOtkryto} AnyMenuOpen={SostoyanieMenyu.AnyMenuOpen}");

        if (panelInstrumentov == null) Debug.LogError(TEG + "panelInstrumentov не назначена в инспекторе!", this);

        if (uzheOtkryto && zakryvatPoVtornomuNazhatiyu) { ZakrytVsyo(); return; }
        OtkrytRezhim(panelInstrumentov);
    }

    private void OtkrytRezhim(GameObject nuzhnayaPanel)
    {
        L($"OtkrytRezhim('{(nuzhnayaPanel ? nuzhnayaPanel.name : "NULL")}')");

        // Снимаем выбор с текущего объекта при открытии любого меню.
        if (inventar != null)
        {
            inventar.ZakonchitRezhimy();
            if (inventar.vybor != null) inventar.vybor.SbrositVydelenie();
            else inventar.UstanovitTekushiyObyekt(null);
        }
        VyborInstrumenta.TekushiyPrefab = null;

        if (panelInventarya != null) panelInventarya.SetActive(panelInventarya == nuzhnayaPanel);
        if (panelInstrumentov != null) panelInstrumentov.SetActive(panelInstrumentov == nuzhnayaPanel);

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void ZakrytVsyo()
    {
        L("ZakrytVsyo()");
        if (inventar != null) inventar.ZakonchitRezhimy();
        if (panelInventarya != null) panelInventarya.SetActive(false);
        if (panelInstrumentov != null) panelInstrumentov.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        bool blokirovat = SostoyanieMenyu.AnyMenuOpen;
        if (komponentyZahvata == null) return;
        for (int i = 0; i < komponentyZahvata.Length; i++)
        {
            if (komponentyZahvata[i] != null)
                komponentyZahvata[i].enabled = !blokirovat;
        }
    }
}