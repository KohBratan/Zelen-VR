using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

[RequireComponent(typeof(LineRenderer))]
public class PosadkaSekcii : MonoBehaviour
{
    public Transform tochkaStarta;
    public LayerMask maskaTerreina;
    public float dlinaLucha = 50f;

    public Material materialLucha;
    public Material materialPrizraka;

    public XRInteractorLineVisual[] standartnyeLuchi;

    [Header("Действие установки секции (триггер)")]
    [SerializeField] private InputActionReference placeToolRef;

    private LineRenderer luch;
    private System.IDisposable podpiskaVvoda;
    private GhostPreviewHandle prizrak;
    private Vector3 tochkaPopadaniya;
    private GameObject prefabSekcii;
    private bool mozhnoPostavit = false;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2; luch.useWorldSpace = true; luch.startWidth = 0.05f; luch.endWidth = 0.05f;
        luch.enabled = false;

        if (materialLucha != null) luch.material = materialLucha;
        else { Shader s = Shader.Find("Universal Render Pipeline/Unlit"); if (s != null) luch.material = new Material(s); }

        prizrak = new GhostPreviewHandle(materialPrizraka, cherezSvoyMaterial: true, pometchatSekciyuPrizrakom: true);
    }

    void OnEnable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = VrInputRouter.Instance.Subscribe(this, placeToolRef, "Установка секции насаждений", Postavit);
    }

    void OnDisable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = null;
        if (luch != null) luch.enabled = false;
        prizrak.Osvobodit();
    }

    void LateUpdate()
    {
        prefabSekcii = VyborInstrumenta.TekushiyPrefab;
        bool etoSekciya = prefabSekcii != null && prefabSekcii.GetComponent<UniversalSekciya>() != null;

        if (!etoSekciya || SostoyanieMenyu.AnyMenuOpen)
        {
            luch.enabled = false;
            prizrak.Osvobodit();
            VklyuchitStandartnyeLuchi(true);
            return;
        }

        VklyuchitStandartnyeLuchi(false);

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward;

        if (maskaTerreina == 0) { luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, nachalo + napravlenie * dlinaLucha); UstanovitTsvet(luch.material, Color.red); return; }

        // Стреляем в землю
        if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hit, dlinaLucha, maskaTerreina, QueryTriggerInteraction.Ignore))
        {
            tochkaPopadaniya = hit.point;
            mozhnoPostavit = PlacementValidator.ProveritMestoSekcii(tochkaPopadaniya, prefabSekcii.GetComponent<UniversalSekciya>(), maskaTerreina).Razresheno;

            luch.enabled = true;
            luch.SetPosition(0, nachalo);
            luch.SetPosition(1, hit.point);

            if (mozhnoPostavit)
            {
                UstanovitTsvet(luch.material, Color.green);
            }
            else
            {
                UstanovitTsvet(luch.material, Color.red);
            }
            prizrak.Pokazat(prefabSekcii, tochkaPopadaniya); // Показываем призрак в любом случае, но он будет красным
        }
        else
        {
            mozhnoPostavit = false;
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, nachalo + napravlenie * dlinaLucha); UstanovitTsvet(luch.material, Color.red);
            prizrak.Osvobodit();
        }
    }

    [Header("Сбрасывать инструмент после успешной установки?")]
    public bool sbrositPoslePostavki = false;

    private void Postavit(InputAction.CallbackContext ctx)
    {
        if (SostoyanieMenyu.AnyMenuOpen) return;
        if (prefabSekcii == null || prefabSekcii.GetComponent<UniversalSekciya>() == null) return;

        if (luch.enabled && prizrak.Tekushiy != null && mozhnoPostavit)
        {
            GameObject novaya = Instantiate(prefabSekcii, tochkaPopadaniya, Quaternion.identity);
            novaya.name = "Universalnaya_Sekciya";

            // Состав передаётся явно: Unity сериализует пустой экземпляр
            // SectionComposition вместо null, и без этого секция остаётся пустой.
            UniversalSekciya sek = novaya.GetComponent<UniversalSekciya>();
            if (sek != null) sek.sostav = SectionComposition.IzVyboraSekcii();

            if (sbrositPoslePostavki) VyborInstrumenta.TekushiyPrefab = null;
        }
    }

    private void UstanovitTsvet(Material mat, Color c) { if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); }
    private void VklyuchitStandartnyeLuchi(bool vklyuchit) { if (standartnyeLuchi != null) foreach (var line in standartnyeLuchi) if (line != null) line.enabled = vklyuchit; }
}