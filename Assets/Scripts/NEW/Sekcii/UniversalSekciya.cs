using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class UniversalSekciya : MonoBehaviour
{
    public enum GranRastyagivaniya { Net, Pered, Zad, Levo, Pravo }

    [Header("Размеры секции")]
    public float shirina = 20f;
    public float dlina = 20f;
    public float minRazmer = 5f;
    public float maxRazmer = 100f;

    [Header("Минимальное расстояние между растениями")]
    public float shagDerevya = 3f;
    public float shagKusty = 1f;

    [Header("Слой террейна")]
    public LayerMask maskaTerreina;

    public bool etoPrizrak = false;

    private Mesh mesh;
    private BoxCollider boxCollider;

    private List<GameObject> derevya = new List<GameObject>();
    private List<GameObject> kusty = new List<GameObject>();

    // === КЭШИРОВАНИЕ СОСТОЯНИЯ ===
    // Явный состав секции. Если не задан извне, в Start копируется
    // из глобального VyborSekcii (fallback для старых префабов и сцен).
    // После этого секция игнорирует изменения в меню (ползунки плотности и ассортимента).
    public SectionComposition sostav;

    private List<GameObject> lokalnyeDerevya = new List<GameObject>();
    private List<GameObject> lokalnyeKusty = new List<GameObject>();
    private float lokalnayaPlotnost = 0.5f;
    private int lokalnyySeed;

    private bool rastyagivaem = false;
    private GranRastyagivaniya gran = GranRastyagivaniya.Net;
    private Vector3 ishodnayaPozitsiya;
    private Quaternion ishodnyyRotation;
    private float yakorLokalnyyX;
    private float yakorLokalnyyZ;

    void Awake()
    {
        mesh = new Mesh();
        mesh.name = "SekciyaMesh";
        GetComponent<MeshFilter>().mesh = mesh;
        boxCollider = GetComponent<BoxCollider>();
    }

    void Start()
    {
        PostroitPodlozhku();
        ObnovitKollayder();

        if (!etoPrizrak)
        {
            // Fallback: состав не задан извне — копируем настройки из меню.
            // Unity не оставляет public [Serializable] поля null: у префаба
            // без сохранённого состава создаётся пустой экземпляр, поэтому
            // проверяем не только null, но и пустоту списков.
            if (sostav == null || sostav.Pustoy) sostav = SectionComposition.IzVyboraSekcii();
            else sostav = sostav.Kopia();

            sostav.ObespechitSeed();
            lokalnyeDerevya = new List<GameObject>(sostav.derevya);
            lokalnyeKusty = new List<GameObject>(sostav.kusty);
            lokalnayaPlotnost = sostav.plotnost;
            lokalnyySeed = sostav.seed;

            ZapolnitPustotu();
        }
    }

    // НОВЫЙ МЕТОД: Добавление растения, посаженного вручную
    public void DobavitRastenie(GameObject obj)
    {
        Nasazhdenie nas = obj.GetComponent<Nasazhdenie>();
        if (nas != null)
        {
            if (nas.KategoriyaTip == PlantCategory.Tree) derevya.Add(obj);
            else if (nas.KategoriyaTip == PlantCategory.Bush) kusty.Add(obj);

            obj.transform.SetParent(transform);
        }
    }

    private float PoluchitVisotuTerreina(Vector3 mirovaya)
    {
        if (Physics.Raycast(mirovaya + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f, maskaTerreina))
            return hit.point.y;
        return mirovaya.y;
    }

    private void PostroitPodlozhku()
    {
        mesh.Clear();
        int subdiv = Mathf.Max(1, Mathf.FloorToInt(shirina / 2f));
        int subdivZ = Mathf.Max(1, Mathf.FloorToInt(dlina / 2f));

        int vershinX = subdiv + 1;
        int vershinZ = subdivZ + 1;
        Vector3[] verts = new Vector3[vershinX * vershinZ];

        for (int iz = 0; iz < vershinZ; iz++)
        {
            for (int ix = 0; ix < vershinX; ix++)
            {
                float tx = (float)ix / subdiv;
                float tz = (float)iz / subdivZ;
                float lx = Mathf.Lerp(-shirina / 2f, shirina / 2f, tx);
                float lz = Mathf.Lerp(-dlina / 2f, dlina / 2f, tz);
                Vector3 mestnaya = new Vector3(lx, 0, lz);
                Vector3 mirovaya = transform.TransformPoint(mestnaya);
                // Небольшой подъём над террейном: иначе подложка лежит
                // в одной плоскости с землёй и мерцает (z-fighting).
                mirovaya.y = PoluchitVisotuTerreina(mirovaya) + 0.02f;
                verts[iz * vershinX + ix] = transform.InverseTransformPoint(mirovaya);
            }
        }

        int[] triangles = new int[subdiv * subdivZ * 6];
        int idx = 0;
        for (int iz = 0; iz < subdivZ; iz++)
        {
            for (int ix = 0; ix < subdiv; ix++)
            {
                int v0 = iz * vershinX + ix;
                int v1 = v0 + 1;
                int v2 = v0 + vershinX;
                int v3 = v2 + 1;
                triangles[idx++] = v0; triangles[idx++] = v2; triangles[idx++] = v1;
                triangles[idx++] = v1; triangles[idx++] = v2; triangles[idx++] = v3;
            }
        }
        mesh.vertices = verts;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    private void ObnovitKollayder()
    {
        if (boxCollider == null) return;
        Bounds b = mesh.bounds;
        boxCollider.center = new Vector3(b.center.x, b.center.y + 0.05f, b.center.z);
        boxCollider.size = new Vector3(Mathf.Max(b.size.x, 0.1f), Mathf.Max(b.size.y + 0.1f, 0.1f), Mathf.Max(b.size.z, 0.1f));
    }

    private void ZapolnitPustotu()
    {
        float area = shirina * dlina;
        int maxTreesSlots = Mathf.FloorToInt(area / (shagDerevya * shagDerevya));
        int maxBushesSlots = Mathf.FloorToInt(area / (shagKusty * shagKusty));

        // Используем кэшированную плотность секции, а не текущее значение в меню.
        int targetTrees = Mathf.RoundToInt(maxTreesSlots * lokalnayaPlotnost);
        int targetBushes = Mathf.RoundToInt(maxBushesSlots * lokalnayaPlotnost);

        // Воспроизводимая генерация: один и тот же состав и seed дают
        // одинаковую последовательность координат.
        System.Random rnd = new System.Random(lokalnyySeed);

        if (lokalnyeDerevya.Count > 0)
        {
            int treesToAdd = targetTrees - derevya.Count;
            int attempts = 0;
            while (treesToAdd > 0 && attempts < maxTreesSlots * 30)
            {
                attempts++;
                float lx = (float)(rnd.NextDouble() * shirina) - shirina / 2f;
                float lz = (float)(rnd.NextDouble() * dlina) - dlina / 2f;
                Vector3 pos = transform.TransformPoint(new Vector3(lx, 0, lz));
                pos.y = PoluchitVisotuTerreina(pos);

                bool tooClose = false;
                foreach (var d in derevya)
                {
                    if (d != null && Vector3.Distance(d.transform.position, pos) < shagDerevya) { tooClose = true; break; }
                }

                if (!tooClose)
                {
                    GameObject prefab = lokalnyeDerevya[rnd.Next(lokalnyeDerevya.Count)];
                    if (prefab != null)
                    {
                        GameObject obj = Instantiate(prefab, pos, Quaternion.Euler(0, (float)(rnd.NextDouble() * 360.0), 0), transform);
                        derevya.Add(obj);
                        treesToAdd--;
                    }
                }
            }
        }

        if (lokalnyeKusty.Count > 0)
        {
            int bushesToAdd = targetBushes - kusty.Count;
            int attempts = 0;
            while (bushesToAdd > 0 && attempts < maxBushesSlots * 30)
            {
                attempts++;
                float lx = (float)(rnd.NextDouble() * shirina) - shirina / 2f;
                float lz = (float)(rnd.NextDouble() * dlina) - dlina / 2f;
                Vector3 pos = transform.TransformPoint(new Vector3(lx, 0, lz));
                pos.y = PoluchitVisotuTerreina(pos);

                bool tooClose = false;
                foreach (var b in kusty)
                {
                    if (b != null && Vector3.Distance(b.transform.position, pos) < shagKusty) { tooClose = true; break; }
                }

                if (!tooClose)
                {
                    foreach (var d in derevya)
                    {
                        if (d != null && Vector3.Distance(d.transform.position, pos) < 1.0f) { tooClose = true; break; }
                    }
                }

                if (!tooClose)
                {
                    GameObject prefab = lokalnyeKusty[rnd.Next(lokalnyeKusty.Count)];
                    if (prefab != null)
                    {
                        GameObject obj = Instantiate(prefab, pos, Quaternion.Euler(0, (float)(rnd.NextDouble() * 360.0), 0), transform);
                        kusty.Add(obj);
                        bushesToAdd--;
                    }
                }
            }
        }
    }

    private void UdalitZaGranitsami()
    {
        float halfX = shirina / 2f;
        float halfZ = dlina / 2f;

        for (int i = derevya.Count - 1; i >= 0; i--)
        {
            if (derevya[i] == null) { derevya.RemoveAt(i); continue; }
            Vector3 lp = derevya[i].transform.localPosition;
            if (Mathf.Abs(lp.x) > halfX || Mathf.Abs(lp.z) > halfZ) { Destroy(derevya[i]); derevya.RemoveAt(i); }
        }

        for (int i = kusty.Count - 1; i >= 0; i--)
        {
            if (kusty[i] == null) { kusty.RemoveAt(i); continue; }
            Vector3 lp = kusty[i].transform.localPosition;
            if (Mathf.Abs(lp.x) > halfX || Mathf.Abs(lp.z) > halfZ) { Destroy(kusty[i]); kusty.RemoveAt(i); }
        }
    }

    void OnDestroy()
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }

    public Vector3 ProektirovatLuchNaPloskost(Vector3 nachalo, Vector3 napravlenie)
    {
        return RectStretchCalculator.ProektirovatLuchNaPloskost(transform.position.y, nachalo, napravlenie);
    }

    public bool NachatRastyagivanie(Vector3 tochkaMirovaya)
    {
        Vector3 mestnaya = transform.InverseTransformPoint(tochkaMirovaya);
        float doPravoy = shirina / 2f - mestnaya.x;
        float doLevoy = mestnaya.x - (-shirina / 2f);
        float doPeredney = mestnaya.z - (-dlina / 2f);
        float doZadney = dlina / 2f - mestnaya.z;

        gran = (GranRastyagivaniya)(int)RectStretchCalculator.VybratGran(doLevoy, doPravoy, doPeredney, doZadney);

        ishodnayaPozitsiya = transform.position;
        ishodnyyRotation = transform.rotation;

        RectStretchCalculator.VybratYakor((StretchEdge)(int)gran,
            -shirina / 2f, shirina / 2f, -dlina / 2f, dlina / 2f,
            out yakorLokalnyyX, out yakorLokalnyyZ);

        rastyagivaem = true;
        return true;
    }

    public void ObnovitRastyagivanie(Vector3 nachaloLucha, Vector3 napravlenieLucha)
    {
        if (!rastyagivaem) return;

        Vector3 toMirovaya = ProektirovatLuchNaPloskost(nachaloLucha, napravlenieLucha);
        Vector3 lokalnaya = RectStretchCalculator.LokalnayaTochka(toMirovaya, ishodnayaPozitsiya, ishodnyyRotation);

        Vector3 starayaPozitsiya = transform.position;

        RectStretchCalculator.RasschitatOdnomernoe((StretchEdge)(int)gran, lokalnaya,
            yakorLokalnyyX, yakorLokalnyyZ, minRazmer, maxRazmer,
            shirina, dlina,
            out float tmpShirina, out float tmpDlina, out Vector3 novyyLokalnyyCentr);

        Vector3 novayaMirovayaPozitsiya = RectStretchCalculator.MirovayaPozitsiya(ishodnayaPozitsiya, ishodnyyRotation, novyyLokalnyyCentr);
        // Keep Y fixed during stretching so the section does not slide on sloped terrain.
        novayaMirovayaPozitsiya.y = ishodnayaPozitsiya.y;

        // ПРОВЕРКА НА ПУСТОТУ И КОЛЛИЗИИ
        if (tmpShirina > shirina || tmpDlina > dlina)
        {
            Vector3 halfSize = new Vector3(tmpShirina / 2f - 0.5f, 1f, tmpDlina / 2f - 0.5f);
            Vector3[] corners = {
                novayaMirovayaPozitsiya + ishodnyyRotation * new Vector3(halfSize.x, 0, halfSize.z),
                novayaMirovayaPozitsiya + ishodnyyRotation * new Vector3(-halfSize.x, 0, halfSize.z),
                novayaMirovayaPozitsiya + ishodnyyRotation * new Vector3(halfSize.x, 0, -halfSize.z),
                novayaMirovayaPozitsiya + ishodnyyRotation * new Vector3(-halfSize.x, 0, -halfSize.z)
            };
            foreach (var corner in corners)
            {
                if (!Physics.Raycast(corner + Vector3.up * 10f, Vector3.down, out _, 20f, maskaTerreina)) return;
            }

            Collider[] hits = Physics.OverlapBox(novayaMirovayaPozitsiya + Vector3.up * 1f, new Vector3(tmpShirina / 2f - 0.5f, 1f, tmpDlina / 2f - 0.5f), ishodnyyRotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.transform.IsChildOf(transform) || h.transform == transform) continue;
                if (h.GetComponentInParent<UniversalSekciya>() != null || h.GetComponentInParent<KlumbaTile>() != null) return;
            }
        }

        shirina = tmpShirina;
        dlina = tmpDlina;
        transform.position = novayaMirovayaPozitsiya;

        Vector3 delta = novayaMirovayaPozitsiya - starayaPozitsiya;
        if (delta.sqrMagnitude > 0.000001f)
        {
            Vector3 localDelta = Quaternion.Inverse(transform.rotation) * delta;
            foreach (var d in derevya) if (d != null) d.transform.localPosition -= localDelta;
            foreach (var k in kusty) if (k != null) k.transform.localPosition -= localDelta;
        }

        PostroitPodlozhku();
        ObnovitKollayder();
        UdalitZaGranitsami();
        ZapolnitPustotu();
    }

    // Прижимает все деревья и кусты секции к поверхности земли.
    // Нужно после масштабирования секции слайдером размера: при увеличении
    // масштаба локальные координаты растений умножаются, и они начинают
    // висеть в воздухе.
    public void PrizhatRasteniyaKZemle()
    {
        PrizhatSpisokKZemle(derevya);
        PrizhatSpisokKZemle(kusty);
    }

    private void PrizhatSpisokKZemle(List<GameObject> spisok)
    {
        foreach (var rastenie in spisok)
        {
            if (rastenie == null) continue;
            Vector3 pos = rastenie.transform.position;
            float zemlya = PoluchitVisotuZemli(pos);
            rastenie.transform.position = new Vector3(pos.x, zemlya, pos.z);
        }
    }

    // Высота земли под точкой: луч вниз, игнорируя любые насаждения
    // (чтобы не встать на крону дерева, забор клумбы или подложку секции)
    private float PoluchitVisotuZemli(Vector3 mirovaya)
    {
        RaycastHit[] hits = Physics.RaycastAll(mirovaya + Vector3.up * 100f, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<Nasazhdenie>() != null) continue;
            if (h.collider.GetComponentInParent<UniversalSekciya>() != null) continue;
            if (h.collider.GetComponentInParent<KlumbaTile>() != null) continue;
            if (h.collider.GetComponentInParent<GazonTile>() != null) continue;
            return h.point.y;
        }
        return mirovaya.y;
    }

    public void ZakonchitRastyagivanie()
    {
        if (!rastyagivaem) return;
        rastyagivaem = false;
        gran = GranRastyagivaniya.Net;

        Vector3 centr = transform.position;
        float vysotaCentra = PoluchitVisotuTerreina(centr);
        transform.position = new Vector3(centr.x, vysotaCentra, centr.z);

        PostroitPodlozhku();
        ObnovitKollayder();
        PrizhatRasteniyaKZemle();
    }
}
