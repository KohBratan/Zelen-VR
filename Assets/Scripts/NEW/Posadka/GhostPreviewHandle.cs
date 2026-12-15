using System;
using UnityEngine;

// Единый жизненный цикл preview-призрака инструментов посадки:
// - смена исходного prefab освобождает старый preview и создаёт новый;
// - отключение инструмента скрывает preview (Skryt), смена инструмента —
//   освобождает его (Osvobodit);
// - коллайдеры preview отключены, луч его не блокирует;
// - материал исходного prefab-ассета не меняется (назначается общий
//   материал призрака, новые материалы не создаются);
// - UniversalSekciya помечается etoPrizrak, чтобы не строить растения.
//
// Ограничение: отключение коллайдеров происходит после Instantiate,
// поэтому Awake/OnEnable компонентов префаба уже выполнился — это сохраняет
// прежнее поведение инструментов и учитывается отдельно.
public sealed class GhostPreviewHandle
{
    private readonly Material materialPrizraka;
    private readonly bool cherezSvoyMaterial; // r.material вместо массива sharedMaterials
    private readonly bool pometchatSekciyuPrizrakom;
    private readonly Func<GameObject> kastomnoeSozdanie;

    private GameObject prizrak;
    private GameObject istochnik;

    // kastomnoeSozdanie — необязательная фабрика lightweight preview
    // (например, Quad для газона), используется при prefab == null.
    public GhostPreviewHandle(Material materialPrizraka, bool cherezSvoyMaterial = false, bool pometchatSekciyuPrizrakom = false, Func<GameObject> kastomnoeSozdanie = null)
    {
        this.materialPrizraka = materialPrizraka;
        this.cherezSvoyMaterial = cherezSvoyMaterial;
        this.pometchatSekciyuPrizrakom = pometchatSekciyuPrizrakom;
        this.kastomnoeSozdanie = kastomnoeSozdanie;
    }

    public GameObject Tekushiy { get { return prizrak; } }
    public GameObject Istochnik { get { return istochnik; } }

    // Показать призрак в позиции. При смене prefab старый освобождается.
    public void Pokazat(GameObject prefab, Vector3 pozitsiya, float podnyatie = 0f, Vector3? masshtab = null)
    {
        if (prefab != null)
        {
            if (istochnik != prefab)
            {
                Osvobodit();
                Sozdat(prefab);
            }
        }
        else if (prizrak == null && kastomnoeSozdanie != null)
        {
            prizrak = kastomnoeSozdanie();
            Podgotovit(prizrak);
        }
        if (prizrak == null) return;
        prizrak.SetActive(true);
        prizrak.transform.position = pozitsiya + Vector3.up * podnyatie;
        if (masshtab.HasValue) prizrak.transform.localScale = masshtab.Value;
    }

    public void Skryt()
    {
        if (prizrak != null) prizrak.SetActive(false);
    }

    public void Osvobodit()
    {
        if (prizrak != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(prizrak);
            else UnityEngine.Object.DestroyImmediate(prizrak);
        }
        prizrak = null;
        istochnik = null;
    }

    private void Sozdat(GameObject prefab)
    {
        istochnik = prefab;
        prizrak = UnityEngine.Object.Instantiate(prefab);
        prizrak.name = prefab.name + " (prizrak)";
        Podgotovit(prizrak);
    }

    private void Podgotovit(GameObject obj)
    {
        if (obj == null) return;

        if (pometchatSekciyuPrizrakom)
        {
            UniversalSekciya sek = obj.GetComponent<UniversalSekciya>();
            if (sek != null) sek.etoPrizrak = true;
        }

        Collider[] kollajdery = obj.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < kollajdery.Length; i++) kollajdery[i].enabled = false;

        if (materialPrizraka != null)
        {
            Renderer[] otrisovshiki = obj.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < otrisovshiki.Length; i++)
            {
                if (cherezSvoyMaterial)
                {
                    otrisovshiki[i].material = materialPrizraka;
                }
                else
                {
                    Material[] novyeMaterialy = new Material[otrisovshiki[i].sharedMaterials.Length];
                    for (int j = 0; j < novyeMaterialy.Length; j++) novyeMaterialy[j] = materialPrizraka;
                    otrisovshiki[i].sharedMaterials = novyeMaterialy;
                }
            }
        }
    }
}
