using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PereklyuchatelRezhimov : MonoBehaviour
{
    [Header("Панели режимов (включается ровно одна)")]
    public GameObject panelInventarya;
    public GameObject panelInstrumentov;

    [Header("Весь asset с действиями")]
    public InputActionAsset naborDeistvii;

    [Header("Карта и действия кнопок режимов")]
    public string imyaKarty = "XRI Right Interaction";
    public string imyaDeistviyaInventarya = "ModeInventory";
    public string imyaDeistviyaInstrumentov = "ModeTools";

    [Header("Инвентарь (гасим режим поворота при переключении)")]
    public InventarDeystviy inventar;

    [Header("Что выключать, пока открыто любое меню (interactor'ы правой руки)")]
    public Behaviour[] komponentyZahvata;

    [Header("Повторное нажатие активной кнопки закрывает меню?")]
    public bool zakryvatPoVtornomuNazhatiyu = true;

    private InputAction deistvieInventarya;
    private InputAction deistvieInstrumentov;

    void Awake()
    {
        if (naborDeistvii == null)
        {
            Debug.LogWarning("PereklyuchatelRezhimov: naborDeistvii не назначен!");
            return;
        }

        var karta = naborDeistvii.FindActionMap(imyaKarty);
        if (karta != null)
        {
            deistvieInventarya = karta.FindAction(imyaDeistviyaInventarya);
            deistvieInstrumentov = karta.FindAction(imyaDeistviyaInstrumentov);
        }

        if (deistvieInventarya == null)
            Debug.LogWarning("PereklyuchatelRezhimov: действие '" + imyaDeistviyaInventarya + "' не найдено.");
        if (deistvieInstrumentov == null)
            Debug.LogWarning("PereklyuchatelRezhimov: действие '" + imyaDeistviyaInstrumentov + "' не найдено.");
    }

    [Header("Авто-закрытие меню при выборе инструмента")]
    public bool zakryvatPriVyboreInstrumenta = true;

    private GameObject posledniyPrefab;

    void Update()
    {
        if (!zakryvatPriVyboreInstrumenta) return;

        GameObject tekushiy = VyborInstrumenta.TekushiyPrefab;
        if (tekushiy == posledniyPrefab) return;

        if (tekushiy != null && SostoyanieMenyu.AnyMenuOpen) ZakrytVsyo();
        posledniyPrefab = tekushiy;
    }

    void OnEnable()
    {
        if (deistvieInventarya != null)
        {
            deistvieInventarya.performed += NazhatieInventarya;
            deistvieInventarya.Enable();
        }
        if (deistvieInstrumentov != null)
        {
            deistvieInstrumentov.performed += NazhatieInstrumenty;
            deistvieInstrumentov.Enable();
        }
    }

    void OnDisable()
    {
        if (deistvieInventarya != null) deistvieInventarya.performed -= NazhatieInventarya;
        if (deistvieInstrumentov != null) deistvieInstrumentov.performed -= NazhatieInstrumenty;
    }

    private void NazhatieInventarya(InputAction.CallbackContext context)
    {
        bool uzheOtkryto = panelInventarya != null && panelInventarya.activeInHierarchy;
        if (uzheOtkryto && zakryvatPoVtornomuNazhatiyu) { ZakrytVsyo(); return; }
        OtkrytRezhim(panelInventarya);
    }

    private void NazhatieInstrumenty(InputAction.CallbackContext context)
    {
        bool uzheOtkryto = panelInstrumentov != null && panelInstrumentov.activeInHierarchy;
        if (uzheOtkryto && zakryvatPoVtornomuNazhatiyu) { ZakrytVsyo(); return; }
        OtkrytRezhim(panelInstrumentov);
    }

    private void OtkrytRezhim(GameObject nuzhnayaPanel)
    {
        if (inventar != null) inventar.ZakonchitRezhimy();

        if (panelInventarya != null) panelInventarya.SetActive(panelInventarya == nuzhnayaPanel);
        if (panelInstrumentov != null) panelInstrumentov.SetActive(panelInstrumentov == nuzhnayaPanel);

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void ZakrytVsyo()
    {
        if (inventar != null) inventar.ZakonchitRezhimy();
        if (panelInventarya != null) panelInventarya.SetActive(false);
        if (panelInstrumentov != null) panelInstrumentov.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        bool blokirovat = SostoyanieMenyu.AnyMenuOpen;
        if (komponentyZahvata == null) return;
        for (int i = 0; i < komponentyZahvata.Length; i++)
        {
            if (komponentyZahvata[i] != null)
                komponentyZahvata[i].enabled = !blokirovat;
        }
    }
}