using System.Collections.Generic;
using UnityEngine;

// Явный состав секции: выбранные prefab-ы, плотность и seed генерации.
// Копируется в конкретную секцию при создании, чтобы она не зависела
// от изменяемых глобальных списков VyborSekcii на протяжении жизни.
[System.Serializable]
public class SectionComposition
{
    public List<GameObject> derevya = new List<GameObject>();
    public List<GameObject> kusty = new List<GameObject>();

    // Плотность (0 - пусто, 0.5 - стандарт, 1 - густо)
    public float plotnost = 0.5f;

    // Seed воспроизводимой генерации. 0 = назначить случайный при создании.
    public int seed;

    public bool Pustoy
    {
        get { return derevya.Count == 0 && kusty.Count == 0; }
    }

    // Глубокая копия списков (ссылки на prefab-ы разделяются, это ассеты).
    public SectionComposition Kopia()
    {
        return new SectionComposition
        {
            derevya = new List<GameObject>(derevya),
            kusty = new List<GameObject>(kusty),
            plotnost = plotnost,
            seed = seed
        };
    }

    // Снимок текущего глобального выбора (fallback для старых сценариев).
    public static SectionComposition IzVyboraSekcii()
    {
        return new SectionComposition
        {
            derevya = new List<GameObject>(VyborSekcii.Derevya),
            kusty = new List<GameObject>(VyborSekcii.Kusty),
            plotnost = VyborSekcii.Plotnost,
            seed = 0
        };
    }

    // Гарантирует ненулевой воспроизводимый seed у экземпляра.
    public void ObespechitSeed()
    {
        if (seed == 0) seed = Random.Range(1, int.MaxValue);
    }
}
