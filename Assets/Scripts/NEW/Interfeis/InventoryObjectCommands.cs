using UnityEngine;

// Операции инвентаря над выбранным насаждением: растягивание и размер.
// Убирает дублирование поиска GazonTile / UniversalSekciya / KlumbaTile
// в InventarDeystviy.
public static class InventoryObjectCommands
{
    // Можно ли растягивать объект (газон, клумба или секция).
    // UniversalSekciya ищется на самом объекте и его родителях.
    public static bool MozhnoRastyagivat(Nasazhdenie nas)
    {
        if (nas == null) return false;
        if (nas.TryGetComponent<GazonTile>(out _)) return true;
        if (nas.GetComponentInParent<UniversalSekciya>() != null) return true;
        if (nas.TryGetComponent<KlumbaTile>(out _)) return true;
        return false;
    }

    // Завершает растягивание на всех поддерживаемых компонентах объекта.
    public static void ZakonchitRastyagivanie(Nasazhdenie nas)
    {
        if (nas == null) return;
        if (nas.TryGetComponent<GazonTile>(out var gt)) gt.ZakonchitRastyagivanie();
        UniversalSekciya sn = nas.GetComponentInParent<UniversalSekciya>();
        if (sn != null) sn.ZakonchitRastyagivanie();
        if (nas.TryGetComponent<KlumbaTile>(out var kt)) kt.ZakonchitRastyagivanie();
    }

    // Текущий множитель размера относительно исходного; 0 — если не определён.
    public static float MnozhitelRazmera(Nasazhdenie nas)
    {
        if (nas == null || nas.ishodnyiRazmer.x <= 0.0001f) return 0f;
        return nas.transform.localScale.x / nas.ishodnyiRazmer.x;
    }

    // Применяет множитель размера; у секции прижимает растения к земле.
    public static void UstanovitMnozhitelRazmera(Nasazhdenie nas, float mnozhitel)
    {
        if (nas == null) return;
        nas.transform.localScale = nas.ishodnyiRazmer * mnozhitel;
        UniversalSekciya sek = nas.GetComponent<UniversalSekciya>();
        if (sek != null) sek.PrizhatRasteniyaKZemle();
    }
}
