using System;
using UnityEngine;

public sealed class ToolSelectionService
{
    private static ToolSelectionService instance;

    public static ToolSelectionService Instance => instance ?? (instance = new ToolSelectionService());

    public GameObject CurrentPrefab { get; private set; }

    public event Action<GameObject> SelectionChanged;

    public bool Select(GameObject prefab)
    {
        if (ReferenceEquals(CurrentPrefab, prefab)) return false;

        CurrentPrefab = prefab;
        SelectionChanged?.Invoke(prefab);
        return true;
    }

    public bool ResetSelection()
    {
        return Select(null);
    }

    internal static void ResetInstance()
    {
        instance = null;
    }
}
