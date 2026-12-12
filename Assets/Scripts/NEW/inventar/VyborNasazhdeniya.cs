using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class VyborNasazhdeniya : MonoBehaviour
{
    public InventarDeystviy inventar;
    public Transform tochkaStarta;
    public LayerMask maskaPoiska = ~0;
    public LayerMask maskaTerreina;
    public float dlinaLucha = 30f;
    public Material materialLucha;
    public Material materialPodsvetki;
    public Color tsvetNaNasazhdenii = Color.red;
    public Color tsvetPustoi = Color.white;
    public InputActionAsset naborDeistvii;
    public string imyaKarty = "XRI Right Interaction";
    public string imyaDeistviya = "PickTool";
    public string imyaKartyGrip = "XRI Right Interaction";
    public string imyaDeistviyaGrip = "MoveTool";

    [Header("=== Ëàñòèê äëÿ öâåòîâ ===")]
    public Cveti skriptPosadkiCvetov;
    public GameObject prefabIndikatoraLastika;
    private GameObject indikatorLastika;
    private bool rezhimLastika = false;
    private float vremyaSleduyuschegoUdaleniya = 0f;

    private LineRenderer luch;
    private Material materialLuchaKopiya;
    private InputAction deistvieTriggera, deistvieGrip;

    private Nasazhdenie navedennoe, navedennayaChast, vybrannoe, peremeshchaemyi;
    private GazonTile rastyagivaemyiGazon;
    private UniversalSekciya rastyagivaemayaSekciya;
    private KlumbaTile rastyagivaemayaKlumba;

    private Vector3 poslednyayaTochka, poslednyayaNapravlenie, poslednyayaNachalo;
    private bool estTochka = false;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2; luch.useWorldSpace = true; luch.startWidth = 0.01f; luch.endWidth = 0.01f;
        luch.enabled = false;
        if (materialLucha != null) luch.material = materialLucha;
        else { Shader s = Shader.Find("Universal Render Pipeline/Unlit"); if (s != null) luch.material = new Material(s); }
        materialLuchaKopiya = luch.material;

        if (naborDeistvii == null) return;
        var k = naborDeistvii.FindActionMap(imyaKarty); if (k != null) deistvieTriggera = k.FindAction(imyaDeistviya);
        var kg = naborDeistvii.FindActionMap(imyaKartyGrip); if (kg != null) deistvieGrip = kg.FindAction(imyaDeistviyaGrip);

        if (prefabIndikatoraLastika != null)
        {
            indikatorLastika = Instantiate(prefabIndikatoraLastika);
            foreach (var col in indikatorLastika.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            indikatorLastika.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (deistvieTriggera != null) { deistvieTriggera.performed += NazhatieTriggera; deistvieTriggera.Enable(); }
        if (deistvieGrip != null) { deistvieGrip.performed += NazhatieGrip; deistvieGrip.canceled += OtpuskanieGrip; deistvieGrip.Enable(); }
    }

    void OnDisable()
    {
        if (deistvieTriggera != null) deistvieTriggera.performed -= NazhatieTriggera;
        if (deistvieGrip != null) { deistvieGrip.performed -= NazhatieGrip; deistvieGrip.canceled -= OtpuskanieGrip; }
        luch.enabled = false;
        SbrositVydelenie();
        estTochka = false;
    }

    void OnDestroy()
    {
        if (indikatorLastika != null) Destroy(indikatorLastika);
    }

    public void VklyuchitRezhimLastika()
    {
        rezhimLastika = true;
        vremyaSleduyuschegoUdaleniya = 0f;
        if (indikatorLastika != null) indikatorLastika.SetActive(false);
    }

    public void VyklyuchitRezhimLastika()
    {
        rezhimLastika = false;
        if (indikatorLastika != null) indikatorLastika.SetActive(false);
    }

    void LateUpdate()
    {
        if (!SostoyanieMenyu.InventoryOpen) { luch.enabled = false; SbrositVydelenie(); return; }

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward, konets = nachalo + napravlenie * dlinaLucha;

        if (rezhimLastika)
        {
            if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hitLastika, dlinaLucha, ~0, QueryTriggerInteraction.Ignore))
            {
                konets = hitLastika.point;
                float radius = skriptPosadkiCvetov != null ? skriptPosadkiCvetov.diametrKisti : 0.5f;
                if (indikatorLastika != null)
                {
                    indikatorLastika.SetActive(true);
                    indikatorLastika.transform.position = hitLastika.point + Vector3.up * 0.02f;
                    indikatorLastika.transform.localScale = new Vector3(radius, 0.01f, radius);
                }
            }
            else if (indikatorLastika != null) indikatorLastika.SetActive(false);
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
            UstanovitTsvetLucha(Color.magenta);
            return;
        }

        if (rastyagivaemyiGazon != null)
        {
            rastyagivaemyiGazon.ObnovitRastyagivanie(nachalo, napravlenie);
            konets = rastyagivaemyiGazon.ProektirovatLuchNaPloskost(nachalo, napravlenie);
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
            UstanovitTsvetLucha(Color.yellow); return;
        }

        if (rastyagivaemayaSekciya != null)
        {
            rastyagivaemayaSekciya.ObnovitRastyagivanie(nachalo, napravlenie);
            konets = rastyagivaemayaSekciya.ProektirovatLuchNaPloskost(nachalo, napravlenie);
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
            UstanovitTsvetLucha(Color.yellow); return;
        }

        if (rastyagivaemayaKlumba != null)
        {
            rastyagivaemayaKlumba.ObnovitRastyagivanie(nachalo, napravlenie);
            konets = rastyagivaemayaKlumba.ProektirovatLuchNaPloskost(nachalo, napravlenie);
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
            UstanovitTsvetLucha(Color.yellow); return;
        }

        if (peremeshchaemyi != null)
        {
            if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hitT, dlinaLucha, maskaTerreina, QueryTriggerInteraction.Ignore))
            {
                Vector3 targetPos = hitT.point;

                if (peremeshchaemyi.kategoriya == "Цветы")
                {
                    KlumbaTile rodKlumba = peremeshchaemyi.GetComponentInParent<KlumbaTile>();
                    if (rodKlumba != null)
                    {
                        Vector3 localPos = rodKlumba.transform.InverseTransformPoint(targetPos);
                        float otstup = rodKlumba.tolshinaZabora + 0.02f;
                        float maxX = Mathf.Max(0f, (rodKlumba.shirina / 2f) - otstup);
                        float maxZ = Mathf.Max(0f, (rodKlumba.dlina / 2f) - otstup);

                        localPos.x = Mathf.Clamp(localPos.x, -maxX, maxX);
                        localPos.z = Mathf.Clamp(localPos.z, -maxZ, maxZ);

                        targetPos = rodKlumba.transform.TransformPoint(localPos);

                        if (Physics.Raycast(targetPos + Vector3.up * 5f, Vector3.down, out RaycastHit groundHit, 10f, maskaTerreina, QueryTriggerInteraction.Ignore))
                        {
                            targetPos.y = groundHit.point.y;
                        }
                        else targetPos = peremeshchaemyi.transform.position;
                    }
                }
                else if (peremeshchaemyi.kategoriya == "Секции")
                {
                    UniversalSekciya sek = peremeshchaemyi.GetComponentInParent<UniversalSekciya>();
                    float shirinaSek = 1f;
                    float dlinaSek = 1f;
                    if (sek != null)
                    {
                        shirinaSek = sek.shirina;
                        dlinaSek = sek.dlina;
                    }

                    Vector3 scale = peremeshchaemyi.transform.lossyScale;
                    Vector3 halfExtents = new Vector3(Mathf.Abs(shirinaSek * scale.x) / 2f, 1f, Mathf.Abs(dlinaSek * scale.z) / 2f);
                    Collider[] cols = Physics.OverlapBox(targetPos + Vector3.up * 0.5f, halfExtents, peremeshchaemyi.transform.rotation, ~0, QueryTriggerInteraction.Ignore);

                    bool zablokirovano = false;
                    foreach (var c in cols)
                    {
                        if (c.transform.IsChildOf(peremeshchaemyi.transform) || c.transform == peremeshchaemyi.transform) continue;

                        if (c.GetComponentInParent<KlumbaTile>() != null || c.GetComponentInParent<UniversalSekciya>() != null) { zablokirovano = true; break; }
                    }

                    if (!zablokirovano)
                    {
                        for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 corner = targetPos + peremeshchaemyi.transform.rotation * new Vector3(x * halfExtents.x, 0f, z * halfExtents.z);
                            if (!Physics.Raycast(corner + Vector3.up * 10f, Vector3.down, 20f, maskaTerreina, QueryTriggerInteraction.Ignore))
                                zablokirovano = true;
                        }
                    }
                    if (zablokirovano) targetPos = peremeshchaemyi.transform.position;
                }

                konets = targetPos;
                if ((peremeshchaemyi.transform.position - targetPos).sqrMagnitude > 0.0001f)
                {
                    peremeshchaemyi.transform.position = targetPos;
                    if (peremeshchaemyi.TryGetComponent<GazonTile>(out var gt)) gt.PerestroiMeshIKollayder();
                    if (peremeshchaemyi.TryGetComponent<UniversalSekciya>(out var sek))
                    {
                        sek.ObnovitPodlozhku();
                        sek.PrizhatRasteniyaKZemle();
                    }
                }
            }

            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
            UstanovitTsvetLucha(tsvetNaNasazhdenii); return;
        }

        Nasazhdenie obshiy = null, chast = null;
        if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hit, dlinaLucha, maskaPoiska, QueryTriggerInteraction.Ignore))
        {
            konets = hit.point; poslednyayaTochka = hit.point; poslednyayaNapravlenie = napravlenie; poslednyayaNachalo = nachalo; estTochka = true;

            Nasazhdenie nas = hit.collider.GetComponentInParent<Nasazhdenie>();
            if (nas != null)
            {
                UniversalSekciya sek = nas.GetComponentInParent<UniversalSekciya>();
                if (sek != null)
                {
                    obshiy = sek.GetComponent<Nasazhdenie>();
                    if (nas != obshiy) chast = nas;
                }
                else obshiy = nas;
            }
        }
        else { estTochka = false; poslednyayaNapravlenie = napravlenie; poslednyayaNachalo = nachalo; }

        ObnovitNavedenie(obshiy, chast);
        luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, konets);
        UstanovitTsvetLucha(obshiy != null ? tsvetNaNasazhdenii : tsvetPustoi);
    }

    public void VybratPosleZameny(Nasazhdenie novoe)
    {
        SbrositVydelenie();
        vybrannoe = novoe;
        if (inventar != null) inventar.UstanovitTekushiyObyekt(novoe);
        Podsvetit(novoe);
    }

    public void SbrositVydelenie()
    {
        SnyatPodsvetku(navedennoe); SnyatPodsvetku(navedennayaChast); SnyatPodsvetku(vybrannoe);

        if (rastyagivaemyiGazon != null) { rastyagivaemyiGazon.ZakonchitRastyagivanie(); rastyagivaemyiGazon = null; }
        if (rastyagivaemayaSekciya != null) { rastyagivaemayaSekciya.ZakonchitRastyagivanie(); rastyagivaemayaSekciya = null; }
        if (rastyagivaemayaKlumba != null) { rastyagivaemayaKlumba.ZakonchitRastyagivanie(); rastyagivaemayaKlumba = null; }

        navedennoe = null; navedennayaChast = null; vybrannoe = null;
        if (peremeshchaemyi != null && peremeshchaemyi.TryGetComponent<GazonTile>(out var gt)) gt.Postroit();
        peremeshchaemyi = null;
        estTochka = false;
        VyklyuchitRezhimLastika();
        if (inventar != null && inventar.tekushiyObyekt != null) inventar.UstanovitTekushiyObyekt(null);
    }

    private void ObnovitNavedenie(Nasazhdenie novoe, Nasazhdenie chast)
    {
        if (novoe == navedennoe && chast == navedennayaChast) return;
        if (navedennoe != null && navedennoe != vybrannoe) SnyatPodsvetku(navedennoe);
        navedennoe = novoe; navedennayaChast = chast;
        if (vybrannoe == null || vybrannoe != navedennoe)
            if (navedennoe != null && (vybrannoe == null || !vybrannoe.transform.IsChildOf(navedennoe.transform)))
                Podsvetit(navedennoe);
    }

    private void NazhatieTriggera(InputAction.CallbackContext ctx)
    {
        if (!SostoyanieMenyu.InventoryOpen) return;

        if (rezhimLastika)
        {
            Transform start = tochkaStarta != null ? tochkaStarta : transform;
            if (Time.time >= vremyaSleduyuschegoUdaleniya && Physics.Raycast(start.position, start.forward, out RaycastHit hitLast, dlinaLucha, ~0, QueryTriggerInteraction.Ignore))
            {
                float radius = skriptPosadkiCvetov != null ? (skriptPosadkiCvetov.diametrKisti / 2f) : 0.25f;
                Collider[] cols = Physics.OverlapSphere(hitLast.point, Mathf.Max(0f, radius), ~0, QueryTriggerInteraction.Ignore);

                foreach (var col in cols)
                {
                    Nasazhdenie nas = col.GetComponentInParent<Nasazhdenie>();
                    if (nas != null && !nas.ZafiksirovanoVHierarhii() && nas.kategoriya == "Цветы")
                    {
                        Destroy(nas.gameObject);
                        if (inventar != null && inventar.tekushiyObyekt == nas)
                        {
                            inventar.UstanovitTekushiyObyekt(null);
                        }
                    }
                }
                vremyaSleduyuschegoUdaleniya = Time.time + 0.05f;
            }
            return;
        }

        ObnovitTochkuVybora();
        if (navedennoe == null) return;
        Nasazhdenie vybratChto = navedennoe;
        if (navedennayaChast != null && inventar != null && inventar.tekushiyObyekt == navedennoe) vybratChto = navedennayaChast;

        SnyatPodsvetku(vybrannoe); SnyatPodsvetku(navedennoe);
        vybrannoe = vybratChto;
        if (inventar != null) inventar.UstanovitTekushiyObyekt(vybrannoe);
        Podsvetit(vybrannoe);
    }

    private void NazhatieGrip(InputAction.CallbackContext ctx)
    {
        if (!SostoyanieMenyu.InventoryOpen || rezhimLastika) return;
        ObnovitTochkuVybora();
        if (navedennoe == null || navedennoe.ZafiksirovanoVHierarhii()) return;

        if (inventar != null && inventar.RezhimRastyagivaniya && estTochka)
        {
            if (navedennoe.TryGetComponent<GazonTile>(out var gt) && gt.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemyiGazon = gt; return; }

            // Èùåì êîìïîíåíò ñåêöèè
            UniversalSekciya sn = navedennoe.GetComponentInParent<UniversalSekciya>();
            if (sn != null && sn.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemayaSekciya = sn; return; }

            if (navedennoe.TryGetComponent<KlumbaTile>(out var kt) && kt.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemayaKlumba = kt; return; }
        }
        Nasazhdenie kandidat = vybrannoe != null && vybrannoe == navedennayaChast ? vybrannoe : navedennoe;
        if (!kandidat.ZafiksirovanoVHierarhii()) peremeshchaemyi = kandidat;
    }

    private void ObnovitTochkuVybora()
    {
        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Physics.SyncTransforms();
        estTochka = Physics.Raycast(start.position, start.forward, out RaycastHit hit, dlinaLucha, maskaPoiska, QueryTriggerInteraction.Ignore);
        Nasazhdenie nas = estTochka ? hit.collider.GetComponentInParent<Nasazhdenie>() : null;
        UniversalSekciya sek = nas != null ? nas.GetComponentInParent<UniversalSekciya>() : null;
        Nasazhdenie obshiy = sek != null ? sek.GetComponent<Nasazhdenie>() : nas;
        if (obshiy == null) obshiy = nas;
        if (estTochka) poslednyayaTochka = hit.point;
        ObnovitNavedenie(obshiy, nas != obshiy ? nas : null);
    }

    private void OtpuskanieGrip(InputAction.CallbackContext ctx)
    {
        if (rastyagivaemyiGazon != null) { rastyagivaemyiGazon.ZakonchitRastyagivanie(); rastyagivaemyiGazon = null; }
        if (rastyagivaemayaSekciya != null) { rastyagivaemayaSekciya.ZakonchitRastyagivanie(); rastyagivaemayaSekciya = null; }
        if (rastyagivaemayaKlumba != null) { rastyagivaemayaKlumba.ZakonchitRastyagivanie(); rastyagivaemayaKlumba = null; }
        if (peremeshchaemyi != null) { if (peremeshchaemyi.TryGetComponent<GazonTile>(out var gt)) gt.Postroit(); peremeshchaemyi = null; }
    }

    private void Podsvetit(Nasazhdenie n) { if (n == null) return; var p = n.GetComponentInParent<PodsvetkaNasazhdeniya>(); if (p == null) p = n.gameObject.AddComponent<PodsvetkaNasazhdeniya>(); p.Vkluchit(materialPodsvetki); }
    private void SnyatPodsvetku(Nasazhdenie n) { if (n == null) return; var p = n.GetComponentInParent<PodsvetkaNasazhdeniya>(); if (p != null) p.Vyklyuchit(); }
    private void UstanovitTsvetLucha(Color c) { if (materialLuchaKopiya == null) return; if (materialLuchaKopiya.HasProperty("_BaseColor")) materialLuchaKopiya.SetColor("_BaseColor", c); else if (materialLuchaKopiya.HasProperty("_Color")) materialLuchaKopiya.SetColor("_Color", c); }
}