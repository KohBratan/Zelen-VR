using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Íîâîå ìåíþ èíñòðóìåíòîâ. Çàìåíÿåò MenuVkladki, DzhoystikNavigatsiyaMenu,
// PanelSekcii è âñå çàðàíåå ðàññòàâëåííûå ïàíåëè ïðåäìåòîâ.
//
// Ñïðàâà — ñòîëáèê êàòåãîðèé. Ïðè âõîäå â êàòåãîðèþ âëåâî îò å¸ êíîïêè
// ïëàâíî âûåçæàåò ÎÄÍÀ ñòðîêà êíîïîê, ñãåíåðèðîâàííàÿ èç ïðåôàáà.
//
// Óïðàâëåíèå (ëåâûé ñòèê):
//   ââåðõ/âíèç   — ëèñòàòü êàòåãîðèè
//   âïðàâî       — âîéòè â êàòåãîðèþ (îòêðûòü ñòðîêó)
//   âëåâî/âïðàâî — øàãàòü ïî ñòðîêå; ñ ëþáîãî êðàÿ ñòðîêè — íàçàä ê êàòåãîðèÿì
//   êëèê ñòèêîì  — ïîäòâåðäèòü (ïðåäìåò: âûáðàòü + çàêðûòü ìåíþ; öèêë: ïåðåêëþ÷èòü)
//
// ÂÀÆÍÎ: âåøàòü íà ToolsMenuManager — îáúåêò, êîòîðûé ÍÅ âûêëþ÷àåòñÿ âìåñòå ñ ìåíþ.
public class MenyuInstrumentov : MonoBehaviour
{
    public enum RezhimKategorii { Obychnaya, Cveti, Sekcii }

    [System.Serializable]
    public class PredmetMenyu
    {
        public GameObject prefab;
        public Sprite ikonka;
        [Tooltip("Íåîáÿçàòåëüíî. Åñëè ïóñòî — áåð¸òñÿ Nasazhdenie.vidNasazhdeniya èëè èìÿ ïðåôàáà")]
        public string nazvanie;
    }

    [System.Serializable]
    public class KategoriyaMenyu
    {
        public string nazvanie;
        public Button knopkaKategorii;
        public RezhimKategorii rezhim = RezhimKategorii.Obychnaya;
        public PredmetMenyu[] predmety;
    }

    [Header("Êîðåíü ìåíþ (îáúåêò, êîòîðûé âêëþ÷àåòñÿ/âûêëþ÷àåòñÿ ïðè îòêðûòèè ìåíþ)")]
    public GameObject panelMenu;

    [Header("Êàòåãîðèè ïî ïîðÿäêó ñâåðõó âíèç")]
    public KategoriyaMenyu[] kategorii;

    [Header("Ñòðîêà ïðåäìåòîâ (êîíòåéíåð ñ HorizontalLayoutGroup)")]
    public StrokaPredmetov stroka;

    [Header("Ñêðèïò çàêðûòèÿ ìåíþ (PanelPereklyuchatel íà ToolsMenuManager)")]
    public PanelPereklyuchatel pereklyuchatelMenyu;

    [Header("Секции")]
    public GameObject prefabUniversalnoySekcii;
    [Tooltip("Èêîíêè ïëîòíîñòè ïî óðîâíÿì: ðåäêî / ñðåäíå / ãóñòî")]
    public Sprite[] ikonkiPlotnosti = new Sprite[3];
    public Sprite ikonkaStarta;
    public float[] urovniPlotnosti = { 0.25f, 0.5f, 1f };
    public string[] podpisiPlotnosti = { "редко", "средне", "густо" };

    [Header("Öâåòû: êóäà ïðèìåíÿòü ðàäèóñ è ñêîðîñòü (íàçíà÷ü òîò ñêðèïò, ÷òî ðåàëüíî íà ñöåíå)")]
    public Cveti posadkaCvetov;
    public PosadkaCvetov posadkaCvetovStaraya;
    [Tooltip("Èêîíêè ðàäèóñà ïî óðîâíÿì: ìàëûé / ñðåäíèé / áîëüøîé")]
    public Sprite[] ikonkiRadiusa = new Sprite[3];
    [Tooltip("Èêîíêè ñêîðîñòè ïî óðîâíÿì: ìåäëåííî / ñðåäíå / áûñòðî")]
    public Sprite[] ikonkiSkorosti = new Sprite[3];
    [Tooltip("Äèàìåòð êèñòè: ìàëûé / ñðåäíèé / áîëüøîé")]
    public float[] urovniRadiusa = { 0.3f, 0.7f, 1.5f };
    public string[] podpisiRadiusa = { "малый", "средний", "большой" };
    [Tooltip("Çàäåðæêà ìåæäó òî÷êàìè, ñåê: ìåäëåííî / ñðåäíå / áûñòðî (ìåíüøå = áûñòðåå)")]
    public float[] urovniSkorosti = { 0.25f, 0.08f, 0.02f };
    public string[] podpisiSkorosti = { "медленно", "средне", "быстро" };

    [Header("Ââîä (ëåâûé ñòèê)")]
    public InputActionAsset naborDeistvii;
    public string imyaKartyDzhoystika = "XRI Left Interaction";
    public string imyaDeistviyaDzhoystika = "MenuJoystick";
    public string imyaKartyKlika = "XRI Left Interaction";
    public string imyaDeistviyaKlika = "MenuConfirm";
    public float porogNaklona = 0.5f;
    public bool pokazyvatSyrieZnacheniya = false;

    private InputAction deistvieDzhoystika;
    private InputAction deistvieKlika;

    private int tekushayaKategoriya = 0;
    private bool vnutriKategorii = false;
    private bool zhdyomNeytral = false;
    private bool byloOtkryto = false;
    private int[] zapomonennyeIndeksy;

    private int urovenRadiusa = 0;
    private int urovenSkorosti = 0;
    private int urovenPlotnosti = 0;

    private KnopkaPredmeta knopkaRadiusa;
    private KnopkaPredmeta knopkaSkorosti;
    private KnopkaPredmeta knopkaPlotnosti;

    void Awake()
    {
        zapomonennyeIndeksy = new int[kategorii != null ? kategorii.Length : 0];
        for (int i = 0; i < zapomonennyeIndeksy.Length; i++) zapomonennyeIndeksy[i] = -1;

        if (naborDeistvii == null)
        {
            Debug.LogWarning("MenyuInstrumentov: naborDeistvii íå íàçíà÷åí!");
            return;
        }
        var kartaDzhoystika = naborDeistvii.FindActionMap(imyaKartyDzhoystika);
        if (kartaDzhoystika != null) deistvieDzhoystika = kartaDzhoystika.FindAction(imyaDeistviyaDzhoystika);
        var kartaKlika = naborDeistvii.FindActionMap(imyaKartyKlika);
        if (kartaKlika != null) deistvieKlika = kartaKlika.FindAction(imyaDeistviyaKlika);

        if (deistvieDzhoystika == null) Debug.LogWarning("MenyuInstrumentov: äåéñòâèå '" + imyaDeistviyaDzhoystika + "' íå íàéäåíî.");
        if (deistvieKlika == null) Debug.LogWarning("MenyuInstrumentov: äåéñòâèå '" + imyaDeistviyaKlika + "' íå íàéäåíî.");
    }

    void Start()
    {
        // Êëèê ëó÷îì ïî êíîïêå êàòåãîðèè ñðàçó îòêðûâàåò å¸ ñòðîêó
        for (int i = 0; kategorii != null && i < kategorii.Length; i++)
        {
            int nomer = i;
            Button knopka = kategorii[i]?.knopkaKategorii;
            if (knopka == null) continue;
            knopka.navigation = new Navigation { mode = Navigation.Mode.None };
            knopka.onClick.AddListener(() =>
            {
                if (vnutriKategorii) ZapomnitIndeks();
                tekushayaKategoriya = nomer;
                PodsvetitKategoriyu();
                VoytiVKategoriyu();
            });
        }

        // Ïðèìåíÿåì ñòàðòîâûå çíà÷åíèÿ öèêëîâ
        PrimenitRadius();
        PrimenitSkorost();
        PrimenitPlotnost();
    }

    void OnEnable()
    {
        if (deistvieDzhoystika != null)
        {
            deistvieDzhoystika.performed += SobytieDzhoystika;
            deistvieDzhoystika.canceled += SobytieDzhoystikaSbros;
            deistvieDzhoystika.Enable();
        }
        if (deistvieKlika != null)
        {
            deistvieKlika.performed += NazhatieKlika;
            deistvieKlika.Enable();
        }
    }

    void OnDisable()
    {
        if (deistvieDzhoystika != null)
        {
            deistvieDzhoystika.performed -= SobytieDzhoystika;
            deistvieDzhoystika.canceled -= SobytieDzhoystikaSbros;
        }
        if (deistvieKlika != null) deistvieKlika.performed -= NazhatieKlika;
        SostoyanieMenyu.ToolsMenuOpen = false;
    }

    void Update()
    {
        bool otkryto = panelMenu != null && panelMenu.activeInHierarchy;
        SostoyanieMenyu.ToolsMenuOpen = otkryto;

        if (!otkryto)
        {
            if (byloOtkryto) SbrositSostoyanie();
            byloOtkryto = false;
            zhdyomNeytral = false;
            return;
        }

        if (!byloOtkryto)
        {
            vnutriKategorii = false;
            if (stroka != null) stroka.ZakrytMgnovenno();
            PodsvetitKategoriyu();
        }
        byloOtkryto = true;

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
        {
            if (vnutriKategorii && stroka != null) stroka.PodsvetitTekushiy();
            else PodsvetitKategoriyu();
        }

        ObnovitMetki();
    }

    // ===== Ââîä =====

    private void SobytieDzhoystika(InputAction.CallbackContext context)
    {
        if (panelMenu == null || !panelMenu.activeInHierarchy) return;

        Vector2 znachenie = context.ReadValue<Vector2>();
        if (pokazyvatSyrieZnacheniya) Debug.Log("ToolsMenu: ñòèê = " + znachenie);

        if (!zhdyomNeytral && znachenie.magnitude > porogNaklona)
        {
            ObrabotatNaklon(znachenie);
            zhdyomNeytral = true;
        }
    }

    private void SobytieDzhoystikaSbros(InputAction.CallbackContext context) { zhdyomNeytral = false; }

    private void ObrabotatNaklon(Vector2 napravlenie)
    {
        if (kategorii == null || kategorii.Length == 0) return;
        if (vnutriKategorii && stroka == null) vnutriKategorii = false;
        bool gorizontal = Mathf.Abs(napravlenie.x) > Mathf.Abs(napravlenie.y);

        if (vnutriKategorii)
        {
            if (gorizontal)
            {
                if (napravlenie.x > 0)
                {
                    if (!stroka.ShagVpravo()) VyytiIzKategorii();
                }
                else
                {
                    if (!stroka.ShagVlevo()) VyytiIzKategorii();
                }
            }
            else
            {
                // Òåïåðü åñòü 2 ñòðîêè — ââåðõ/âíèç ïåðåêëþ÷àåò ñòðîêó
                if (napravlenie.y > 0) stroka.ShagVverkh();
                else stroka.ShagVniz();
            }
        }
        else
        {
            if (gorizontal)
            {
                if (napravlenie.x > 0) VoytiVKategoriyu();
            }
            else
            {
                int shag = napravlenie.y > 0 ? -1 : 1;
                tekushayaKategoriya = (tekushayaKategoriya + shag + kategorii.Length) % kategorii.Length;
                PodsvetitKategoriyu();
            }
        }
    }

    private void NazhatieKlika(InputAction.CallbackContext context)
    {
        if (panelMenu == null || !panelMenu.activeInHierarchy) return;

        if (vnutriKategorii && stroka != null) stroka.Podtverdit();
        else VoytiVKategoriyu();
    }

    // ===== Êàòåãîðèè / ñòðîêà =====

    private void PodsvetitKategoriyu()
    {
        if (EventSystem.current == null) return;
        if (EstKategoriya() && kategorii[tekushayaKategoriya].knopkaKategorii != null)
            EventSystem.current.SetSelectedGameObject(kategorii[tekushayaKategoriya].knopkaKategorii.gameObject);
    }

    private bool EstKategoriya()
    {
        return kategorii != null && tekushayaKategoriya >= 0 && tekushayaKategoriya < kategorii.Length && kategorii[tekushayaKategoriya] != null;
    }

    private void VoytiVKategoriyu()
    {
        if (stroka == null || !EstKategoriya()) return;
        vnutriKategorii = false;
        if (kategorii[tekushayaKategoriya].knopkaKategorii == null)
        {
            stroka.ZakrytMgnovenno();
            return;
        }
        PostroitStroku(kategorii[tekushayaKategoriya]);
        if (stroka.Kolichestvo == 0) { stroka.ZakrytMgnovenno(); return; }

        vnutriKategorii = true;

        int indeks = tekushayaKategoriya < zapomonennyeIndeksy.Length ? zapomonennyeIndeksy[tekushayaKategoriya] : -1; // -1 = âõîä íà ïðàâóþ âåðõíþþ êíîïêó

        RectTransform rectKnopki = kategorii[tekushayaKategoriya].knopkaKategorii != null
            ? kategorii[tekushayaKategoriya].knopkaKategorii.GetComponent<RectTransform>()
            : null;

        stroka.Otkryt(rectKnopki, indeks);
        ObnovitMetki();
    }

    private void VyytiIzKategorii()
    {
        ZapomnitIndeks();
        vnutriKategorii = false;
        if (stroka != null) stroka.Zakryt();
        PodsvetitKategoriyu();
    }

    private void ZapomnitIndeks()
    {
        if (stroka != null && vnutriKategorii && tekushayaKategoriya >= 0 && tekushayaKategoriya < zapomonennyeIndeksy.Length)
            zapomonennyeIndeksy[tekushayaKategoriya] = stroka.TekushiyIndeks;
    }

    private void SbrositSostoyanie()
    {
        ZapomnitIndeks();
        vnutriKategorii = false;
        if (stroka != null) stroka.ZakrytMgnovenno();
    }

    private void PostroitStroku(KategoriyaMenyu kat)
    {
        stroka.Ochistit();
        knopkaRadiusa = null;
        knopkaSkorosti = null;
        knopkaPlotnosti = null;

        // Öèêëû/äåéñòâèÿ — ñëåâà, ïðåäìåòû — ñïðàâà (âõîä â ñòðîêó ïîïàäàåò íà ïðåäìåò)
        if (stroka.prefabKnopki == null || stroka.prefabKnopki.knopka == null)
        {
            Debug.LogWarning("Не настроен префаб кнопки меню");
            return;
        }
        if (kat.rezhim == RezhimKategorii.Cveti)
        {
            knopkaRadiusa = stroka.DobavitKnopku();
            if (knopkaRadiusa == null || knopkaRadiusa.knopka == null) return;
            knopkaRadiusa.NastroitCikl(IkonkaUrovnya(ikonkiRadiusa, urovenRadiusa), "Радиус");
            knopkaRadiusa.UstanovitZnachenie(PodpisUrovnya(podpisiRadiusa, urovniRadiusa, urovenRadiusa));
            knopkaRadiusa.knopka.interactable = urovniRadiusa != null && urovniRadiusa.Length > 0;
            knopkaRadiusa.knopka.onClick.AddListener(CiklRadiusa);

            knopkaSkorosti = stroka.DobavitKnopku();
            if (knopkaSkorosti == null || knopkaSkorosti.knopka == null) return;
            knopkaSkorosti.NastroitCikl(IkonkaUrovnya(ikonkiSkorosti, urovenSkorosti), "Скорость");
            knopkaSkorosti.UstanovitZnachenie(PodpisUrovnya(podpisiSkorosti, urovniSkorosti, urovenSkorosti));
            knopkaSkorosti.knopka.interactable = urovniSkorosti != null && urovniSkorosti.Length > 0;
            knopkaSkorosti.knopka.onClick.AddListener(CiklSkorosti);
        }
        else if (kat.rezhim == RezhimKategorii.Sekcii)
        {
            knopkaPlotnosti = stroka.DobavitKnopku();
            if (knopkaPlotnosti == null || knopkaPlotnosti.knopka == null) return;
            knopkaPlotnosti.NastroitCikl(IkonkaUrovnya(ikonkiPlotnosti, urovenPlotnosti), "Плотность");
            knopkaPlotnosti.UstanovitZnachenie(PodpisUrovnya(podpisiPlotnosti, urovniPlotnosti, urovenPlotnosti));
            knopkaPlotnosti.knopka.interactable = urovniPlotnosti != null && urovniPlotnosti.Length > 0;
            knopkaPlotnosti.knopka.onClick.AddListener(CiklPlotnosti);

            KnopkaPredmeta start = stroka.DobavitKnopku();
            if (start == null || start.knopka == null) return;
            start.NastroitDeystvie(ikonkaStarta, "Поставить");
            start.knopka.onClick.AddListener(PostavitSekciyu);
        }

        if (kat.predmety == null) return;
        foreach (PredmetMenyu p in kat.predmety)
        {
            if (p == null || p.prefab == null) continue;
            KnopkaPredmeta k = stroka.DobavitKnopku();
            if (k == null || k.knopka == null) continue;
            k.NastroitPredmet(p.prefab, p.ikonka, ImyaPredmeta(p));
            GameObject prefab = p.prefab; // çàõâàò äëÿ çàìûêàíèÿ
            RezhimKategorii rezhim = kat.rezhim;
            k.knopka.onClick.AddListener(() => NazhatiePredmeta(rezhim, prefab));
        }
    }

    private string ImyaPredmeta(PredmetMenyu p)
    {
        if (!string.IsNullOrEmpty(p.nazvanie)) return p.nazvanie;
        Nasazhdenie nas = p.prefab.GetComponent<Nasazhdenie>();
        if (nas != null && !string.IsNullOrEmpty(nas.vidNasazhdeniya)) return nas.vidNasazhdeniya;
        return p.prefab.name;
    }

    // ===== Ëîãèêà êíîïîê =====

    private void NazhatiePredmeta(RezhimKategorii rezhim, GameObject prefab)
    {
        if (rezhim == RezhimKategorii.Sekcii)
        {
            // Ìóëüòèâûáîð: âêëþ÷àåì/âûêëþ÷àåì ðàñòåíèå â ñìåñè ñåêöèè
            Nasazhdenie nas = prefab.GetComponent<Nasazhdenie>();
            bool etoKust = nas != null && nas.kategoriya == "Кусты";
            var spisok = etoKust ? VyborSekcii.Kusty : VyborSekcii.Derevya;
            if (spisok.Contains(prefab)) spisok.Remove(prefab);
            else spisok.Add(prefab);
            return; // ìåíþ îñòà¸òñÿ îòêðûòûì
        }

        // Îäèíî÷íûé âûáîð: èíñòðóìåíò â ðóêó, ìåíþ çàêðûâàåòñÿ, âêëþ÷àåòñÿ ëó÷ ïîñàäêè
        VyborInstrumenta.TekushiyPrefab = prefab;
        ZakrytMenyu();
    }

    private void PostavitSekciyu()
    {
        if (!VyborSekcii.EstVybor())
        {
            Debug.LogWarning("Âûáåðèòå õîòÿ áû îäíî ðàñòåíèå äëÿ ñåêöèè!");
            return;
        }
        if (prefabUniversalnoySekcii == null)
        {
            Debug.LogError("MenyuInstrumentov: íå íàçíà÷åí prefabUniversalnoySekcii!");
            return;
        }
        VyborInstrumenta.TekushiyPrefab = prefabUniversalnoySekcii;
        ZakrytMenyu();
    }

    private void ZakrytMenyu()
    {
        ZapomnitIndeks();
        if (pereklyuchatelMenyu != null) pereklyuchatelMenyu.Zakryt();
        else if (panelMenu != null) panelMenu.SetActive(false);
        SostoyanieMenyu.ToolsMenuOpen = panelMenu != null && panelMenu.activeInHierarchy;
    }

    // ===== Öèêëû low/mid/high =====

    private void CiklRadiusa()
    {
        if (urovniRadiusa == null || urovniRadiusa.Length == 0) return;
        urovenRadiusa = (urovenRadiusa + 1) % urovniRadiusa.Length;
        PrimenitRadius();
        if (knopkaRadiusa != null)
        {
            knopkaRadiusa.UstanovitIkonku(IkonkaUrovnya(ikonkiRadiusa, urovenRadiusa));
            knopkaRadiusa.UstanovitZnachenie(PodpisUrovnya(podpisiRadiusa, urovniRadiusa, urovenRadiusa));
        }
    }

    private void CiklSkorosti()
    {
        if (urovniSkorosti == null || urovniSkorosti.Length == 0) return;
        urovenSkorosti = (urovenSkorosti + 1) % urovniSkorosti.Length;
        PrimenitSkorost();
        if (knopkaSkorosti != null)
        {
            knopkaSkorosti.UstanovitIkonku(IkonkaUrovnya(ikonkiSkorosti, urovenSkorosti));
            knopkaSkorosti.UstanovitZnachenie(PodpisUrovnya(podpisiSkorosti, urovniSkorosti, urovenSkorosti));
        }
    }

    private void CiklPlotnosti()
    {
        if (urovniPlotnosti == null || urovniPlotnosti.Length == 0) return;
        urovenPlotnosti = (urovenPlotnosti + 1) % urovniPlotnosti.Length;
        PrimenitPlotnost();
        if (knopkaPlotnosti != null)
        {
            knopkaPlotnosti.UstanovitIkonku(IkonkaUrovnya(ikonkiPlotnosti, urovenPlotnosti));
            knopkaPlotnosti.UstanovitZnachenie(PodpisUrovnya(podpisiPlotnosti, urovniPlotnosti, urovenPlotnosti));
        }
    }

    private void PrimenitRadius()
    {
        if (urovniRadiusa == null || urovniRadiusa.Length == 0) return;
        urovenRadiusa = Mathf.Clamp(urovenRadiusa, 0, urovniRadiusa.Length - 1);
        float val = urovniRadiusa[urovenRadiusa];
        if (posadkaCvetov != null) posadkaCvetov.diametrKisti = val;
        if (posadkaCvetovStaraya != null) posadkaCvetovStaraya.diametrKisti = val;
    }

    private void PrimenitSkorost()
    {
        if (urovniSkorosti == null || urovniSkorosti.Length == 0) return;
        urovenSkorosti = Mathf.Clamp(urovenSkorosti, 0, urovniSkorosti.Length - 1);
        float val = urovniSkorosti[urovenSkorosti];
        if (posadkaCvetov != null) posadkaCvetov.skorostPosadki = val;
        if (posadkaCvetovStaraya != null) posadkaCvetovStaraya.skorostPosadki = val;
    }

    private void PrimenitPlotnost()
    {
        if (urovniPlotnosti == null || urovniPlotnosti.Length == 0) return;
        urovenPlotnosti = Mathf.Clamp(urovenPlotnosti, 0, urovniPlotnosti.Length - 1);
        VyborSekcii.Plotnost = urovniPlotnosti[urovenPlotnosti];
    }

    // Áåçîïàñíî áåð¸ò èêîíêó óðîâíÿ: ïóñòîé ìàññèâ -> null (èêîíêà ñêðîåòñÿ),
    // ìàññèâ êîðî÷å ÷èñëà óðîâíåé -> áåð¸òñÿ ïîñëåäíÿÿ èêîíêà
    private string PodpisUrovnya(string[] podpisi, float[] urovni, int uroven)
    {
        if (urovni == null || urovni.Length == 0) return "—";
        int index = Mathf.Clamp(uroven, 0, urovni.Length - 1);
        if (podpisi != null && index < podpisi.Length && !string.IsNullOrEmpty(podpisi[index]))
            return podpisi[index];
        return urovni[index].ToString("0.##");
    }

    private Sprite IkonkaUrovnya(Sprite[] massiv, int uroven)
    {
        if (massiv == null || massiv.Length == 0) return null;
        return massiv[Mathf.Clamp(uroven, 0, massiv.Length - 1)];
    }

    // ===== Ìåòêè 'âûáðàíî' =====

    private void ObnovitMetki()
    {
        if (!vnutriKategorii || stroka == null || !EstKategoriya()) return;
        bool multi = kategorii[tekushayaKategoriya].rezhim == RezhimKategorii.Sekcii;

        foreach (KnopkaPredmeta k in stroka.Knopki)
        {
            if (k == null || k.tip != KnopkaPredmeta.TipKnopki.Predmet) continue;
            bool vybrano = multi
                ? (VyborSekcii.Derevya.Contains(k.prefabPredmeta) || VyborSekcii.Kusty.Contains(k.prefabPredmeta))
                : (VyborInstrumenta.TekushiyPrefab == k.prefabPredmeta);
            k.UstanovitMetku(vybrano);
        }
    }
}