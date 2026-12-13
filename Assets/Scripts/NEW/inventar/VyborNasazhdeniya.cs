using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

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
    [SerializeField] private InputActionReference pickToolRef;
    [SerializeField] private InputActionReference moveToolRef;

    [Header("=== Ластик для цветов ===")]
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
    private Vector3 smeshchenieZahvataKlumby;
    private readonly HashSet<KlumbaTile> razreshennyeKlumby = new HashSet<KlumbaTile>();
    private readonly HashSet<UniversalSekciya> razreshennyeSekcii = new HashSet<UniversalSekciya>();
    private readonly List<GazonTile> gazonPodKlumboy = new List<GazonTile>();
    private bool gazonDvigalsya;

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
        peremeshchaemyi = null; rastyagivaemyiGazon = null; rastyagivaemayaSekciya = null; rastyagivaemayaKlumba = null;
        VyklyuchitRezhimLastika();
    }

    public void VklyuchitRezhimLastika()
    {
        rezhimLastika = true;
        if (indikatorLastika != null) indikatorLastika.SetActive(true);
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
                    indikatorLastika.transform.position = hitLastika.point + Vector3.up * 0.02f;
                    indikatorLastika.transform.localScale = new Vector3(radius, 0.01f, radius);
                }
            }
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
                bool pozitsiyaUzheZadana = false;

                // 1. Клумба или растение внутри неё: двигаем корень клумбы целиком.
                //    Тогда все насаждения, лежащие в клумбе, перетаскиваются вместе с ней.
                KlumbaTile rodKlumba = NaytiKlumbu(peremeshchaemyi);
                if (rodKlumba != null)
                {
                    pozitsiyaUzheZadana = true;

                    Vector3 startPos = rodKlumba.transform.position;
                    Vector3 zhelaemaya = targetPos + smeshchenieZahvataKlumby;
                    zhelaemaya.y = startPos.y;

                    Vector3 delta = zhelaemaya - startPos;
                    delta.y = 0f;
                    Vector3 polurazmery = PoluchitPolurazmeryKlumby(rodKlumba);
                    float maxShag = Mathf.Clamp(Mathf.Min(polurazmery.x, polurazmery.z) * 0.5f, 0.1f, 0.5f);
                    int shagov = Mathf.Clamp(Mathf.CeilToInt(delta.magnitude / maxShag), 1, 64);
                    Vector3 shag = delta / shagov;
                    Vector3 itog = startPos;

                    for (int i = 0; i < shagov; i++)
                    {
                        Vector3 kandidat = itog + shag;
                        if (!MozhnoPeremestitKlumbu(rodKlumba, kandidat)) break;
                        itog = kandidat;
                    }

                    // Ставим клумбу на землю. Меш перестроится после отпускания грипсы.
                    itog = rodKlumba.PoluchitPozitsiyuNaTerreine(itog);

                    Vector3 sdvig = itog - startPos;
                    sdvig.y = 0f;

                    if ((itog - startPos).sqrMagnitude > 0.000001f)
                        rodKlumba.transform.position = itog;

                    // Газон, лежащий под клумбой, едет вместе с ней.
                    if (sdvig.sqrMagnitude > 0.000001f)
                    {
                        foreach (GazonTile gazon in gazonPodKlumboy)
                            if (gazon != null) gazon.transform.position += sdvig;

                        gazonDvigalsya = true;
                    }

                    targetPos = itog;
                }
                // 2. Секция — запрещаем ставить её на клумбу.
                else if (peremeshchaemyi.kategoriya == "Секции")
                {
                    UniversalSekciya sek = peremeshchaemyi.GetComponentInParent<UniversalSekciya>();
                    float shirinaSek = 1f;
                    float dlinaSek = 1f;
                    if (sek != null) { shirinaSek = sek.shirina; dlinaSek = sek.dlina; }

                    Vector3 halfExtents = new Vector3(shirinaSek / 2f, 1f, dlinaSek / 2f);
                    Collider[] cols = Physics.OverlapBox(targetPos + Vector3.up * 0.5f, halfExtents, peremeshchaemyi.transform.rotation, ~0, QueryTriggerInteraction.Ignore);

                    bool zablokirovano = false;
                    foreach (var c in cols)
                    {
                        if (c.transform.IsChildOf(peremeshchaemyi.transform) || c.transform == peremeshchaemyi.transform) continue;
                        if (c.GetComponentInParent<KlumbaTile>() != null) { zablokirovano = true; break; }
                    }

                    if (zablokirovano) targetPos = peremeshchaemyi.transform.position;
                }

                konets = targetPos;
                if (!pozitsiyaUzheZadana) peremeshchaemyi.transform.position = targetPos;

                if (peremeshchaemyi.TryGetComponent<GazonTile>(out var gt)) gt.PerestroiMeshIKollayder();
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

    public void SbrositVydelenie()
    {
        SnyatPodsvetku(navedennoe); SnyatPodsvetku(navedennayaChast); SnyatPodsvetku(vybrannoe);

        if (rastyagivaemyiGazon != null) { rastyagivaemyiGazon.ZakonchitRastyagivanie(); rastyagivaemyiGazon = null; }
        if (rastyagivaemayaSekciya != null) { rastyagivaemayaSekciya.ZakonchitRastyagivanie(); rastyagivaemayaSekciya = null; }
        if (rastyagivaemayaKlumba != null) { rastyagivaemayaKlumba.ZakonchitRastyagivanie(); rastyagivaemayaKlumba = null; }

        navedennoe = null; navedennayaChast = null; vybrannoe = null; peremeshchaemyi = null;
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
            if (Time.time >= vremyaSleduyuschegoUdaleniya && Physics.Raycast(tochkaStarta != null ? tochkaStarta.position : transform.position, transform.forward, out RaycastHit hitLast, dlinaLucha, ~0, QueryTriggerInteraction.Ignore))
            {
                float radius = skriptPosadkiCvetov != null ? (skriptPosadkiCvetov.diametrKisti / 2f) : 0.25f;
                Collider[] cols = Physics.OverlapSphere(hitLast.point, radius);

                foreach (var col in cols)
                {
                    Nasazhdenie nas = col.GetComponentInParent<Nasazhdenie>();
                    if (nas != null && nas.kategoriya == "Цветы")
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
        if (!SostoyanieMenyu.InventoryOpen || navedennoe == null || rezhimLastika) return;

        smeshchenieZahvataKlumby = Vector3.zero;

        gazonDvigalsya = false;
        // Если под курсором клумба (или растение внутри неё) — подбираем растения,
        // которые ещё не являются детьми клумбы, чтобы они двигались вместе с ней.
        KlumbaTile klumbaPodKursorom = NaytiKlumbu(navedennoe);
        if (klumbaPodKursorom != null)
        {
            // Растение могли посадить до появления привязки к клумбе — привязываем его.
            if (navedennoe.transform != klumbaPodKursorom.transform &&
                navedennoe.GetComponent<KlumbaTile>() == null &&
                navedennoe.GetComponent<UniversalSekciya>() == null &&
                navedennoe.GetComponent<GazonTile>() == null)
                klumbaPodKursorom.DobavitRastenie(navedennoe.gameObject);

            klumbaPodKursorom.PodobratRasteniya();
            ZapomnitPerekrytiya(klumbaPodKursorom);
            ZapomnitGazonPodKlumboy(klumbaPodKursorom);

            if (estTochka)
            {
                smeshchenieZahvataKlumby = klumbaPodKursorom.transform.position - poslednyayaTochka;
                smeshchenieZahvataKlumby.y = 0f;
            }
        }

        if (inventar != null && inventar.RezhimRastyagivaniya && estTochka)
        {
            if (navedennoe.TryGetComponent<GazonTile>(out var gt) && gt.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemyiGazon = gt; return; }

            UniversalSekciya sn = navedennoe.GetComponentInParent<UniversalSekciya>();
            if (sn != null && sn.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemayaSekciya = sn; return; }

            if (navedennoe.TryGetComponent<KlumbaTile>(out var kt) && kt.NachatRastyagivanie(poslednyayaTochka)) { rastyagivaemayaKlumba = kt; return; }
        }
        peremeshchaemyi = navedennoe;
    }

    private void OtpuskanieGrip(InputAction.CallbackContext ctx)
    {
        if (rastyagivaemyiGazon != null) { rastyagivaemyiGazon.ZakonchitRastyagivanie(); rastyagivaemyiGazon = null; }
        if (rastyagivaemayaSekciya != null) { rastyagivaemayaSekciya.ZakonchitRastyagivanie(); rastyagivaemayaSekciya = null; }
        if (rastyagivaemayaKlumba != null) { rastyagivaemayaKlumba.ZakonchitRastyagivanie(); rastyagivaemayaKlumba = null; }
        if (peremeshchaemyi != null)
        {
            if (peremeshchaemyi.TryGetComponent<GazonTile>(out var gt)) gt.Postroit();

            // После перетаскивания клумбы перестраиваем её меш под рельеф.
            KlumbaTile klumba = peremeshchaemyi.GetComponentInParent<KlumbaTile>();
            if (klumba != null)
            {
                klumba.Postroit();

                // И возвращаем перетащенные газоны на землю.
                if (gazonDvigalsya)
                {
                    foreach (GazonTile gazon in gazonPodKlumboy)
                        if (gazon != null) gazon.PostroitNaTerreine();
                }
            }

            peremeshchaemyi = null;
        }

        gazonDvigalsya = false;
        gazonPodKlumboy.Clear();
    }

    private KlumbaTile NaytiKlumbu(Nasazhdenie nas)
    {
        if (nas == null) return null;

        KlumbaTile klumba = nas.GetComponentInParent<KlumbaTile>();
        if (klumba == null && nas.kategoriya == "Клумбы")
            klumba = nas.GetComponentInChildren<KlumbaTile>();

        if (klumba != null) return klumba;

        // Старое растение могло быть посажено в клумбу, но не стать её ребёнком.
        // Ищем клумбу, на которой оно стоит.
        if (nas.kategoriya != "Деревья" && nas.kategoriya != "Кусты" && nas.kategoriya != "Цветы") return null;
        if (nas.GetComponentInParent<UniversalSekciya>() != null) return null;

        Collider[] kollajdery = Physics.OverlapSphere(
            nas.transform.position + Vector3.up * 0.1f,
            0.35f,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (Collider c in kollajdery)
        {
            if (c == null) continue;

            KlumbaTile kandidat = c.GetComponentInParent<KlumbaTile>();
            if (kandidat == null) continue;

            Vector3 lokalnaya = kandidat.transform.InverseTransformPoint(nas.transform.position);
            Vector3 masshtab = kandidat.transform.lossyScale;
            float halfX = Mathf.Max(kandidat.shirina * Mathf.Abs(masshtab.x), 0.2f) / 2f;
            float halfZ = Mathf.Max(kandidat.dlina * Mathf.Abs(masshtab.z), 0.2f) / 2f;
            if (Mathf.Abs(lokalnaya.x) <= halfX + 0.15f && Mathf.Abs(lokalnaya.z) <= halfZ + 0.15f)
                return kandidat;
        }

        return null;
    }

    private Vector3 PoluchitPolurazmeryKlumby(KlumbaTile klumba)
    {
        return PoluchitPolurazmeryKlumby(klumba, 0f);
    }

    private Vector3 PoluchitPolurazmeryKlumby(KlumbaTile klumba, float otstup)
    {
        Vector3 masshtab = klumba.transform.lossyScale;
        return new Vector3(
            Mathf.Max(klumba.shirina * Mathf.Abs(masshtab.x) / 2f - otstup, 0.1f),
            1f,
            Mathf.Max(klumba.dlina * Mathf.Abs(masshtab.z) / 2f - otstup, 0.1f));
    }

    private void ZapomnitPerekrytiya(KlumbaTile klumba)
    {
        razreshennyeKlumby.Clear();
        razreshennyeSekcii.Clear();
        if (klumba == null) return;

        Collider[] kollajdery = Physics.OverlapBox(
            klumba.transform.position + Vector3.up * 0.5f,
            PoluchitPolurazmeryKlumby(klumba, 0.05f),
            klumba.transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (Collider c in kollajdery)
        {
            if (c == null) continue;
            if (c.transform == klumba.transform || c.transform.IsChildOf(klumba.transform)) continue;

            // Запоминаем только те клумбы и секции, которые уже пересекаются
            // с нашей клумбой. Остальные будут блокировать движение.
            KlumbaTile drugaya = c.GetComponentInParent<KlumbaTile>();
            if (drugaya != null && drugaya != klumba && c.transform == drugaya.transform)
                razreshennyeKlumby.Add(drugaya);

            UniversalSekciya sekciya = c.GetComponentInParent<UniversalSekciya>();
            if (sekciya != null && c.transform == sekciya.transform)
                razreshennyeSekcii.Add(sekciya);
        }
    }

    // Запомнить газоны, лежащие под клумбой, чтобы они ехали вместе с ней.
    private void ZapomnitGazonPodKlumboy(KlumbaTile klumba)
    {
        gazonPodKlumboy.Clear();
        if (klumba == null) return;

        Collider[] kollajdery = Physics.OverlapBox(
            klumba.transform.position + Vector3.up * 0.5f,
            PoluchitPolurazmeryKlumby(klumba, 0.02f),
            klumba.transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (Collider c in kollajdery)
        {
            if (c == null) continue;
            if (c.transform.IsChildOf(klumba.transform)) continue;

            GazonTile gazon = c.GetComponentInParent<GazonTile>();
            if (gazon != null && !gazonPodKlumboy.Contains(gazon))
                gazonPodKlumboy.Add(gazon);
        }
    }

    private bool MozhnoPeremestitKlumbu(KlumbaTile klumba, Vector3 pozitsiya)
    {
        if (klumba == null) return false;

        Collider[] kollajdery = Physics.OverlapBox(
            pozitsiya + Vector3.up * 0.5f,
            PoluchitPolurazmeryKlumby(klumba),
            klumba.transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (Collider c in kollajdery)
        {
            if (c == null) continue;
            if (c.transform == klumba.transform || c.transform.IsChildOf(klumba.transform)) continue;

            KlumbaTile drugaya = c.GetComponentInParent<KlumbaTile>();
            if (drugaya != null && drugaya != klumba && !razreshennyeKlumby.Contains(drugaya)) return false;

            UniversalSekciya sekciya = c.GetComponentInParent<UniversalSekciya>();
            if (sekciya != null && !razreshennyeSekcii.Contains(sekciya)) return false;
        }

        return true;
    }

    private void Podsvetit(Nasazhdenie n) { if (n == null) return; var p = n.GetComponentInParent<PodsvetkaNasazhdeniya>(); if (p == null) p = n.gameObject.AddComponent<PodsvetkaNasazhdeniya>(); p.Vkluchit(materialPodsvetki); }
    private void SnyatPodsvetku(Nasazhdenie n) { if (n == null) return; var p = n.GetComponentInParent<PodsvetkaNasazhdeniya>(); if (p != null) p.Vyklyuchit(); }
    private void UstanovitTsvetLucha(Color c) { if (materialLuchaKopiya == null) return; if (materialLuchaKopiya.HasProperty("_BaseColor")) materialLuchaKopiya.SetColor("_BaseColor", c); else if (materialLuchaKopiya.HasProperty("_Color")) materialLuchaKopiya.SetColor("_Color", c); }
}