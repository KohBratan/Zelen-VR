using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class RisovanieGazona : MonoBehaviour
{
    [Header("Откуда идёт луч (если пусто - сам объект)")]
    public Transform tochkaStarta;

    [Header("Слой террейна")]
    public LayerMask maskaTerreina;

    [Header("Длина луча")]
    public float dlinaLucha = 30f;

    [Header("Размер ячейки сетки (метры)")]
    public float razmerYacheyki = 1f;

    [Header("Контейнер для газонов (необязательно)")]
    public Transform kontejnerGazonov;

    [Header("Материал луча и материал призрака")]
    public Material materialLucha;
    public Material materialPrizraka;

    [Header("Отдельный префаб-призрак (если пусто - создаётся Quad 1x1)")]
    public GameObject prefabPrizraka;

    [Header("Цвет луча: попал на свободную ячейку / не попал или ячейка занята")]
    public Color tsvetPopal = Color.green;
    public Color tsvetNePopal = Color.red;

    [Header("Действие рисования газона (триггер)")]
    [SerializeField] private InputActionReference paintGazonRef;

    private System.IDisposable podpiskaRisovaniya;
    private bool risuem = false;
    private LineRenderer luch;
    private Material materialLuchaKopiya;
    private Dictionary<Vector2Int, GameObject> yacheyki = new Dictionary<Vector2Int, GameObject>();

    private GhostPreviewHandle prizrak;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2;
        luch.useWorldSpace = true;
        luch.startWidth = 0.01f;
        luch.endWidth = 0.01f;
        luch.startColor = Color.white;
        luch.endColor = Color.white;
        luch.enabled = false;

        if (materialLucha != null) luch.material = materialLucha;
        else { Shader shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader != null) luch.material = new Material(shader); }
        materialLuchaKopiya = luch.material;

        prizrak = new GhostPreviewHandle(materialPrizraka, kastomnoeSozdanie: SozdatKvadrat);
    }

    void OnEnable()
    {
        podpiskaRisovaniya?.Dispose();
        podpiskaRisovaniya = VrInputRouter.Instance.Subscribe(this, paintGazonRef, "Рисование газона", NachatRisovanie, ZakonchitRisovanie);
    }

    void OnDisable()
    {
        podpiskaRisovaniya?.Dispose();
        podpiskaRisovaniya = null;
        if (luch != null) luch.enabled = false;
        prizrak.Skryt();
    }

    void OnDestroy() { prizrak?.Osvobodit(); }

    void LateUpdate()
    {
        if (SostoyanieMenyu.AnyMenuOpen) { luch.enabled = false; prizrak.Skryt(); return; }
        GameObject prefab = VyborInstrumenta.TekushiyPrefab;
        bool etoGazon = prefab != null && prefab.GetComponent<GazonTile>() != null;

        if (!etoGazon)
        {
            luch.enabled = false;
            prizrak.Skryt();
            return;
        }

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position;
        Vector3 napravlenie = start.forward;
        Vector3 konets = nachalo + napravlenie * dlinaLucha;

        RaycastHit hit;
        if (Physics.Raycast(nachalo, napravlenie, out hit, dlinaLucha, ~0, QueryTriggerInteraction.Ignore))
        {
            konets = hit.point;

            int x = Mathf.FloorToInt(hit.point.x / razmerYacheyki);
            int z = Mathf.FloorToInt(hit.point.z / razmerYacheyki);
            Vector2Int klyuch = new Vector2Int(x, z);

            if (yacheyki.ContainsKey(klyuch) && yacheyki[klyuch] == null) yacheyki.Remove(klyuch);
            bool yacheykaSvobodna = !yacheyki.ContainsKey(klyuch);

            Vector3 tsentr = new Vector3((x + 0.5f) * razmerYacheyki, hit.point.y, (z + 0.5f) * razmerYacheyki);

            bool mozhnoStavit = yacheykaSvobodna;

            // ПРОВЕРКА: Если навелись на клумбу, проверяем, влезает ли квадрат газона целиком
            KlumbaTile klumba = hit.collider.GetComponentInParent<KlumbaTile>();
            if (klumba != null && !PlacementValidator.KvadratGazonaVnutriKlumby(klumba, tsentr, razmerYacheyki))
                mozhnoStavit = false; // Газон вылезает за забор - запрещаем!

            if (mozhnoStavit)
            {
                PokazatPrizrak(tsentr);
                UstanovitTsvetLucha(tsvetPopal);
            }
            else
            {
                prizrak.Skryt();
                UstanovitTsvetLucha(tsvetNePopal);
            }

            if (risuem && mozhnoStavit)
            {
                SozdatYacheyku(x, z, hit.point);
            }
        }
        else
        {
            prizrak.Skryt();
            UstanovitTsvetLucha(tsvetNePopal);
        }

        luch.enabled = true;
        luch.SetPosition(0, nachalo);
        luch.SetPosition(1, konets);
    }

    private void NachatRisovanie(InputAction.CallbackContext context)
    {
        if (SostoyanieMenyu.AnyMenuOpen) return;
        risuem = true;
    }
    private void ZakonchitRisovanie(InputAction.CallbackContext context) { risuem = false; }

    private void SozdatYacheyku(int x, int z, Vector3 tochka)
    {
        Vector2Int klyuch = new Vector2Int(x, z);

        if (yacheyki.ContainsKey(klyuch))
        {
            if (yacheyki[klyuch] != null) return;
            yacheyki.Remove(klyuch);
        }

        Vector3 tsentr = new Vector3((x + 0.5f) * razmerYacheyki, tochka.y, (z + 0.5f) * razmerYacheyki);

        GameObject gazon = Instantiate(VyborInstrumenta.TekushiyPrefab, tsentr, Quaternion.identity, kontejnerGazonov);
        gazon.name = "Gazon_" + x + "_" + z;

        GazonTile tile = gazon.GetComponent<GazonTile>();
        if (tile != null)
        {
            tile.dlina = razmerYacheyki;
            tile.shirina = razmerYacheyki;
            tile.maskaTerreina = maskaTerreina;
        }

        yacheyki.Add(klyuch, gazon);
    }

    private void PokazatPrizrak(Vector3 pozitsiya)
    {
        if (prefabPrizraka != null)
            prizrak.Pokazat(prefabPrizraka, pozitsiya, 0.01f, new Vector3(razmerYacheyki, 1f, razmerYacheyki));
        else
            prizrak.Pokazat(null, pozitsiya, 0.01f); // Quad-фабрика
    }

    // Lightweight preview без префаба: плоский Quad с материалом призрака.
    private GameObject SozdatKvadrat()
    {
        GameObject kvadrat = GameObject.CreatePrimitive(PrimitiveType.Quad);
        kvadrat.name = "GazonPrizrak (Quad)";

        Collider col = kvadrat.GetComponent<Collider>();
        if (col != null) Destroy(col);

        kvadrat.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        kvadrat.transform.localScale = new Vector3(razmerYacheyki, razmerYacheyki, 1f);
        return kvadrat;
    }

    private void UstanovitTsvetLucha(Color tsvet)
    {
        if (materialLuchaKopiya == null) return;
        if (materialLuchaKopiya.HasProperty("_BaseColor")) materialLuchaKopiya.SetColor("_BaseColor", tsvet);
        else if (materialLuchaKopiya.HasProperty("_Color")) materialLuchaKopiya.SetColor("_Color", tsvet);
    }
}