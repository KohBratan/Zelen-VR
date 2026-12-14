using UnityEngine;

// Грань растягивания. Порядок значений совпадает с nested-перечислениями
// GranRastyagivaniya в GazonTile/KlumbaTile/UniversalSekciya/SekciyaNasazhdeniy
// (Net/Pered/Zad/Levo/Pravo) — классы-адаптеры преобразуют через приведение к int.
public enum StretchEdge { None = 0, Front = 1, Back = 2, Left = 3, Right = 4 }

// Чистая математика растягивания прямоугольных подложек за грань.
// Не MonoBehaviour и не знает о конкретных объектах: пределы, проверки
// столкновений, поведение Y и перестроение содержимого остаются в классах
// газона, клумбы и секций.
public static class RectStretchCalculator
{
    // Пересечение луча с горизонтальной плоскостью на заданной высоте.
    // Почти горизонтальный луч и луч «от плоскости» возвращают начало луча.
    public static Vector3 ProektirovatLuchNaPloskost(float vysotaPloskosti, Vector3 nachalo, Vector3 napravlenie)
    {
        if (Mathf.Abs(napravlenie.y) < 0.001f) return nachalo;
        float t = (vysotaPloskosti - nachalo.y) / napravlenie.y;
        return (t < 0f) ? nachalo : nachalo + t * napravlenie;
    }

    // Ближайшая грань по расстояниям до неё в локальных осях.
    // При равенстве приоритет у левой, затем правой, передней, задней.
    public static StretchEdge VybratGran(float doLevoy, float doPravoy, float doPeredney, float doZadney)
    {
        float minDist = doLevoy;
        StretchEdge gran = StretchEdge.Left;
        if (doPravoy < minDist) { minDist = doPravoy; gran = StretchEdge.Right; }
        if (doPeredney < minDist) { minDist = doPeredney; gran = StretchEdge.Front; }
        if (doZadney < minDist) { minDist = doZadney; gran = StretchEdge.Back; }
        return gran;
    }

    // Якорь — локальная координата НЕПОДВИЖНОЙ (противоположной) грани.
    // Края передаются явно: для симметричных объектов это ±ширина/2, ±длина/2,
    // для двухзонной секции — несимметричные координаты зон.
    public static void VybratYakor(StretchEdge gran, float krajLevo, float krajPravo, float krajPered, float krajZad, out float yakorX, out float yakorZ)
    {
        yakorX = 0f;
        yakorZ = 0f;
        if (gran == StretchEdge.Right) yakorX = krajLevo;
        else if (gran == StretchEdge.Left) yakorX = krajPravo;
        else if (gran == StretchEdge.Front) yakorZ = krajZad;
        else if (gran == StretchEdge.Back) yakorZ = krajPered;
    }

    // Мировая точка под лучом в локальных осях объекта относительно
    // позиции и поворота, зафиксированных на момент старта растягивания.
    public static Vector3 LokalnayaTochka(Vector3 toMirovaya, Vector3 ishodnayaPozitsiya, Quaternion ishodnyyRotation)
    {
        return Quaternion.Inverse(ishodnyyRotation) * (toMirovaya - ishodnayaPozitsiya);
    }

    public static Vector3 MirovayaPozitsiya(Vector3 ishodnayaPozitsiya, Quaternion ishodnyyRotation, Vector3 lokalnyyCentr)
    {
        return ishodnayaPozitsiya + ishodnyyRotation * lokalnyyCentr;
    }

    // Новые размер и локальный центр для симметричного прямоугольника:
    // тянется одна ось по выбранной грани, противоположная грань неподвижна.
    // Текущие размеры нужны только как значения нетянутой оси.
    public static void RasschitatOdnomernoe(StretchEdge gran, Vector3 lokalnaya,
        float yakorX, float yakorZ, float minRazmer, float maxRazmer,
        float tekShirina, float tekDlina,
        out float novayaShirina, out float novayaDlina, out Vector3 novyyLokalnyyCentr)
    {
        novayaShirina = tekShirina;
        novayaDlina = tekDlina;
        novyyLokalnyyCentr = Vector3.zero;

        switch (gran)
        {
            case StretchEdge.Right:
                novayaShirina = Mathf.Clamp(lokalnaya.x - yakorX, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(yakorX + novayaShirina / 2f, 0f, 0f);
                break;
            case StretchEdge.Left:
                novayaShirina = Mathf.Clamp(yakorX - lokalnaya.x, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(yakorX - novayaShirina / 2f, 0f, 0f);
                break;
            case StretchEdge.Front:
                novayaDlina = Mathf.Clamp(yakorZ - lokalnaya.z, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(0f, 0f, yakorZ - novayaDlina / 2f);
                break;
            case StretchEdge.Back:
                novayaDlina = Mathf.Clamp(lokalnaya.z - yakorZ, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(0f, 0f, yakorZ + novayaDlina / 2f);
                break;
        }
    }
}
