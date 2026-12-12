using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DzhoystikNavigatsiyaInventarya : MonoBehaviour
{
    [Header("Основная панель инвентаря")]
    public GameObject panelMenu;
    public Selectable[] elementyMenu;
    public float shagSlaidera = 0.1f;
    public float porogNaklona = 0.5f;
    public InputActionAsset naborDeistvii;
    public string imyaKartyDzhoystika = "XRI Right Interaction";
    public string imyaDeistviyaDzhoystika = "MenuJoystick";
    public string imyaKartyKlika = "XRI Right Interaction";
    public string imyaDeistviyaKlika = "MenuConfirm";
    public Behaviour komponentPovorota;
    public Behaviour komponentPeredvizheniya;
    public bool pokazyvatSyrieZnacheniya = false;

    [Header("=== 'Заменить вид': одна панель на все категории ===")]
    public GameObject panelZameny;
    [Tooltip("Контейнер с GridLayoutGroup. Если пусто — используется сама панель.")]
    public RectTransform konteynerKnopok;
    public KnopkaZamenyVida prefabKnopkiZameny;
    public KategoriyaZameny[] kategoriiZameny;

    [Header("Кнопка 'Заменить вид' в основном меню")]
    public Button knopkaZamenitVid;
    public InventarDeystviy inventar;

    private InputAction deistvieDzhoystika;
    private InputAction deistvieKlika;
    private int tekushiyIndeks = 0;
    private bool zhdyomNeytral = false;
    private bool panelByloOtkrytoProshlyiKadr = false;
    private bool rezhimZameny = false;
    private Nasazhdenie zamenyaemyiObyekt = null;
    private int tekushiyIndeksZameny = 0;
    private KnopkaZamenyVida[] tekushieKnopkiZameny;
    private int tekushieKolonkiZameny = 2;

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
        SostoyanieMenyu.InventoryOpen = false;
        zhdyomNeytral = false;
        panelByloOtkrytoProshlyiKadr = false;
        if (rezhimZameny) ZakrytPanelZameny();
    }

    void Awake()
    {
        if (naborDeistvii == null)
        {
            Debug.LogWarning("DzhoystikNavigatsiyaInventarya: naborDeistvii не назначен!");
            return;
        }
        var kartaDzhoystika = naborDeistvii.FindActionMap(imyaKartyDzhoystika);
        if (kartaDzhoystika != null) deistvieDzhoystika = kartaDzhoystika.FindAction(imyaDeistviyaDzhoystika);
        var kartaKlika = naborDeistvii.FindActionMap(imyaKartyKlika);
        if (kartaKlika != null) deistvieKlika = kartaKlika.FindAction(imyaDeistviyaKlika);
    }

    void Update()
    {
        bool menyuOtkryto = panelMenu != null && panelMenu.activeInHierarchy;
        SostoyanieMenyu.InventoryOpen = menyuOtkryto;

        // ВРЕМЕННЫЙ ЛОГ — удалить после диагностики
        if (!menyuOtkryto)
        {
            zhdyomNeytral = false;
            panelByloOtkrytoProshlyiKadr = false;
            if (rezhimZameny) ZakrytPanelZameny();
            return;
        }
        if (rezhimZameny)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                if (tekushieKnopkiZameny != null && tekushiyIndeksZameny >= 0 && tekushiyIndeksZameny < tekushieKnopkiZameny.Length && tekushieKnopkiZameny[tekushiyIndeksZameny] != null)
                    EventSystem.current.SetSelectedGameObject(tekushieKnopkiZameny[tekushiyIndeksZameny].gameObject);
            }
            return;
        }
        if (!panelByloOtkrytoProshlyiKadr || !ElementDostupen(tekushiyIndeks))
            VybratElementPoIndeksu(NaytiPervyiDostupniyIndeks());
        else if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            VybratElementPoIndeksu(tekushiyIndeks);
        panelByloOtkrytoProshlyiKadr = menyuOtkryto;
    }

    void LateUpdate()
    {
        bool blokirovat = SostoyanieMenyu.AnyMenuOpen;
        if (komponentPovorota != null) komponentPovorota.enabled = !blokirovat;
        if (komponentPeredvizheniya != null) komponentPeredvizheniya.enabled = !blokirovat;
    }

    private void SobytieDzhoystikaSbros(InputAction.CallbackContext context) { zhdyomNeytral = false; }

    private void SobytieDzhoystika(InputAction.CallbackContext context)
    {
        bool menyuOtkryto = panelMenu != null && panelMenu.activeInHierarchy;
        Vector2 znachenie = context.ReadValue<Vector2>();
        if (pokazyvatSyrieZnacheniya)
            Debug.Log("Джойстик: значение = " + znachenie + " (меню открыто: " + menyuOtkryto + ")");
        if (!menyuOtkryto) return;
        if (znachenie.magnitude < porogNaklona * 0.6f)
        {
            zhdyomNeytral = false;
            return;
        }
        if (!zhdyomNeytral && znachenie.magnitude > porogNaklona)
        {
            ObrabotatNaklon(znachenie);
            zhdyomNeytral = true;
        }
    }

    private void ObrabotatNaklon(Vector2 napravlenie)
    {
        if (rezhimZameny) { ObrabotatNaklonZameny(napravlenie); return; }
        bool gorizontal = Mathf.Abs(napravlenie.x) > Mathf.Abs(napravlenie.y);
        if (gorizontal)
        {
            if (inventar == null || !inventar.RezhimVrascheniya)
                IzmenitSlaiderEsliVybran(napravlenie.x > 0 ? shagSlaidera : -shagSlaidera);
        }
        else PereklyuchitElement(napravlenie.y > 0 ? -1 : 1);
    }

    private void ObrabotatNaklonZameny(Vector2 napravlenie)
    {
        bool gorizontal = Mathf.Abs(napravlenie.x) > Mathf.Abs(napravlenie.y);
        bool setka = tekushieKolonkiZameny > 1;
        if (gorizontal)
        {
            if (setka)
            {
                if (!ShagPoRyaduZameny(napravlenie.x > 0 ? 1 : -1)) ZakrytPanelZameny();
            }
            else ZakrytPanelZameny();
            return;
        }
        int shag = napravlenie.y > 0 ? -1 : 1;
        if (setka) ShagPoKolonkeZameny(shag);
        else PereklyuchitElementZameny(shag);
    }

    private void PereklyuchitElement(int napravlenie)
    {
        if (elementyMenu == null || elementyMenu.Length == 0) return;
        if (inventar != null) inventar.ZakonchitRezhimy();
        int noviyIndeks = tekushiyIndeks < 0 ? (napravlenie > 0 ? -1 : 0) : tekushiyIndeks;
        for (int popytka = 0; popytka < elementyMenu.Length; popytka++)
        {
            noviyIndeks = (noviyIndeks + napravlenie + elementyMenu.Length) % elementyMenu.Length;
            if (ElementDostupen(noviyIndeks)) { VybratElementPoIndeksu(noviyIndeks); return; }
        }
    }

    private void PereklyuchitElementZameny(int napravlenie)
    {
        if (tekushieKnopkiZameny == null || tekushieKnopkiZameny.Length == 0) return;
        int noviy = (tekushiyIndeksZameny + napravlenie + tekushieKnopkiZameny.Length) % tekushieKnopkiZameny.Length;
        VybratElementZameny(noviy);
    }

    private void ShagPoKolonkeZameny(int napravlenie)
    {
        int vsego = tekushieKnopkiZameny.Length;
        if (vsego == 0) return;
        int kolonka = tekushiyIndeksZameny % tekushieKolonkiZameny;
        int stroka = tekushiyIndeksZameny / tekushieKolonkiZameny;
        int strokVsego = (vsego + tekushieKolonkiZameny - 1) / tekushieKolonkiZameny;
        int noviy = tekushiyIndeksZameny;
        for (int popytka = 0; popytka < strokVsego; popytka++)
        {
            stroka = (stroka + napravlenie + strokVsego) % strokVsego;
            int kandidat = stroka * tekushieKolonkiZameny + kolonka;
            if (kandidat < vsego) { noviy = kandidat; break; }
        }
        VybratElementZameny(noviy);
    }

    private bool ShagPoRyaduZameny(int napravlenie)
    {
        int vsego = tekushieKnopkiZameny.Length;
        if (vsego == 0) return false;
        int kolonka = tekushiyIndeksZameny % tekushieKolonkiZameny;
        int kandidat = tekushiyIndeksZameny + napravlenie;
        if (kandidat < 0 || kandidat >= vsego) return false;
        int kandidatKolonka = kandidat % tekushieKolonkiZameny;
        if (kandidatKolonka == 0 && napravlenie > 0) return false;
        if (kandidatKolonka == tekushieKolonkiZameny - 1 && napravlenie < 0) return false;
        if (Mathf.Abs(kandidatKolonka - kolonka) != 1) return false;
        VybratElementZameny(kandidat);
        return true;
    }

    private void VybratElementZameny(int indeks)
    {
        tekushiyIndeksZameny = indeks;
        if (tekushieKnopkiZameny[indeks] != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(tekushieKnopkiZameny[indeks].gameObject);
    }

    private bool ElementDostupen(int indeks)
    {
        if (elementyMenu == null || indeks < 0 || indeks >= elementyMenu.Length) return false;
        Selectable element = elementyMenu[indeks];
        return element != null && element.isActiveAndEnabled && element.IsInteractable();
    }

    private int NaytiPervyiDostupniyIndeks()
    {
        if (elementyMenu == null) return -1;
        for (int i = 0; i < elementyMenu.Length; i++)
            if (ElementDostupen(i)) return i;
        return -1;
    }

    private void VybratElementPoIndeksu(int indeks)
    {
        tekushiyIndeks = ElementDostupen(indeks) ? indeks : -1;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(tekushiyIndeks >= 0 ? elementyMenu[tekushiyIndeks].gameObject : null);
    }

    private void IzmenitSlaiderEsliVybran(float izmenenie)
    {
        if (!ElementDostupen(tekushiyIndeks)) return;
        Slider slaider = elementyMenu[tekushiyIndeks] as Slider;
        if (slaider != null) slaider.value += izmenenie;
    }

    private void NazhatieKlika(InputAction.CallbackContext context)
    {
        bool menyuOtkryto = panelMenu != null && panelMenu.activeInHierarchy;
        if (!menyuOtkryto) return;
        if (rezhimZameny)
        {
            if (tekushieKnopkiZameny != null && tekushiyIndeksZameny >= 0 && tekushiyIndeksZameny < tekushieKnopkiZameny.Length && tekushieKnopkiZameny[tekushiyIndeksZameny] != null)
                tekushieKnopkiZameny[tekushiyIndeksZameny].Nazhat();
            return;
        }
        if (!ElementDostupen(tekushiyIndeks)) return;
        Button knopka = elementyMenu[tekushiyIndeks] as Button;
        if (knopka != null && knopka.isActiveAndEnabled && knopka.IsInteractable()) knopka.onClick.Invoke();
    }

    // ===== Публичный API панели замены =====

    public void OtkrytPanelZameny(Nasazhdenie tekushiy)
    {
        if (tekushiy == null || tekushiy.ZafiksirovanoVHierarhii()) return;
        if (panelZameny == null || prefabKnopkiZameny == null)
        {
            Debug.LogWarning("DzhoystikNavigatsiyaInventarya: не назначены panelZameny / prefabKnopkiZameny.");
            return;
        }

        KategoriyaZameny gruppa = NaytiKategoriyu(tekushiy.kategoriya);
        if (gruppa == null || gruppa.varianty == null || gruppa.varianty.Length == 0)
        {
            Debug.LogWarning("DzhoystikNavigatsiyaInventarya: нет вариантов для категории '" + tekushiy.kategoriya + "'.");
            return;
        }

        RectTransform konteyner = konteynerKnopok != null ? konteynerKnopok : panelZameny.transform as RectTransform;

        if (konteyner == null) return;
        var varianty = new System.Collections.Generic.List<VariantZameny>();
        foreach (var variant in gruppa.varianty)
        {
            if (variant == null || variant.prefabNasazhdeniya == null) continue;
            Nasazhdenie nas = variant.prefabNasazhdeniya.GetComponent<Nasazhdenie>();
            if (nas != null && nas.kategoriya == tekushiy.kategoriya) varianty.Add(variant);
        }
        if (varianty.Count == 0) return;
        OchistitKnopkiZameny();

        // Колонки: необязательное переопределение на категорию, иначе настройка сетки.
        GridLayoutGroup setka = konteyner.GetComponent<GridLayoutGroup>();
        if (setka != null && gruppa.kolonok > 0)
        {
            setka.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            setka.constraintCount = gruppa.kolonok;
        }

        zamenyaemyiObyekt = tekushiy;
        rezhimZameny = true;
        panelZameny.SetActive(true);

        int indeksTekushchego = 0;
        tekushieKnopkiZameny = new KnopkaZamenyVida[varianty.Count];
        for (int i = 0; i < varianty.Count; i++)
        {
            VariantZameny variant = varianty[i];
            KnopkaZamenyVida knopka = Instantiate(prefabKnopkiZameny, konteyner);
            bool etoTekushiy = tekushiy.sourcePrefab != null && variant.prefabNasazhdeniya == tekushiy.sourcePrefab;
            if (etoTekushiy) indeksTekushchego = i;
            knopka.Nastroit(variant, etoTekushiy);
            GameObject prefab = variant.prefabNasazhdeniya; // захват для замыкания
            if (knopka.Knopka != null)
            {
                knopka.Knopka.interactable = prefab != null;
                knopka.Knopka.onClick.AddListener(() => PrimenitZamenu(prefab));
            }
            tekushieKnopkiZameny[i] = knopka;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(konteyner);
        tekushieKolonkiZameny = PoluchitKolonkiSetki(konteyner, tekushieKnopkiZameny.Length);
        tekushiyIndeksZameny = indeksTekushchego;
        VybratElementZameny(indeksTekushchego);
        Debug.Log("Замена вида (" + tekushiy.kategoriya + ") открыта для: " + tekushiy.vidNasazhdeniya);
    }

    private void OchistitKnopkiZameny()
    {
        if (tekushieKnopkiZameny == null) return;
        foreach (var knopka in tekushieKnopkiZameny)
        {
            if (knopka == null) continue;
            knopka.gameObject.SetActive(false);
            Destroy(knopka.gameObject);
        }
        tekushieKnopkiZameny = null;
    }

    public void ZakrytPanelZameny()
    {
        rezhimZameny = false;
        zamenyaemyiObyekt = null;
        OchistitKnopkiZameny();
        if (panelZameny != null) panelZameny.SetActive(false);

        bool menyuOtkryto = panelMenu != null && panelMenu.activeInHierarchy;
        if (menyuOtkryto && knopkaZamenitVid != null && elementyMenu != null)
        {
            for (int i = 0; i < elementyMenu.Length; i++)
            {
                if (elementyMenu[i] == knopkaZamenitVid) { VybratElementPoIndeksu(i); return; }
            }
        }
    }

    public void PrimenitZamenu(GameObject prefabNovogoVida)
    {
        if (prefabNovogoVida == null) return;
        Nasazhdenie obrazec = prefabNovogoVida.GetComponent<Nasazhdenie>();
        if (obrazec == null || zamenyaemyiObyekt == null || obrazec.kategoriya != zamenyaemyiObyekt.kategoriya) return;
        if (prefabNovogoVida == zamenyaemyiObyekt.sourcePrefab) { ZakrytPanelZameny(); return; }
        if (zamenyaemyiObyekt != null && !zamenyaemyiObyekt.ZafiksirovanoVHierarhii())
        {
            Transform t = zamenyaemyiObyekt.transform;
            Vector3 pos = t.position;
            Quaternion rot = t.rotation;
            Vector3 scale = t.localScale;
            Vector3 original = zamenyaemyiObyekt.ishodnyiRazmer;
            float factor = Mathf.Abs(original.x) > 0.0001f ? scale.x / original.x : 1f;
            bool zafiks = zamenyaemyiObyekt.zafiksirovano;
            Transform parent = t.parent;

            GameObject novoe = Instantiate(prefabNovogoVida, pos, rot, parent);
            novoe.transform.localScale *= Mathf.Max(0.01f, factor);
            Nasazhdenie nas = novoe.GetComponent<Nasazhdenie>();
            if (nas != null)
            {
                nas.sourcePrefab = prefabNovogoVida;
                nas.zafiksirovano = zafiks;
            }
            UniversalSekciya sekciya = zamenyaemyiObyekt.GetComponentInParent<UniversalSekciya>();
            if (sekciya != null && nas != null) sekciya.ZamenitRastenie(zamenyaemyiObyekt.gameObject, novoe);
            Destroy(zamenyaemyiObyekt.gameObject);
            if (inventar != null && nas != null)
            {
                if (inventar.vybor != null) inventar.vybor.VybratPosleZameny(nas);
                else inventar.UstanovitTekushiyObyekt(nas);
            }
            Debug.Log("Заменено на вид: " + (nas != null ? nas.vidNasazhdeniya : novoe.name));
        }
        ZakrytPanelZameny();
    }

    private KategoriyaZameny NaytiKategoriyu(string kategoriya)
    {
        if (kategoriiZameny == null) return null;
        foreach (KategoriyaZameny k in kategoriiZameny)
            if (k != null && k.kategoriya == kategoriya) return k;
        return null;
    }

    private int PoluchitKolonkiSetki(RectTransform konteyner, int kolichestvo)
    {
        GridLayoutGroup setka = konteyner.GetComponent<GridLayoutGroup>();
        if (setka == null) return 1;
        if (setka.constraint == GridLayoutGroup.Constraint.FixedColumnCount)
            return Mathf.Max(1, setka.constraintCount);
        if (setka.constraint == GridLayoutGroup.Constraint.FixedRowCount)
            return Mathf.Max(1, Mathf.CeilToInt(kolichestvo / (float)Mathf.Max(1, setka.constraintCount)));
        float shirina = konteyner.rect.width - setka.padding.horizontal;
        float shag = setka.cellSize.x + setka.spacing.x;
        return shag > 0.001f ? Mathf.Max(1, Mathf.FloorToInt((shirina + setka.spacing.x) / shag)) : 1;
    }
}

public static class SostoyanieMenyu
{
    // Вызывается в момент перехода: все меню закрыты -> любое меню открылось
    public static event System.Action MenyuOtkrylos;

    private static bool inventoryOpen;
    private static bool toolsMenuOpen;

    public static bool InventoryOpen
    {
        get { return inventoryOpen; }
        set { Ustanovit(ref inventoryOpen, value); }
    }

    public static bool ToolsMenuOpen
    {
        get { return toolsMenuOpen; }
        set { Ustanovit(ref toolsMenuOpen, value); }
    }

    public static bool AnyMenuOpen
    {
        get { return inventoryOpen || toolsMenuOpen; }
    }

    public static void UstanovitMenyu(bool inventar, bool instrumenty)
    {
        bool byloOtkryto = AnyMenuOpen;
        inventoryOpen = inventar;
        toolsMenuOpen = instrumenty;
        if (!byloOtkryto && AnyMenuOpen) MenyuOtkrylos?.Invoke();
    }

    private static void Ustanovit(ref bool pole, bool znachenie)
    {
        if (pole == znachenie) return;

        bool byloOtkryto = AnyMenuOpen;
        pole = znachenie;

        if (!byloOtkryto && AnyMenuOpen && MenyuOtkrylos != null)
            MenyuOtkrylos();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Sbrosit()
    {
        inventoryOpen = false;
        toolsMenuOpen = false;
        MenyuOtkrylos = null;
    }
}