using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class VrInputRouter
{
    private sealed class Subscription : IDisposable
    {
        private readonly VrInputRouter router;
        private readonly Component owner;
        private readonly InputAction action;
        private readonly Action<InputAction.CallbackContext> onPerformed;
        private readonly Action<InputAction.CallbackContext> onCanceled;
        private readonly Action<InputAction.CallbackContext> onStarted;
        private bool disposed;

        public Component Owner => owner;
        public InputAction Action => action;

        public Subscription(VrInputRouter router, Component owner, InputAction action,
            Action<InputAction.CallbackContext> onPerformed,
            Action<InputAction.CallbackContext> onCanceled,
            Action<InputAction.CallbackContext> onStarted)
        {
            this.router = router;
            this.owner = owner;
            this.action = action;
            this.onPerformed = onPerformed;
            this.onCanceled = onCanceled;
            this.onStarted = onStarted;

            if (onPerformed != null) action.performed += onPerformed;
            if (onCanceled != null) action.canceled += onCanceled;
            if (onStarted != null) action.started += onStarted;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            if (action != null)
            {
                if (onPerformed != null) action.performed -= onPerformed;
                if (onCanceled != null) action.canceled -= onCanceled;
                if (onStarted != null) action.started -= onStarted;
            }

            router.Release(this);
        }
    }

    private sealed class EmptySubscription : IDisposable
    {
        public static readonly EmptySubscription Instance = new EmptySubscription();
        public void Dispose() { }
    }

    private readonly Dictionary<InputAction, int> refCounts = new Dictionary<InputAction, int>();
    private readonly Dictionary<Subscription, bool> activeSubscriptions = new Dictionary<Subscription, bool>();

    public static VrInputRouter Instance { get; private set; } = new VrInputRouter();

    public IDisposable Subscribe(Component owner, InputActionReference actionRef, string purpose,
        Action<InputAction.CallbackContext> onPerformed = null,
        Action<InputAction.CallbackContext> onCanceled = null,
        Action<InputAction.CallbackContext> onStarted = null)
    {
        if (!TryResolveAction(owner, actionRef, purpose, out InputAction action))
            return EmptySubscription.Instance;

        if (onPerformed == null && onCanceled == null && onStarted == null)
        {
            Debug.LogWarning($"[VrInputRouter] Компонент '{owner.name}' ({owner.GetType().Name}) подписывается на '{purpose}', но не передал ни одного обработчика.", owner);
            return EmptySubscription.Instance;
        }

        RemoveDuplicate(owner, action);
        AcquireAction(action);
        var subscription = new Subscription(this, owner, action, onPerformed, onCanceled, onStarted);
        activeSubscriptions.Add(subscription, true);
        return subscription;
    }

    public IDisposable Acquire(Component owner, InputActionReference actionRef, string purpose)
    {
        if (!TryResolveAction(owner, actionRef, purpose, out InputAction action))
            return EmptySubscription.Instance;

        AcquireAction(action);
        var subscription = new Subscription(this, owner, action, null, null, null);
        activeSubscriptions.Add(subscription, true);
        return subscription;
    }

    private static bool TryResolveAction(Component owner, InputActionReference actionRef, string purpose, out InputAction action)
    {
        action = actionRef != null ? actionRef.action : null;
        if (action != null) return true;

        string ownerName = owner != null ? $"{owner.name} ({owner.GetType().Name})" : "<null>";
        Debug.LogError($"[VrInputRouter] Компонент '{ownerName}': не назначена ссылка InputActionReference для действия '{purpose}'. Ввод для этого действия не будет работать.", owner);
        return false;
    }

    private void AcquireAction(InputAction action)
    {
        refCounts.TryGetValue(action, out int count);
        refCounts[action] = count + 1;
        if (count == 0 && !action.enabled)
            action.Enable();
    }

    private void Release(Subscription subscription)
    {
        activeSubscriptions.Remove(subscription);
        InputAction action = subscription.Action;
        if (action == null || !refCounts.TryGetValue(action, out int count)) return;

        count--;
        if (count <= 0)
        {
            refCounts.Remove(action);
            if (action.enabled) action.Disable();
        }
        else
        {
            refCounts[action] = count;
        }
    }

    private void RemoveDuplicate(Component owner, InputAction action)
    {
        Subscription duplicate = null;
        foreach (var pair in activeSubscriptions)
        {
            if (ReferenceEquals(pair.Key.Owner, owner) && ReferenceEquals(pair.Key.Action, action))
            {
                duplicate = pair.Key;
                break;
            }
        }

        if (duplicate != null)
        {
            Debug.LogWarning($"[VrInputRouter] Компонент '{owner.name}' ({owner.GetType().Name}) повторно подписался на '{action.name}' без отписки. Старая подписка заменена.", owner);
            duplicate.Dispose();
        }
    }

    public int GetSubscriberCount(InputAction action)
    {
        return action != null && refCounts.TryGetValue(action, out int count) ? count : 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRouter()
    {
        Instance = new VrInputRouter();
    }
}
