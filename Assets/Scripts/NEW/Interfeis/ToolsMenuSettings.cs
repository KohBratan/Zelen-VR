using System;
using System.Collections.Generic;
using UnityEngine;

// Цикл low/mid/high по уровням настройки меню инструментов
// (радиус кисти, скорость посадки, плотность секции). Чистый C#.
public sealed class CiklUrovnya
{
    private readonly float[] urovni;
    private readonly string[] podpisi;

    public int Uroven { get; private set; }

    public CiklUrovnya(float[] urovniZnacheniy, string[] podpisiUrovney)
    {
        urovni = urovniZnacheniy != null ? urovniZnacheniy : new float[0];
        podpisi = podpisiUrovney != null ? podpisiUrovney : new string[0];
        Uroven = 0;
    }

    public int KolichestvoUrovney { get { return urovni.Length; } }

    public float TekushcheeZnachenie
    {
        get { return urovni.Length == 0 ? 0f : urovni[Uroven]; }
    }

    public string TekushchayaPodpis
    {
        get
        {
            if (podpisi.Length == 0) return string.Empty;
            return podpisi[Math.Min(Uroven, podpisi.Length - 1)];
        }
    }

    // Переключает на следующий уровень по кругу. Возвращает новый уровень.
    public int Sleduyushchiy()
    {
        if (urovni.Length == 0) return 0;
        Uroven = (Uroven + 1) % urovni.Length;
        return Uroven;
    }
}

// Мультивыбор состава секции (деревья/кусты). Чистый C# поверх списков VyborSekcii.
public static class SostavSekcii
{
    // Переключает присутствие префаба в списке. Возвращает true, если после
    // переключения растение входит в состав.
    public static bool Pereklyuchit(IList<GameObject> spisok, GameObject prefab)
    {
        if (spisok == null || prefab == null) return false;
        if (spisok.Contains(prefab))
        {
            spisok.Remove(prefab);
            return false;
        }
        spisok.Add(prefab);
        return true;
    }

    // Список, соответствующий категории растения (куст -> кусты, иначе деревья).
    public static IList<GameObject> SpisokDlyaKategorii(string kategoriya)
    {
        return PlantCategoryConverter.IzStroki(kategoriya) == PlantCategory.Bush
            ? (IList<GameObject>)VyborSekcii.Kusty
            : VyborSekcii.Derevya;
    }

    // Входит ли префаб в состав секции (в любой из списков).
    public static bool Soderzhit(GameObject prefab)
    {
        return VyborSekcii.Derevya.Contains(prefab) || VyborSekcii.Kusty.Contains(prefab);
    }
}
