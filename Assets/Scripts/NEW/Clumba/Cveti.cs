using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class Cveti : MonoBehaviour
{
    public Transform tochkaStarta;
    public float dlinaLucha = 30f;
    public Material materialLucha;
    public Material materialPrizraka;
    public Color tsvetPopal = Color.green;
    public Color tsvetNePopal = Color.red;
    public Transform kontejnerCvetovVnezony;

    [Header("Настройки кисти")]
    [Range(0.1f, 3f)] public float diametrKisti = 0.5f;
    public float minimalnoeRasstoyanie = 0.3f;
    public float skorostPosadki = 0.05f;
    public GameObject prefabIndikatoraKisti;
    private GameObject indikatorKisti;

    [Header("Действие посадки цветов (триггер)")]
    [SerializeField] private InputActionReference placeFlowerRef;

    private LineRenderer luch;
    private Material matLuchKopiya;
    private System.IDisposable podpiskaVvoda;
    private GhostPreviewHandle prizrak;
    private KlumbaTile tekushayaKlumba;
    private Vector3 tochkaPopadaniya;
    private bool popalNaPoverhnost = false;
    private bool risuem = false;
    private float vremyaSleduyuscheyPosadki = 0f;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2; luch.useWorldSpace = true; luch.startWidth = 0.01f; luch.endWidth = 0.01f;
        luch.enabled = false;
        if (materialLucha != null) luch.material = materialLucha;
        else { Shader s = Shader.Find("Universal Render Pipeline/Unlit"); if (s != null) luch.material = new Material(s); }
        matLuchKopiya = luch.material;
        prizrak = new GhostPreviewHandle(materialPrizraka);
        if (prefabIndikatoraKisti != null)
        {
            indikatorKisti = Instantiate(prefabIndikatoraKisti);
            indikatorKisti.SetActive(false);
        }
    }

    void OnEnable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = VrInputRouter.Instance.Subscribe(this, placeFlowerRef, "Посадка цветов кистью", NachatPosadku, ZakonchitPosadku);
    }

    void OnDisable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = null;
        if (luch != null) luch.enabled = false;
        prizrak.Skryt();
        if (indikatorKisti != null) indikatorKisti.SetActive(false);
    }

    void OnDestroy()
    {
        prizrak?.Osvobodit();
    }

    void LateUpdate()
    {
        if (SostoyanieMenyu.AnyMenuOpen)
        {
            luch.enabled = false;
            prizrak.Skryt();
            if (indikatorKisti != null) indikatorKisti.SetActive(false);
            return;
        }
        GameObject prefab = VyborInstrumenta.TekushiyPrefab;
        if (prefab == null) { luch.enabled = false; prizrak.Skryt(); indikatorKisti.SetActive(false); return; }
        Nasazhdenie nas = prefab.GetComponent<Nasazhdenie>();
        if (nas == null || nas.KategoriyaTip != PlantCategory.Flower) { luch.enabled = false; prizrak.Skryt(); indikatorKisti.SetActive(false); return; }
        if (!luch.enabled) luch.enabled = true;

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward, konets = nachalo + napravlenie * dlinaLucha;
        popalNaPoverhnost = false;
        tekushayaKlumba = null;

        if (TerrainSurfaceResolver.PervoyePopadanie(nachalo, napravlenie, dlinaLucha, out RaycastHit hit))
        {
            KlumbaTile klumba = hit.collider.GetComponentInParent<KlumbaTile>();

            if (TerrainSurfaceResolver.EtoDerevoIliKust(hit.collider))
            {
                popalNaPoverhnost = false;
            }
            else if (klumba != null)
            {
                if (PlacementValidator.TochkaVnutriKlumby(klumba, hit.point, 0.02f))
                {
                    popalNaPoverhnost = true;
                    tekushayaKlumba = klumba;
                    tochkaPopadaniya = hit.point;
                    konets = hit.point;
                }
            }
            else
            {
                popalNaPoverhnost = true;
                tochkaPopadaniya = hit.point;
                konets = hit.point;
            }

            if (popalNaPoverhnost)
            {
                // Ищем землю (игнорируем все подложки и растения)
                if (TerrainSurfaceResolver.NaytiZemlyuPodTochkoy(hit.point, 5f, 10f, out Vector3 tochkaZemli))
                {
                    tochkaPopadaniya = tochkaZemli;
                    konets = tochkaPopadaniya;
                }

                prizrak.Pokazat(prefab, tochkaPopadaniya);
                if (indikatorKisti != null)
                {
                    indikatorKisti.SetActive(true);
                    indikatorKisti.transform.position = tochkaPopadaniya + Vector3.up * 0.02f;
                    indikatorKisti.transform.localScale = new Vector3(diametrKisti, 0.01f, diametrKisti);
                }
                if (risuem && Time.time >= vremyaSleduyuscheyPosadki)
                {
                    PosaditKistyu(prefab);
                    vremyaSleduyuscheyPosadki = Time.time + skorostPosadki;
                }
            }
            else { prizrak.Skryt(); indikatorKisti.SetActive(false); }
        }
        else { prizrak.Skryt(); indikatorKisti.SetActive(false); }

        luch.SetPosition(0, nachalo);
        luch.SetPosition(1, konets);
        UstanovitTsvetLucha(popalNaPoverhnost ? tsvetPopal : tsvetNePopal);
    }

    private void NachatPosadku(InputAction.CallbackContext ctx)
    {
        if (SostoyanieMenyu.AnyMenuOpen) return;
        risuem = true;
        if (VyborInstrumenta.TekushiyPrefab != null && popalNaPoverhnost)
        {
            Nasazhdenie nas = VyborInstrumenta.TekushiyPrefab.GetComponent<Nasazhdenie>();
            if (nas != null && nas.KategoriyaTip == PlantCategory.Flower) PosaditOdinochno(VyborInstrumenta.TekushiyPrefab, tochkaPopadaniya);
        }
    }

    private void ZakonchitPosadku(InputAction.CallbackContext ctx) { risuem = false; }

    private void PosaditOdinochno(GameObject prefab, Vector3 pos)
    {
        Transform parent = (tekushayaKlumba != null) ? tekushayaKlumba.kontejnerCvetov : kontejnerCvetovVnezony;
        GameObject novoe = Instantiate(prefab, pos, Quaternion.Euler(0, Random.Range(0, 360), 0), parent);
        Nasazhdenie nas = novoe.GetComponent<Nasazhdenie>();
        if (nas != null) nas.sourcePrefab = prefab;
    }

    private void PosaditKistyu(GameObject prefab)
    {
        int popytki = 0;
        float radius = diametrKisti / 2f;
        while (popytki < 15)
        {
            popytki++;
            Vector2 sluchaynayaTochka = Random.insideUnitCircle * radius;
            Vector3 mirovayaTochka = tochkaPopadaniya + new Vector3(sluchaynayaTochka.x, 0, sluchaynayaTochka.y);

            if (tekushayaKlumba != null)
            {
                if (!PlacementValidator.TochkaVnutriKlumby(tekushayaKlumba, mirovayaTochka, 0.02f)) continue;
            }

            if (!TerrainSurfaceResolver.NaytiZemlyuPodTochkoy(mirovayaTochka, 5f, 10f, out Vector3 tochkaZemli)) continue;
            mirovayaTochka = tochkaZemli;

            bool mestoSvobodno = true;
            Collider[] overlapColliders = Physics.OverlapSphere(mirovayaTochka, minimalnoeRasstoyanie, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in overlapColliders)
            {
                Nasazhdenie overlapNas = col.GetComponentInParent<Nasazhdenie>();
                if (overlapNas != null && overlapNas.KategoriyaTip == PlantCategory.Flower) { mestoSvobodno = false; break; }
            }

            if (mestoSvobodno) { PosaditOdinochno(prefab, mirovayaTochka); break; }
        }
    }

    private void UstanovitTsvetLucha(Color c)
    {
        if (matLuchKopiya == null) return;
        if (matLuchKopiya.HasProperty("_BaseColor")) matLuchKopiya.SetColor("_BaseColor", c);
        else if (matLuchKopiya.HasProperty("_Color")) matLuchKopiya.SetColor("_Color", c);
    }
}