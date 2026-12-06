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

    public InputActionAsset naborDeistvii;
    public string imyaKarty = "XRI Left Interaction";
    public string imyaDeistviya = "PlaceTool";

    private LineRenderer luch;
    private InputAction deistvie;
    private GameObject prizrak;
    private Vector3 tochkaPopadaniya;
    private GameObject prefabSekcii;
    private Vector3 poslednyayaPozitsiyaPrizraka;
    private bool mozhnoPostavit = false;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2; luch.useWorldSpace = true; luch.startWidth = 0.05f; luch.endWidth = 0.05f;
        luch.enabled = false;

        if (materialLucha != null) luch.material = materialLucha;
        else { Shader s = Shader.Find("Universal Render Pipeline/Unlit"); if (s != null) luch.material = new Material(s); }

        if (naborDeistvii != null)
        {
            var k = naborDeistvii.FindActionMap(imyaKarty);
            if (k != null) deistvie = k.FindAction(imyaDeistviya);
        }
    }

    void OnEnable() { if (deistvie != null) { deistvie.performed += Postavit; deistvie.Enable(); } }
    void OnDisable()
    {
        if (deistvie != null) deistvie.performed -= Postavit;
        if (luch != null) luch.enabled = false;
        mozhnoPostavit = false;
        prefabSekcii = null;
        UnichtozhitPrizrak();
        VklyuchitStandartnyeLuchi(true);
    }

    void LateUpdate()
    {
        ObnovitPozitsiyu();
    }

    private void ObnovitPozitsiyu()
    {
        mozhnoPostavit = false;
        if (prefabSekcii != VyborInstrumenta.TekushiyPrefab) UnichtozhitPrizrak();
        prefabSekcii = VyborInstrumenta.TekushiyPrefab;
        bool etoSekciya = prefabSekcii != null && prefabSekcii.GetComponent<UniversalSekciya>() != null;

        if (!etoSekciya || SostoyanieMenyu.AnyMenuOpen)
        {
            luch.enabled = false;
            UnichtozhitPrizrak();
            VklyuchitStandartnyeLuchi(true);
            return;
        }

        VklyuchitStandartnyeLuchi(false);

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward;

        if (maskaTerreina == 0) { UnichtozhitPrizrak(); luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, nachalo + napravlenie * dlinaLucha); UstanovitTsvet(luch.material, Color.red); return; }

        // Ñòðåëÿåì â çåìëþ
        if (Physics.Raycast(nachalo, napravlenie, out RaycastHit hit, dlinaLucha, maskaTerreina, QueryTriggerInteraction.Ignore))
        {
            tochkaPopadaniya = hit.point;
            mozhnoPostavit = ProveritMesto(tochkaPopadaniya, prefabSekcii.GetComponent<UniversalSekciya>());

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
            PokazatPrizrak(prefabSekcii, tochkaPopadaniya); // Ïîêàçûâàåì ïðèçðàê â ëþáîì ñëó÷àå, íî îí áóäåò êðàñíûì
        }
        else
        {
            mozhnoPostavit = false;
            luch.enabled = true; luch.SetPosition(0, nachalo); luch.SetPosition(1, nachalo + napravlenie * dlinaLucha); UstanovitTsvet(luch.material, Color.red);
            UnichtozhitPrizrak();
        }
    }

    private bool ProveritMesto(Vector3 centr, UniversalSekciya sek)
    {
        // 1. Ïðîâåðêà íà ïóñòîòó (ñâèñàíèå ñ êðàÿ) - 4 ëó÷à ïî óãëàì
        Vector3 halfSize = new Vector3(sek.shirina / 2f - 0.5f, 1f, sek.dlina / 2f - 0.5f);
        Vector3[] corners = {
            centr + new Vector3(halfSize.x, 0, halfSize.z), centr + new Vector3(-halfSize.x, 0, halfSize.z),
            centr + new Vector3(halfSize.x, 0, -halfSize.z), centr + new Vector3(-halfSize.x, 0, -halfSize.z)
        };
        foreach (var corner in corners)
        {
            if (!Physics.Raycast(corner + Vector3.up * 10f, Vector3.down, out _, 20f, maskaTerreina))
                return false; // Óãîë âèñèò â âîçäóõå
        }

        // 2. Ïðîâåðêà íà ïåðåñå÷åíèå ñ äðóãèìè ñåêöèÿìè/êëóìáàìè
        Collider[] hits = Physics.OverlapBox(centr + Vector3.up * 1f, new Vector3(sek.shirina / 2f - 0.5f, 1f, sek.dlina / 2f - 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.GetComponentInParent<UniversalSekciya>() != null || h.GetComponentInParent<KlumbaTile>() != null)
                return false;
        }

        return true;
    }

    [Header("Ñáðàñûâàòü èíñòðóìåíò ïîñëå óñïåøíîé óñòàíîâêè?")]
    public bool sbrositPoslePostavki = false;

    private void Postavit(InputAction.CallbackContext ctx)
    {
        if (SostoyanieMenyu.AnyMenuOpen) return;
        Physics.SyncTransforms();
        ObnovitPozitsiyu();
        if (prefabSekcii == null || prefabSekcii.GetComponent<UniversalSekciya>() == null) return;

        if (luch.enabled && prizrak != null && mozhnoPostavit)
        {
            GameObject novaya = Instantiate(prefabSekcii, tochkaPopadaniya, Quaternion.identity);
            novaya.name = "Universalnaya_Sekciya";
            if (sbrositPoslePostavki) VyborInstrumenta.TekushiyPrefab = null;
        }
    }

    private void PokazatPrizrak(GameObject prefab, Vector3 pos)
    {
        if (prizrak == null)
        {
            prizrak = Instantiate(prefab, pos, Quaternion.identity);
            poslednyayaPozitsiyaPrizraka = pos;
            prizrak.name = "Prizrak_Sekcii";
            UniversalSekciya sek = prizrak.GetComponent<UniversalSekciya>();
            if (sek != null) sek.etoPrizrak = true;

            // ÎÒÊËÞ×ÀÅÌ ÊÎËËÀÉÄÅÐÛ ÏÐÈÇÐÀÊÀ (×òîáû îí ñàì ñåáÿ íå áëîêèðîâàë)
            Collider[] cols = prizrak.GetComponentsInChildren<Collider>(true);
            foreach (var c in cols) c.enabled = false;

            if (materialPrizraka != null)
                foreach (var r in prizrak.GetComponentsInChildren<Renderer>()) r.sharedMaterial = materialPrizraka;
        }
        prizrak.SetActive(true);
        prizrak.transform.position = pos;
        if ((pos - poslednyayaPozitsiyaPrizraka).sqrMagnitude >= 0.01f)
        {
            UniversalSekciya sek = prizrak.GetComponent<UniversalSekciya>();
            if (sek != null) sek.ObnovitPodlozhku();
            poslednyayaPozitsiyaPrizraka = pos;
        }
    }

    private void UnichtozhitPrizrak() { if (prizrak != null) { Destroy(prizrak); prizrak = null; } }
    private void UstanovitTsvet(Material mat, Color c) { if (mat != null && mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); }
    private void VklyuchitStandartnyeLuchi(bool vklyuchit) { if (standartnyeLuchi != null) foreach (var line in standartnyeLuchi) if (line != null) line.enabled = vklyuchit; }
}