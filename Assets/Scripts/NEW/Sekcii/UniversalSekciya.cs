using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class UniversalSekciya : MonoBehaviour
{
    public enum GranRastyagivaniya { Net, Pered, Zad, Levo, Pravo }

    [Header("Ðàçìåðû ñåêöèè")]
    public float shirina = 20f;
    public float dlina = 20f;
    public float minRazmer = 5f;
    public float maxRazmer = 100f;

    [Header("Ìèíèìàëüíîå ðàññòîÿíèå ìåæäó ðàñòåíèÿìè")]
    public float shagDerevya = 3f;
    public float shagKusty = 1f;

    [Header("Ñëîé òåððåéíà")]
    public LayerMask maskaTerreina;

    public bool etoPrizrak = false;

    private Mesh mesh;
    private BoxCollider boxCollider;

    private List<GameObject> derevya = new List<GameObject>();
    private List<GameObject> kusty = new List<GameObject>();
    private List<GameObject> vybrannyeDerevya;
    private List<GameObject> vybrannyeKusty;
    private float plotnostSekcii;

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
            vybrannyeDerevya = VyborSekcii.Derevya.FindAll(p => p != null);
            vybrannyeKusty = VyborSekcii.Kusty.FindAll(p => p != null);
            plotnostSekcii = Mathf.Clamp01(VyborSekcii.Plotnost);
            ZapolnitPustotu();
        }
    }

    // ÍÎÂÛÉ ÌÅÒÎÄ: Äîáàâëåíèå ðàñòåíèÿ, ïîñàæåííîãî âðó÷íóþ
    public void DobavitRastenie(GameObject obj)
    {
        if (obj == null) return;
        Nasazhdenie nas = obj.GetComponent<Nasazhdenie>();
        if (nas != null)
        {
            if (nas.kategoriya == "Деревья" && !derevya.Contains(obj)) derevya.Add(obj);
            else if (nas.kategoriya == "Кусты" && !kusty.Contains(obj)) kusty.Add(obj);

            obj.transform.SetParent(transform);
        }
    }

    public void ZamenitRastenie(GameObject staroe, GameObject novoe)
    {
        derevya.Remove(staroe);
        kusty.Remove(staroe);
        DobavitRastenie(novoe);
    }

    private float PoluchitVisotuTerreina(Vector3 mirovaya)
    {
        if (Physics.Raycast(mirovaya + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f, maskaTerreina))
            return hit.point.y;
        return mirovaya.y;
    }

    public void ObnovitPodlozhku()
    {
        if (mesh == null) return;
        PostroitPodlozhku();
        ObnovitKollayder();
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
                mirovaya.y = PoluchitVisotuTerreina(mirovaya);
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
        if (etoPrizrak || vybrannyeDerevya == null || vybrannyeKusty == null) return;
        derevya.RemoveAll(p => p == null);
        kusty.RemoveAll(p => p == null);
        vybrannyeDerevya.RemoveAll(p => p == null);
        vybrannyeKusty.RemoveAll(p => p == null);
        float area = Mathf.Max(0f, shirina * dlina);
        float treeStep = Mathf.Max(0.1f, shagDerevya);
        float bushStep = Mathf.Max(0.1f, shagKusty);
        int maxTreesSlots = Mathf.FloorToInt(area / (treeStep * treeStep));
        int maxBushesSlots = Mathf.FloorToInt(area / (bushStep * bushStep));

        int targetTrees = Mathf.RoundToInt(maxTreesSlots * plotnostSekcii);
        int targetBushes = Mathf.RoundToInt(maxBushesSlots * plotnostSekcii);

        if (vybrannyeDerevya.Count > 0)
        {
            int treesToAdd = targetTrees - derevya.Count;
            int attempts = 0;
            while (treesToAdd > 0 && attempts < 128)
            {
                attempts++;
                float lx = Random.Range(-shirina / 2f, shirina / 2f);
                float lz = Random.Range(-dlina / 2f, dlina / 2f);
                Vector3 pos = transform.TransformPoint(new Vector3(lx, 0, lz));
                pos.y = PoluchitVisotuTerreina(pos);

                bool tooClose = false;
                foreach (var d in derevya)
                {
                    if (d != null && Vector3.Distance(d.transform.position, pos) < treeStep) { tooClose = true; break; }
                }

                if (!tooClose)
                {
                    GameObject prefab = vybrannyeDerevya[Random.Range(0, vybrannyeDerevya.Count)];
                    if (prefab != null)
                    {
                        GameObject obj = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0), transform);
                        Nasazhdenie nas = obj.GetComponent<Nasazhdenie>();
                        if (nas != null) nas.sourcePrefab = prefab;
                        derevya.Add(obj);
                        treesToAdd--;
                        attempts = 0;
                    }
                }
            }
        }

        if (vybrannyeKusty.Count > 0)
        {
            int bushesToAdd = targetBushes - kusty.Count;
            int attempts = 0;
            while (bushesToAdd > 0 && attempts < 128)
            {
                attempts++;
                float lx = Random.Range(-shirina / 2f, shirina / 2f);
                float lz = Random.Range(-dlina / 2f, dlina / 2f);
                Vector3 pos = transform.TransformPoint(new Vector3(lx, 0, lz));
                pos.y = PoluchitVisotuTerreina(pos);

                bool tooClose = false;
                foreach (var b in kusty)
                {
                    if (b != null && Vector3.Distance(b.transform.position, pos) < bushStep) { tooClose = true; break; }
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
                    GameObject prefab = vybrannyeKusty[Random.Range(0, vybrannyeKusty.Count)];
                    if (prefab != null)
                    {
                        GameObject obj = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0), transform);
                        Nasazhdenie nas = obj.GetComponent<Nasazhdenie>();
                        if (nas != null) nas.sourcePrefab = prefab;
                        kusty.Add(obj);
                        bushesToAdd--;
                        attempts = 0;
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

    public Vector3 ProektirovatLuchNaPloskost(Vector3 nachalo, Vector3 napravlenie)
    {
        if (Mathf.Abs(napravlenie.y) < 0.001f) return nachalo;
        float t = (transform.position.y - nachalo.y) / napravlenie.y;
        return (t < 0f) ? nachalo : nachalo + t * napravlenie;
    }

    public bool NachatRastyagivanie(Vector3 tochkaMirovaya)
    {
        Vector3 mestnaya = transform.InverseTransformPoint(tochkaMirovaya);
        float doPravoy = shirina / 2f - mestnaya.x;
        float doLevoy = mestnaya.x - (-shirina / 2f);
        float doPeredney = mestnaya.z - (-dlina / 2f);
        float doZadney = dlina / 2f - mestnaya.z;

        float minDist = doLevoy; gran = GranRastyagivaniya.Levo;
        if (doPravoy < minDist) { minDist = doPravoy; gran = GranRastyagivaniya.Pravo; }
        if (doPeredney < minDist) { minDist = doPeredney; gran = GranRastyagivaniya.Pered; }
        if (doZadney < minDist) { minDist = doZadney; gran = GranRastyagivaniya.Zad; }

        ishodnayaPozitsiya = transform.position;
        ishodnyyRotation = transform.rotation;

        if (gran == GranRastyagivaniya.Pravo) yakorLokalnyyX = -shirina / 2f;
        else if (gran == GranRastyagivaniya.Levo) yakorLokalnyyX = shirina / 2f;
        else if (gran == GranRastyagivaniya.Pered) yakorLokalnyyZ = dlina / 2f;
        else if (gran == GranRastyagivaniya.Zad) yakorLokalnyyZ = -dlina / 2f;

        rastyagivaem = true;
        return true;
    }

    public void ObnovitRastyagivanie(Vector3 nachaloLucha, Vector3 napravlenieLucha)
    {
        if (!rastyagivaem) return;

        Vector3 toMirovaya = ProektirovatLuchNaPloskost(nachaloLucha, napravlenieLucha);
        Vector3 smeshchenie = toMirovaya - ishodnayaPozitsiya;
        Vector3 lokalnaya = Quaternion.Inverse(ishodnyyRotation) * smeshchenie;
        Vector3 novyyLokalnyyCentr = Vector3.zero;

        Vector3 starayaPozitsiya = transform.position;

        float tmpShirina = shirina;
        float tmpDlina = dlina;

        switch (gran)
        {
            case GranRastyagivaniya.Pravo:
                tmpShirina = Mathf.Clamp(lokalnaya.x - yakorLokalnyyX, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(yakorLokalnyyX + tmpShirina / 2f, 0f, 0f);
                break;
            case GranRastyagivaniya.Levo:
                tmpShirina = Mathf.Clamp(yakorLokalnyyX - lokalnaya.x, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(yakorLokalnyyX - tmpShirina / 2f, 0f, 0f);
                break;
            case GranRastyagivaniya.Pered:
                tmpDlina = Mathf.Clamp(yakorLokalnyyZ - lokalnaya.z, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(0f, 0f, yakorLokalnyyZ - tmpDlina / 2f);
                break;
            case GranRastyagivaniya.Zad:
                tmpDlina = Mathf.Clamp(lokalnaya.z - yakorLokalnyyZ, minRazmer, maxRazmer);
                novyyLokalnyyCentr = new Vector3(0f, 0f, yakorLokalnyyZ + tmpDlina / 2f);
                break;
        }

        Vector3 novayaMirovayaPozitsiya = ishodnayaPozitsiya + ishodnyyRotation * novyyLokalnyyCentr;
        novayaMirovayaPozitsiya.y = PoluchitVisotuTerreina(novayaMirovayaPozitsiya);

        // ÏÐÎÂÅÐÊÀ ÍÀ ÏÓÑÒÎÒÓ È ÊÎËËÈÇÈÈ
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

        if (Mathf.Abs(shirina - tmpShirina) < 0.01f &&
            Mathf.Abs(dlina - tmpDlina) < 0.01f &&
            (novayaMirovayaPozitsiya - transform.position).sqrMagnitude < 0.0001f) return;
        shirina = tmpShirina;
        dlina = tmpDlina;
        transform.position = novayaMirovayaPozitsiya;

        Vector3 delta = novayaMirovayaPozitsiya - starayaPozitsiya;
        if (delta.sqrMagnitude > 0.000001f)
        {
            Vector3 localDelta = transform.InverseTransformVector(delta);
            foreach (var d in derevya) if (d != null) d.transform.localPosition -= localDelta;
            foreach (var k in kusty) if (k != null) k.transform.localPosition -= localDelta;
        }

        PostroitPodlozhku();
        ObnovitKollayder();
        UdalitZaGranitsami();
    }

    // Ïðèæèìàåò âñå äåðåâüÿ è êóñòû ñåêöèè ê ïîâåðõíîñòè çåìëè.
    // Íóæíî ïîñëå ìàñøòàáèðîâàíèÿ ñåêöèè ñëàéäåðîì ðàçìåðà: ïðè óâåëè÷åíèè
    // ìàñøòàáà ëîêàëüíûå êîîðäèíàòû ðàñòåíèé óìíîæàþòñÿ, è îíè íà÷èíàþò
    // âèñåòü â âîçäóõå.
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

    // Âûñîòà çåìëè ïîä òî÷êîé: ëó÷ âíèç, èãíîðèðóÿ ëþáûå íàñàæäåíèÿ
    // (÷òîáû íå âñòàòü íà êðîíó äåðåâà, çàáîð êëóìáû èëè ïîäëîæêó ñåêöèè)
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
        ZapolnitPustotu();
        PrizhatRasteniyaKZemle();
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
