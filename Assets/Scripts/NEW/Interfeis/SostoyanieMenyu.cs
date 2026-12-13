using System;
using UnityEngine;

public static class SostoyanieMenyu
{
    public static event Action MenyuOtkrylos
    {
        add => MenuStateService.Instance.MenuOpened += value;
        remove => MenuStateService.Instance.MenuOpened -= value;
    }

    public static event Action MenyuIzmenilos
    {
        add => MenuStateService.Instance.StateChanged += value;
        remove => MenuStateService.Instance.StateChanged -= value;
    }

    public static bool InventoryOpen
    {
        get => MenuStateService.Instance.IsInventoryOpen;
        set => MenuStateService.Instance.SetInventoryOpen(value);
    }

    public static bool ToolsMenuOpen
    {
        get => MenuStateService.Instance.IsToolsMenuOpen;
        set => MenuStateService.Instance.SetToolsMenuOpen(value);
    }

    public static bool AnyMenuOpen => MenuStateService.Instance.AnyMenuOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Sbrosit()
    {
        MenuStateService.ResetInstance();
    }
}
