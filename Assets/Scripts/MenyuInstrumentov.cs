using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Новое меню инструментов. Заменяет MenuVkladki, DzhoystikNavigatsiyaMenu,
// PanelSekcii и все заранее расставленные панели предметов.
//
// Справа — столбик категорий. При входе в категорию влево от её кнопки
// плавно выезжает ОДНА строка кнопок, сгенерированная из префаба.
//
// Управление (левый стик):
//   вверх/вниз   — листать категории
//   влево        — войти в категорию (открыть строку; если предмет один — сразу разместить)
//   влево/вправо — шагать по строке; с любого края строки — назад к категориям
//   клик стиком  — подтвердить (предмет: выбрать + закрыть меню; цикл: переключить)
//
// ВАЖНО: вешать на ToolsMenuManager — объект, который НЕ выключается вместе с меню.
public class MenyuInstrumentov : MonoBehaviour
{
    public enum RezhimKategorii { Obychnaya, Cveti, Sekcii }

    [System.Serializable]
    public class PredmetMenyu
    {
        public GameObject prefab;
        public Sprite ikonka;
        [Tooltip("Необязательно. Если пусто — берётся Nasazhdenie.vidNasazhdeniya или имя префаба")]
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

    [Header("Корень меню (объект, который включается/выключается при открытии меню)")]
    public GameObject panelMenu;

    [Header("Категории по порядку сверху вниз")]
    public KategoriyaMenyu[] kategorii;

    [Header("Строка предметов (контейнер с HorizontalLayoutGroup)")]
    public StrokaPredmetov stroka;

    [Header("Скрипт закрытия меню (PanelPereklyuchatel на ToolsMenuManager)")]
    public PanelPereklyuchatel pereklyuchatelMenyu;

    [Header("Секции")]
    public GameObject prefabUniversalnoySekcii;
    [Tooltip("Иконки плотности по уровням: редко / средне / густо")]
    public Sprite[] ikonkiPlotnosti = new Sprite[3];
    public Sprite ikonkaStarta;
    public float[] urovniPlotnosti = { 0.25f, 0.5f, 1f };
    public string[] podpisiPlotnosti = { "редко", "средне", "густо" };

    [Header("Цветы: куда применять радиус и скорость (назначь тот скрипт, что реально на сцене)")]
    public Cveti posadkaCvetov;
    public PosadkaCvetov posadkaCvetovStaraya;
    [Tooltip("Иконки радиуса по уровням: малый / средний / большой")]
    public Sprite[] ikonkiRadiusa = new Sprite[3];
    [Tooltip("Иконки скорости по уровням: медленно / средне / быстро")]
    public Sprite[] ikonkiSkorosti = new Sprite[3];
    [Tooltip("Диаметр кисти: малый / средний / большой")]
    public float[] urovniRadiusa = { 0.3f, 0.7f, 1.5f };
    public string[] podpisiRadiusa = { "малый", "средний", "большой" };
    [Tooltip("Задержка между точками, сек: медленно / средне / быстро (меньше = быстрее)")]
    public float[] urovniSkorosti = { 0.25f, 0.08f, 0.02f };
    public string[] podpisiSkorosti = { "медленно", "средне", "быстро" };

    [Header("Ввод (левый стик)")]
    public InputActionAsset naborDeistvii;
    public string imyaKartyDzhoystika = "XRI Left Interaction";
    public string imyaDeistviyaDzhoystika = "MenuJoystick";
    public string imyaKartyKlika = "XRI Left Interaction";
    public string imyaDeistviyaKlika = "MenuConfirm";
    [SerializeField] private InputActionReference menuJoystickRef;
    [SerializeField] private InputActionReference menuConfirmRef;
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
            Debug.LogWarning("MenyuInstrumentov: naborDeistvii не назначен!");
            return;
        }
        var kartaDzhoystika = naborDeistvii.FindActionMap(imyaKartyDzhoystika);
        if (kartaDzhoystika != null) deistvieDzhoystika = kartaDzhoystika.FindAction(imyaDeistviyaDzhoystika);
        var kartaKlika = naborDeistvii.FindActionMap(imyaKartyKlika);
        if (kartaKlika != null) deistvieKlika = kartaKlika.FindAction(imyaDeistviyaKlika);

        if (deistvieDzhoystika == null) Debug.LogWarning("MenyuInstrumentov: действие '" + imyaDeistviyaDzhoystika + "' не найдено.");
        if (deistvieKlika == null) Debug.LogWarning("MenyuInstrumentov: действие '" + imyaDeistviyaKlika + "' не найдено.");
    }

    void Start()
    {
        // Клик лучом по кнопке категории сразу открывает её строку
        for (int i = 0; i < kategorii.Length; i++)
        {
            int nomer = i;
            Button knopka = kategorii[i].knopkaKategorii;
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

        // Применяем стартовые значения циклов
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

    // ===== Ввод =====

    private void SobytieDzhoystika(InputAction.CallbackContext context)
    {
        if (panelMenu == null || !panelMenu.activeInHierarchy) return;

        Vector2 znachenie = context.ReadValue<Vector2>();
        if (pokazyvatSyrieZnacheniya) Debug.Log("ToolsMenu: стик = " + znachenie);

        if (!zhdyomNeytral && znachenie.magnitude > porogNaklona)
        {
            ObrabotatNaklon(znachenie);
            zhdyomNeytral = true;
        }
    }

    private void SobytieDzhoystikaSbros(InputAction.CallbackContext context) { zhdyomNeytral = false; }

    private void ObrabotatNaklon(Vector2 napravlenie)
    {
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
                // Теперь есть 2 строки — вверх/вниз переключает строку
                if (napravlenie.y > 0) stroka.ShagVverkh();
                else stroka.ShagVniz();
            }
        }
        else
        {
            if (gorizontal)
            {
                if (napravlenie.x < 0) VoytiVKategoriyu();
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

    // ===== Категории / строка =====

    private void PodsvetitKategoriyu()
    {
        if (EventSystem.current == null) return;
        if (tekushayaKategoriya >= 0 && tekushayaKategoriya < kategorii.Length && kategorii[tekushayaKategoriya].knopkaKategorii != null)
            EventSystem.current.SetSelectedGameObject(kategorii[tekushayaKategoriya].knopkaKategorii.gameObject);
    }

    private void VoytiVKategoriyu()
    {
        if (stroka == null || kategorii.Length == 0) return;

        PostroitStroku(kategorii[tekushayaKategoriya]);
        if (stroka.Kolichestvo == 0) return;

        // Если в категории один объект — пропускаем сетку и сразу размещаем.
        if (stroka.Kolichestvo == 1 &&
            stroka.Knopki[0] != null && stroka.Knopki[0].tip == KnopkaPredmeta.TipKnopki.Predmet)
        {
            stroka.Podtverdit();
            return;
        }

        vnutriKategorii = true;

        int indeks = zapomonennyeIndeksy[tekushayaKategoriya]; // -1 = вход на правую верхнюю кнопку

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
        if (stroka != null && vnutriKategorii && tekushayaKategoriya < zapomonennyeIndeksy.Length)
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

        // Циклы/действия — слева, предметы — справа (вход в строку попадает на предмет)
        if (kat.rezhim == RezhimKategorii.Cveti)
        {
            knopkaRadiusa = stroka.DobavitKnopku();
            knopkaRadiusa.NastroitCikl(IkonkaUrovnya(ikonkiRadiusa, urovenRadiusa), "Радиус");
            knopkaRadiusa.UstanovitZnachenie(podpisiRadiusa[urovenRadiusa]);
            knopkaRadiusa.knopka.onClick.AddListener(CiklRadiusa);

            knopkaSkorosti = stroka.DobavitKnopku();
            knopkaSkorosti.NastroitCikl(IkonkaUrovnya(ikonkiSkorosti, urovenSkorosti), "Скорость");
            knopkaSkorosti.UstanovitZnachenie(podpisiSkorosti[urovenSkorosti]);
            knopkaSkorosti.knopka.onClick.AddListener(CiklSkorosti);
        }
        else if (kat.rezhim == RezhimKategorii.Sekcii)
        {
            knopkaPlotnosti = stroka.DobavitKnopku();
            knopkaPlotnosti.NastroitCikl(IkonkaUrovnya(ikonkiPlotnosti, urovenPlotnosti), "Плотность");
            knopkaPlotnosti.UstanovitZnachenie(podpisiPlotnosti[urovenPlotnosti]);
            knopkaPlotnosti.knopka.onClick.AddListener(CiklPlotnosti);

            KnopkaPredmeta start = stroka.DobavitKnopku();
            start.NastroitDeystvie(ikonkaStarta, "Поставить");
            start.knopka.onClick.AddListener(PostavitSekciyu);
        }

        foreach (PredmetMenyu p in kat.predmety)
        {
            if (p == null || p.prefab == null) continue;
            KnopkaPredmeta k = stroka.DobavitKnopku();
            k.NastroitPredmet(p.prefab, p.ikonka, ImyaPredmeta(p));
            GameObject prefab = p.prefab; // захват для замыкания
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

    // ===== Логика кнопок =====

    private void NazhatiePredmeta(RezhimKategorii rezhim, GameObject prefab)
    {
        if (rezhim == RezhimKategorii.Sekcii)
        {
            // Мультивыбор: включаем/выключаем растение в смеси секции
            Nasazhdenie nas = prefab.GetComponent<Nasazhdenie>();
            bool etoKust = nas != null && nas.kategoriya == "Кусты";
            var spisok = etoKust ? VyborSekcii.Kusty : VyborSekcii.Derevya;
            if (spisok.Contains(prefab)) spisok.Remove(prefab);
            else spisok.Add(prefab);
            return; // меню остаётся открытым
        }

        // Одиночный выбор: инструмент в руку, меню закрывается, включается луч посадки
        VyborInstrumenta.TekushiyPrefab = prefab;
        ZakrytMenyu();
    }

    private void PostavitSekciyu()
    {
        if (!VyborSekcii.EstVybor())
        {
            Debug.LogWarning("Выберите хотя бы одно растение для секции!");
            return;
        }
        if (prefabUniversalnoySekcii == null)
        {
            Debug.LogError("MenyuInstrumentov: не назначен prefabUniversalnoySekcii!");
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
    }

    // ===== Циклы low/mid/high =====

    private void CiklRadiusa()
    {
        urovenRadiusa = (urovenRadiusa + 1) % urovniRadiusa.Length;
        PrimenitRadius();
        if (knopkaRadiusa != null)
        {
            knopkaRadiusa.UstanovitIkonku(IkonkaUrovnya(ikonkiRadiusa, urovenRadiusa));
            knopkaRadiusa.UstanovitZnachenie(podpisiRadiusa[urovenRadiusa]);
        }
    }

    private void CiklSkorosti()
    {
        urovenSkorosti = (urovenSkorosti + 1) % urovniSkorosti.Length;
        PrimenitSkorost();
        if (knopkaSkorosti != null)
        {
            knopkaSkorosti.UstanovitIkonku(IkonkaUrovnya(ikonkiSkorosti, urovenSkorosti));
            knopkaSkorosti.UstanovitZnachenie(podpisiSkorosti[urovenSkorosti]);
        }
    }

    private void CiklPlotnosti()
    {
        urovenPlotnosti = (urovenPlotnosti + 1) % urovniPlotnosti.Length;
        PrimenitPlotnost();
        if (knopkaPlotnosti != null)
        {
            knopkaPlotnosti.UstanovitIkonku(IkonkaUrovnya(ikonkiPlotnosti, urovenPlotnosti));
            knopkaPlotnosti.UstanovitZnachenie(podpisiPlotnosti[urovenPlotnosti]);
        }
    }

    private void PrimenitRadius()
    {
        if (urovniRadiusa.Length == 0) return;
        float val = urovniRadiusa[urovenRadiusa];
        if (posadkaCvetov != null) posadkaCvetov.diametrKisti = val;
        if (posadkaCvetovStaraya != null) posadkaCvetovStaraya.diametrKisti = val;
    }

    private void PrimenitSkorost()
    {
        if (urovniSkorosti.Length == 0) return;
        float val = urovniSkorosti[urovenSkorosti];
        if (posadkaCvetov != null) posadkaCvetov.skorostPosadki = val;
        if (posadkaCvetovStaraya != null) posadkaCvetovStaraya.skorostPosadki = val;
    }

    private void PrimenitPlotnost()
    {
        if (urovniPlotnosti.Length == 0) return;
        VyborSekcii.Plotnost = urovniPlotnosti[urovenPlotnosti];
    }

    // Безопасно берёт иконку уровня: пустой массив -> null (иконка скроется),
    // массив короче числа уровней -> берётся последняя иконка
    private Sprite IkonkaUrovnya(Sprite[] massiv, int uroven)
    {
        if (massiv == null || massiv.Length == 0) return null;
        return massiv[Mathf.Clamp(uroven, 0, massiv.Length - 1)];
    }

    // ===== Метки 'выбрано' =====

    private void ObnovitMetki()
    {
        if (!vnutriKategorii || stroka == null) return;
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