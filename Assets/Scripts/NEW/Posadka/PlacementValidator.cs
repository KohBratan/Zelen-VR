using UnityEngine;

// Машиночитаемая причина отказа посадки для лога и отладки.
public enum PlacementFailureReason
{
    None,
    RastenieNaLinii,        // на линии луча дерево или куст
    NeTaPoverkhnost,        // поверхность не подходит для инструмента
    VyhodZaZaborKlumby,     // точка за пределами забора клумбы
    MestoZanyato,           // в радиусе проверки есть мешающее насаждение
    KlumbaPeresekaetsya,    // новая клумба пересекается с существующей
    SekciyaUgolVVozduhe,    // угол секции висит в воздухе
    SekciyaPeresekaetsya,   // секция пересекается с другой секцией или клумбой
    YacheykaZanyata,        // ячейка сетки газона занята
    GazonZaZaborom          // угол квадрата газона вылезает за забор клумбы
}

// Итог проверки места посадки.
public struct PlacementResult
{
    public bool Razresheno;
    public Vector3 Tochka;
    public Collider Poverkhnost;
    public KlumbaTile Klumba;
    public UniversalSekciya Sekciya;
    public PlacementFailureReason Prichina;

    public static PlacementResult Uspekh(Vector3 tochka)
    {
        return new PlacementResult { Razresheno = true, Tochka = tochka, Prichina = PlacementFailureReason.None };
    }

    public static PlacementResult Otkaz(PlacementFailureReason prichina, Vector3 tochka)
    {
        return new PlacementResult { Razresheno = false, Tochka = tochka, Prichina = prichina };
    }
}

// Валидаторы места посадки. Правила перенесены из активных инструментов
// без расширения: те же радиусы, отступы и допустимые поверхности.
public static class PlacementValidator
{
    // Точка внутри забора клумбы с заданным дополнительным отступом
    // (0.13 — деревья/кусты в PosadkaDereva, 0.02 — цветы).
    public static bool TochkaVnutriKlumby(KlumbaTile klumba, Vector3 tochka, float dopolnitelniyOtstup)
    {
        Vector3 localHit = klumba.transform.InverseTransformPoint(tochka);
        float otstup = klumba.tolshinaZabora + dopolnitelniyOtstup;
        float maxX = (klumba.shirina / 2f) - otstup;
        float maxZ = (klumba.dlina / 2f) - otstup;
        return Mathf.Abs(localHit.x) <= maxX && Mathf.Abs(localHit.z) <= maxZ;
    }

    // Проверка препятствий в радиусе (из PosadkaDereva.MestoSvobodno).
    // Газон, цветы и секции не мешают; клумба-исключение игнорируется.
    public static bool MestoSvobodno(Vector3 pozitsiya, float radius, KlumbaTile ignoreKlumba)
    {
        Collider[] kollajdery = Physics.OverlapSphere(pozitsiya, radius);
        foreach (Collider col in kollajdery)
        {
            Nasazhdenie nas = col.GetComponentInParent<Nasazhdenie>();
            if (nas != null)
            {
                if (nas.KategoriyaTip == PlantCategory.Grass) continue;
                if (nas.KategoriyaTip == PlantCategory.Flower) continue;
                if (nas.KategoriyaTip == PlantCategory.Section) continue;

                KlumbaTile klumba = nas.GetComponent<KlumbaTile>();
                if (klumba != null && klumba == ignoreKlumba) continue;

                return false;
            }
        }
        return true;
    }

    // Новая клумба не пересекается с уже посаженными (из PosadkaDereva).
    public static bool KlumbaNePeresekaetsya(Vector3 pozitsiya, KlumbaTile stavimaya)
    {
        float sh = stavimaya != null ? stavimaya.shirina : 1f;
        float dl = stavimaya != null ? stavimaya.dlina : 1f;
        Vector3 half = new Vector3(Mathf.Max(sh, 0.2f) / 2f, 0.5f, Mathf.Max(dl, 0.2f) / 2f);
        Collider[] hits = Physics.OverlapBox(pozitsiya + Vector3.up * 0.5f, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
        {
            if (h.GetComponentInParent<KlumbaTile>() != null) return false;
        }
        return true;
    }

    // Проверка места секции: 4 угла на земле и нет пересечений
    // с другими секциями/клумбами (из PosadkaSekcii.ProveritMesto).
    public static PlacementResult ProveritMestoSekcii(Vector3 centr, UniversalSekciya sek, LayerMask maskaTerreina)
    {
        Vector3 halfSize = new Vector3(sek.shirina / 2f - 0.5f, 1f, sek.dlina / 2f - 0.5f);
        Vector3[] corners = {
            centr + new Vector3(halfSize.x, 0, halfSize.z), centr + new Vector3(-halfSize.x, 0, halfSize.z),
            centr + new Vector3(halfSize.x, 0, -halfSize.z), centr + new Vector3(-halfSize.x, 0, -halfSize.z)
        };
        foreach (Vector3 corner in corners)
        {
            if (!Physics.Raycast(corner + Vector3.up * 10f, Vector3.down, out _, 20f, maskaTerreina))
                return PlacementResult.Otkaz(PlacementFailureReason.SekciyaUgolVVozduhe, centr);
        }

        Collider[] hits = Physics.OverlapBox(centr + Vector3.up * 1f, halfSize, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
        {
            if (h.GetComponentInParent<UniversalSekciya>() != null || h.GetComponentInParent<KlumbaTile>() != null)
                return PlacementResult.Otkaz(PlacementFailureReason.SekciyaPeresekaetsya, centr);
        }

        return PlacementResult.Uspekh(centr);
    }

    // Квадрат газона целиком внутри забора клумбы (из RisovanieGazona):
    // отступ 20 см, чтобы газон не залезал на забор.
    public static bool KvadratGazonaVnutriKlumby(KlumbaTile klumba, Vector3 tsentr, float razmerYacheyki)
    {
        float half = razmerYacheyki / 2f;
        Vector3[] corners = {
            tsentr + new Vector3(half, 0, half), tsentr + new Vector3(-half, 0, half),
            tsentr + new Vector3(half, 0, -half), tsentr + new Vector3(-half, 0, -half)
        };
        float otstup = klumba.tolshinaZabora + 0.2f;
        float maxX = (klumba.shirina / 2f) - otstup;
        float maxZ = (klumba.dlina / 2f) - otstup;
        foreach (Vector3 c in corners)
        {
            Vector3 localPos = klumba.transform.InverseTransformPoint(c);
            if (Mathf.Abs(localPos.x) > maxX || Mathf.Abs(localPos.z) > maxZ)
                return false;
        }
        return true;
    }
}
