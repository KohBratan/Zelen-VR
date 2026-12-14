using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class PosadkaDereva : MonoBehaviour
{
    [Header("Откуда идёт луч (если пусто - сам этот объект)")]
    public Transform tochkaStarta;

    [Header("Слой террейна")]
    public LayerMask maskaTerreina;

    [Header("Длина луча")]
    public float dlinaLucha = 30f;

    [Header("Материалы")]
    public Material materialLucha;
    public Material materialPrizraka;

    [Header("Цвета луча")]
    public Color tsvetPopal = Color.green;
    public Color tsvetNePopal = Color.red;

    [Header("Куда складывать объекты ВНЕ секций")]
    public Transform kontejnerDerevev;

    [Header("Работать, пока меню открыто")]
    public bool rabotatPriOtkrytomMenyu = true;

    [Header("Радиусы проверки препятствий")]
    public float radiusProverkiDerevya = 2.5f;
    public float radiusProverkiKusty = 0.5f;
    public float radiusProverkiKlumby = 0.5f;

    [Header("Действие посадки (триггер)")]
    [SerializeField] private InputActionReference placeToolRef;

    private LineRenderer luch;
    private Material materialLuchaKopiya;
    private System.IDisposable podpiskaTriggera;

    private GhostPreviewHandle prizrak;

    private bool luchAktiven = false;
    private bool popalNaTerrein = false;
    private bool mestoSvobodno = false;
    private Vector3 tochkaPopadaniya;

    private UniversalSekciya tekushayaSekciya = null; // Запоминаем секцию
    private KlumbaTile tekushayaKlumba = null;

    void Awake()
    {
        luch = GetComponent<LineRenderer>();
        luch.positionCount = 2;
        luch.useWorldSpace = true;
        luch.startWidth = 0.01f;
        luch.endWidth = 0.01f;
        luch.enabled = false;

        if (materialLucha != null) luch.material = materialLucha;
        else { Shader shader = Shader.Find("Universal Render Pipeline/Unlit"); if (shader != null) luch.material = new Material(shader); }
        materialLuchaKopiya = luch.material;
        prizrak = new GhostPreviewHandle(materialPrizraka);
    }

    void OnEnable()
    {
        podpiskaTriggera?.Dispose();
        podpiskaTriggera = VrInputRouter.Instance.Subscribe(this, placeToolRef, "Посадка дерева/куста/клумбы", NazhatieTriggera);
    }

    void OnDisable()
    {
        podpiskaTriggera?.Dispose();
        podpiskaTriggera = null;
        if (luch != null) luch.enabled = false;
        prizrak.Skryt();
    }

    void OnDestroy()
    {
        prizrak?.Osvobodit();
    }

    void LateUpdate()
    {
        GameObject prefab = VyborInstrumenta.TekushiyPrefab;

        bool etoGazon = prefab != null && prefab.GetComponent<GazonTile>() != null;
        Nasazhdenie nas = prefab != null ? prefab.GetComponent<Nasazhdenie>() : null;
        bool etoCvetok = nas != null && nas.KategoriyaTip == PlantCategory.Flower;
        bool etoSekciya = prefab != null && prefab.GetComponent<UniversalSekciya>() != null;

        bool menyuMeshaet = SostoyanieMenyu.AnyMenuOpen && !rabotatPriOtkrytomMenyu;

        luchAktiven = (prefab != null) && !menyuMeshaet && !etoGazon && !etoCvetok && !etoSekciya;
        popalNaTerrein = false;
        mestoSvobodno = false;
        tekushayaSekciya = null;

        if (!luchAktiven)
        {
            luch.enabled = false;
            prizrak.Skryt();
            return;
        }

        float radius = radiusProverkiKusty;
        PlantCategory kategoriyaStavim = PlantCategory.Unknown;

        if (nas != null)
        {
            kategoriyaStavim = nas.KategoriyaTip;
            if (kategoriyaStavim == PlantCategory.Tree) radius = radiusProverkiDerevya;
            else if (kategoriyaStavim == PlantCategory.FlowerBed) radius = radiusProverkiKlumby;
        }

        Transform start = tochkaStarta != null ? tochkaStarta : transform;
        Vector3 nachalo = start.position, napravlenie = start.forward;
        Vector3 konets = nachalo + napravlenie * dlinaLucha;

        tekushayaKlumba = null;

        if (TerrainSurfaceResolver.PervoyePopadanie(nachalo, napravlenie, dlinaLucha, out RaycastHit popadanie))
        {
            if (TerrainSurfaceResolver.EtoDerevoIliKust(popadanie.collider))
            {
                popalNaTerrein = false;
            }
            else
            {
                tekushayaKlumba = popadanie.collider.GetComponentInParent<KlumbaTile>();
                tekushayaSekciya = popadanie.collider.GetComponentInParent<UniversalSekciya>();
                GazonTile gazon = popadanie.collider.GetComponentInParent<GazonTile>();

                if (tekushayaKlumba != null || tekushayaSekciya != null || gazon != null || ((1 << popadanie.collider.gameObject.layer) & maskaTerreina) != 0)
                {
                    popalNaTerrein = true;
                    tochkaPopadaniya = popadanie.point;
                    konets = popadanie.point;

                    if (tekushayaSekciya != null || gazon != null || tekushayaKlumba != null)
                    {
                        if (TerrainSurfaceResolver.NaytiZemlyuPodTochkoy(popadanie.point, 2f, 10f, out Vector3 tochkaZemli))
                        {
                            tochkaPopadaniya = tochkaZemli;
                            konets = tochkaPopadaniya;
                        }
                    }

                    if (tekushayaKlumba != null && PlantCategoryConverter.EtoDerevoIliKust(kategoriyaStavim))
                    {
                        if (!PlacementValidator.TochkaVnutriKlumby(tekushayaKlumba, tochkaPopadaniya, 0.13f))
                            popalNaTerrein = false;
                    }

                    if (popalNaTerrein)
                    {
                        mestoSvobodno = PlacementValidator.MestoSvobodno(tochkaPopadaniya, radius, tekushayaKlumba);

                        // Клумбу нельзя ставить на другую клумбу (или внахлёст на неё)
                        if (mestoSvobodno && kategoriyaStavim == PlantCategory.FlowerBed)
                        {
                            if (tekushayaKlumba != null) mestoSvobodno = false;
                            else mestoSvobodno = PlacementValidator.KlumbaNePeresekaetsya(tochkaPopadaniya, prefab.GetComponent<KlumbaTile>());
                        }

                        if (mestoSvobodno) prizrak.Pokazat(prefab, tochkaPopadaniya);
                        else prizrak.Skryt();
                    }
                    else prizrak.Skryt();
                }
                else popalNaTerrein = false;
            }
        }

        if (!popalNaTerrein) prizrak.Skryt();

        luch.enabled = true;
        luch.SetPosition(0, nachalo);
        luch.SetPosition(1, konets);
        UstanovitTsvetLucha(popalNaTerrein && mestoSvobodno ? tsvetPopal : tsvetNePopal);
    }

    private void NazhatieTriggera(InputAction.CallbackContext context)
    {
        if (!luchAktiven || !popalNaTerrein || !mestoSvobodno) return;

        GameObject prefab = VyborInstrumenta.TekushiyPrefab;
        if (prefab == null) return;

        GameObject novoe = Instantiate(prefab, tochkaPopadaniya, Quaternion.identity, kontejnerDerevev);
        Nasazhdenie nasazhdenie = novoe.GetComponent<Nasazhdenie>();

        if (nasazhdenie != null)
        {
            nasazhdenie.sourcePrefab = prefab;

            // Если навели на секцию и сажаем дерево/куст - делаем их частью секции
            if (tekushayaSekciya != null && PlantCategoryConverter.EtoDerevoIliKust(nasazhdenie.KategoriyaTip))
            {
                tekushayaSekciya.DobavitRastenie(novoe);
            }
            // Если навели на клумбу - растение становится частью клумбы
            // и перетаскивается вместе с ней.
            else if (tekushayaKlumba != null && PlantCategoryConverter.EtoRastenieDlyaKlumby(nasazhdenie.KategoriyaTip))
            {
                tekushayaKlumba.DobavitRastenie(novoe);
            }
        }
    }

    private void UstanovitTsvetLucha(Color tsvet)
    {
        if (materialLuchaKopiya == null) return;
        if (materialLuchaKopiya.HasProperty("_BaseColor")) materialLuchaKopiya.SetColor("_BaseColor", tsvet);
        else if (materialLuchaKopiya.HasProperty("_Color")) materialLuchaKopiya.SetColor("_Color", tsvet);
    }
}