using System;
using UnityEngine;

public static class VyborInstrumenta
{
    public static GameObject TekushiyPrefab
    {
        get => ToolSelectionService.Instance.CurrentPrefab;
        set => ToolSelectionService.Instance.Select(value);
    }

    public static event Action<GameObject> VyborIzmenilsya
    {
        add => ToolSelectionService.Instance.SelectionChanged += value;
        remove => ToolSelectionService.Instance.SelectionChanged -= value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Sbrosit()
    {
        ToolSelectionService.ResetInstance();
    }
}
