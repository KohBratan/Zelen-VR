using UnityEngine;

// Узкий сервис поиска поверхности для инструментов посадки.
// Ничего не создаёт, не меняет меню и не уничтожает растения.
//
// ВАЖНО: различает "поверхность, на которую навёлся луч" (PervoyePopadanie)
// и "фактическую землю, к которой привязывается объект" (NaytiZemlyuPodTochkoy).
public static class TerrainSurfaceResolver
{
    // Первое попадание луча от контроллера с единым порядком сортировки
    // (по возрастанию дистанции). Маска намеренно широкая (~0) — сохраняет
    // прежнее поведение инструментов: отсев поверхностей делает вызывающий код.
    public static bool PervoyePopadanie(Vector3 nachalo, Vector3 napravlenie, float dlina, out RaycastHit popadanie)
    {
        RaycastHit[] hits = Physics.RaycastAll(nachalo, napravlenie, dlina, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            popadanie = default;
            return false;
        }
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        popadanie = hits[0];
        return true;
    }

    // Самая нижняя точка земли под указанной точкой. Игнорирует растения
    // (Nasazhdenie) и подложки (клумба, секция, газон) по прежним правилам.
    public static bool NaytiZemlyuPodTochkoy(Vector3 tochka, float vysotaStarta, float glubina, out Vector3 tochkaZemli)
    {
        RaycastHit[] groundHits = Physics.RaycastAll(tochka + Vector3.up * vysotaStarta, Vector3.down, glubina, ~0, QueryTriggerInteraction.Ignore);
        float minY = float.MaxValue;
        bool found = false;
        foreach (RaycastHit gh in groundHits)
        {
            if (EtoRastenieIliPodlozhka(gh.collider)) continue;
            if (gh.point.y < minY) { minY = gh.point.y; found = true; }
        }
        tochkaZemli = found ? new Vector3(tochka.x, minY, tochka.z) : tochka;
        return found;
    }

    // Коллайдер принадлежит насаждению или подложке (клумба/секция/газон).
    public static bool EtoRastenieIliPodlozhka(Collider kollajder)
    {
        if (kollajder == null) return false;
        if (kollajder.GetComponentInParent<Nasazhdenie>() != null) return true;
        if (kollajder.GetComponentInParent<KlumbaTile>() != null) return true;
        if (kollajder.GetComponentInParent<UniversalSekciya>() != null) return true;
        if (kollajder.GetComponentInParent<GazonTile>() != null) return true;
        return false;
    }

    // Насаждение на линии луча — дерево или куст (посадка на них запрещена).
    public static bool EtoDerevoIliKust(Collider kollajder)
    {
        if (kollajder == null) return false;
        Nasazhdenie nas = kollajder.GetComponentInParent<Nasazhdenie>();
        return nas != null && PlantCategoryConverter.EtoDerevoIliKust(nas.KategoriyaTip);
    }
}
