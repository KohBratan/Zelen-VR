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
    public LayerMask maskaZemli = (1 << 3) | (1 << 6);

    [Header("Настройки кисти")]
    [Range(0.1f, 3f)] public float diametrKisti = 0.5f;
    public float minimalnoeRasstoyanie = 0.3f;
    public float skorostPosadki = 0.05f;
    public GameObject prefabIndikatoraKisti;
    private GameObject indikatorKisti;

    public InputActionAsset naborDeistvii;
    public string imyaKarty = "XRI Left Interaction";
    public string imyaDeistviya = "PlaceFlower";

    private LineRenderer luch;
    private Material matLuchKopiya;
    private InputAction deistvie;
    private GameObject prizrak;
    private GameObject prefabPrizrak;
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
        if (naborDeistvii != null)
        {
            var k = naborDeistvii.FindActionMap(imyaKarty);
            if (k != null) deistvie = k.FindAction(imyaDeistviya);
        }
        if (prefabIndikatoraKisti != null)
        {
            indikatorKisti = Instantiate(prefabIndikatoraKisti);
            foreach (var col in indikatorKisti.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            indikatorKisti.SetActive(false);
        }
    }

    void OnEnable() { if (deistvie != null) { deistvie.performed += NachatPosadku; deistvie.canceled += ZakonchitPosadku; deistvie.Enable(); } }
    void OnDisable() { SbrositPosadku(); if (deistvie != null) { deistvie.performed -= NachatPosadku; deistvie.canceled -= ZakonchitPosadku; } if (luch != null) luch.enabled = false; SpryatatPrizrak(); if (indikatorKisti != null) indikatorKisti.SetActive(false); }

    void OnDestroy()
    {
        UnichtozhitPrizrak();
        if (indikatorKisti != null) Destroy(indikatorKisti);
    }

    void LateUpdate()
    {
        ObnovitPozitsiyu();
    }

    private void ObnovitPozitsiyu()
    {
        if (SostoyanieMenyu.AnyMenuOpen)
        {
            SbrositPosadku();
            luch.enabled = false;
            SpryatatPrizrak();
            if (indikatorKisti != null) indikatorKisti.SetActive(false);
            return;
        }
        GameObject prefab = VyborInstrumenta.TekushiyPrefab;
        if (prefab == null) { SbrositPosadku(); luch.enabled = false; SpryatatPrizrak(); if (indikatorKisti != null) indikatorKisti.SetActive(false); return; }
        Nasazhdenie nas = prefab.GetComponent<Nasazhdenie>();
        if (nas == null || nas.kategoriya != "Цветы") { SbrositPosadku(); luch.enabled = false; SpryatatPrizrak(); if (indikatorKisti != null) indikatorKisti.SetActive(false); return; }
        if (!luch.enabled) luch.enabled = true;

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward, konets = nachalo + napravlenie * dlinaLucha;
        popalNaPoverhnost = false;
        tekushayaKlumba = null;

        if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hit, dlinaLucha, ~0, QueryTriggerInteraction.Ignore))
        {

            KlumbaTile klumba = hit.collider.GetComponentInParent<KlumbaTile>();
            UniversalSekciya sek = hit.collider.GetComponentInParent<UniversalSekciya>();
            GazonTile gazon = hit.collider.GetComponentInParent<GazonTile>();
            Nasazhdenie hitNas = hit.collider.GetComponentInParent<Nasazhdenie>();

            if (hitNas != null && (hitNas.kategoriya == "Деревья" || hitNas.kategoriya == "Кусты"))
            {
                popalNaPoverhnost = false;
            }
            else if (klumba != null)
            {
                Vector3 localHit = klumba.transform.InverseTransformPoint(hit.point);
                float otstup = klumba.tolshinaZabora + 0.02f;
                float maxX = (klumba.shirina / 2f) - otstup;
                float maxZ = (klumba.dlina / 2f) - otstup;

                if (Mathf.Abs(localHit.x) <= maxX && Mathf.Abs(localHit.z) <= maxZ)
                {
                    popalNaPoverhnost = true;
                    tekushayaKlumba = klumba;
                    tochkaPopadaniya = hit.point;
                    konets = hit.point;
                }
            }
            else if (sek != null || gazon != null || (hitNas != null && hitNas.kategoriya == "Цветы") ||
                     (maskaZemli.value & (1 << hit.collider.gameObject.layer)) != 0)
            {
                popalNaPoverhnost = true;
                tochkaPopadaniya = hit.point;
                konets = hit.point;
            }

            if (popalNaPoverhnost)
            {
                if (!NaytiZemlyu(hit.point, out tochkaPopadaniya))
                {
                    popalNaPoverhnost = false;
                    SpryatatPrizrak();
                    if (indikatorKisti != null) indikatorKisti.SetActive(false);
                    luch.SetPosition(0, nachalo);
                    luch.SetPosition(1, konets);
                    UstanovitTsvetLucha(tsvetNePopal);
                    return;
                }
                konets = tochkaPopadaniya;
                PokazatPrizrak(prefab, tochkaPopadaniya);
                if (indikatorKisti != null)
                {
                    indikatorKisti.SetActive(true);
                    indikatorKisti.transform.position = tochkaPopadaniya + Vector3.up * 0.02f;
                    indikatorKisti.transform.localScale = new Vector3(diametrKisti, 0.01f, diametrKisti);
                }
                if (risuem && Time.time >= vremyaSleduyuscheyPosadki)
                {
                    PosaditKistyu(prefab);
                    vremyaSleduyuscheyPosadki = Time.time + Mathf.Max(0.01f, skorostPosadki);
                }
            }
            else { SpryatatPrizrak(); if (indikatorKisti != null) indikatorKisti.SetActive(false); }
        }
        else { SpryatatPrizrak(); if (indikatorKisti != null) indikatorKisti.SetActive(false); }

        luch.SetPosition(0, nachalo);
        luch.SetPosition(1, konets);
        UstanovitTsvetLucha(popalNaPoverhnost ? tsvetPopal : tsvetNePopal);
    }

    private void NachatPosadku(InputAction.CallbackContext ctx)
    {
        if (SostoyanieMenyu.AnyMenuOpen) return;
        GameObject prefab = VyborInstrumenta.TekushiyPrefab;
        Nasazhdenie nas = prefab != null ? prefab.GetComponent<Nasazhdenie>() : null;
        if (nas == null || nas.kategoriya != "Цветы") return;
        risuem = false;
        Physics.SyncTransforms();
        ObnovitPozitsiyu();
        risuem = true;
        vremyaSleduyuscheyPosadki = Time.time;
        if (popalNaPoverhnost && prefabPrizrak == prefab && MestoSvobodno(tochkaPopadaniya))
        {
            PosaditOdinochno(prefab, tochkaPopadaniya);
            vremyaSleduyuscheyPosadki = Time.time + Mathf.Max(0.01f, skorostPosadki);
        }
    }

    private void SbrositPosadku()
    {
        risuem = false;
        popalNaPoverhnost = false;
        tekushayaKlumba = null;
        vremyaSleduyuscheyPosadki = 0f;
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
                Vector3 localPos = tekushayaKlumba.transform.InverseTransformPoint(mirovayaTochka);
                float otstup = tekushayaKlumba.tolshinaZabora + 0.02f;
                if (Mathf.Abs(localPos.x) > (tekushayaKlumba.shirina / 2f) - otstup || Mathf.Abs(localPos.z) > (tekushayaKlumba.dlina / 2f) - otstup) continue;
            }

            if (!NaytiZemlyu(mirovayaTochka, out Vector3 zemlya)) continue;
            mirovayaTochka = zemlya;

            if (MestoSvobodno(mirovayaTochka)) { PosaditOdinochno(prefab, mirovayaTochka); break; }
        }
    }

    private bool NaytiZemlyu(Vector3 pos, out Vector3 zemlya)
    {
        zemlya = pos;
        float blizhe = float.MaxValue;
        bool found = false;
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 5f, Vector3.down, 10f, maskaZemli, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit.collider.GetComponentInParent<Nasazhdenie>() != null ||
                hit.collider.GetComponentInParent<KlumbaTile>() != null ||
                hit.collider.GetComponentInParent<UniversalSekciya>() != null ||
                hit.collider.GetComponentInParent<GazonTile>() != null) continue;
            float distance = Mathf.Abs(hit.point.y - pos.y);
            if (distance >= blizhe) continue;
            blizhe = distance;
            zemlya = hit.point;
            found = true;
        }
        return found;
    }

    private bool MestoSvobodno(Vector3 pos)
    {
        if (minimalnoeRasstoyanie <= 0f) return true;
        Collider[] colliders = Physics.OverlapSphere(pos, minimalnoeRasstoyanie, ~0, QueryTriggerInteraction.Ignore);
        foreach (var col in colliders)
        {
            Nasazhdenie nas = col.GetComponentInParent<Nasazhdenie>();
            if (nas != null && nas.kategoriya == "Цветы") return false;
        }
        return true;
    }

    private void UstanovitTsvetLucha(Color c)
    {
        if (matLuchKopiya == null) return;
        if (matLuchKopiya.HasProperty("_BaseColor")) matLuchKopiya.SetColor("_BaseColor", c);
        else if (matLuchKopiya.HasProperty("_Color")) matLuchKopiya.SetColor("_Color", c);
    }

    private void PokazatPrizrak(GameObject prefab, Vector3 pos)
    {
        if (prefabPrizrak != prefab) { UnichtozhitPrizrak(); SozdatPrizrak(prefab); }
        if (prizrak != null) { prizrak.SetActive(true); prizrak.transform.position = pos; }
    }
    private void SpryatatPrizrak() { if (prizrak != null) prizrak.SetActive(false); }
    private void SozdatPrizrak(GameObject prefab)
    {
        prefabPrizrak = prefab;
        prizrak = Instantiate(prefab);
        Collider[] cols = prizrak.GetComponentsInChildren<Collider>(true);
        foreach (var c in cols) c.enabled = false;
        if (materialPrizraka != null)
        {
            Renderer[] rends = prizrak.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = materialPrizraka;
                r.sharedMaterials = mats;
            }
        }
    }
    private void UnichtozhitPrizrak() { if (prizrak != null) Destroy(prizrak); prizrak = null; prefabPrizrak = null; }
}