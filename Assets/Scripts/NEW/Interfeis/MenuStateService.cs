using System;

public sealed class MenuStateService
{
    private static MenuStateService instance;

    private bool isInventoryOpen;
    private bool isToolsMenuOpen;

    public static MenuStateService Instance => instance ?? (instance = new MenuStateService());

    public bool IsInventoryOpen => isInventoryOpen;
    public bool IsToolsMenuOpen => isToolsMenuOpen;
    public bool AnyMenuOpen => isInventoryOpen || isToolsMenuOpen;

    public event Action StateChanged;
    public event Action MenuOpened;

    public bool SetInventoryOpen(bool value)
    {
        return SetField(ref isInventoryOpen, value);
    }

    public bool SetToolsMenuOpen(bool value)
    {
        return SetField(ref isToolsMenuOpen, value);
    }

    private bool SetField(ref bool field, bool value)
    {
        if (field == value) return false;

        bool wasAnyOpen = AnyMenuOpen;
        field = value;

        if (!wasAnyOpen && AnyMenuOpen)
            MenuOpened?.Invoke();

        StateChanged?.Invoke();
        return true;
    }

    public void Reset()
    {
        isInventoryOpen = false;
        isToolsMenuOpen = false;
    }

    internal static void ResetInstance()
    {
        instance = null;
    }
}
