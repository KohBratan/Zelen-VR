using UnityEngine;
using UnityEngine.UI;

// Îäèí âàðèàíò çàìåíû: èìÿ, ïðåôàá ðàñòåíèÿ, êàðòèíêà äëÿ êíîïêè.
[System.Serializable]
public class VariantZameny
{
    public string imya;
    public GameObject prefabNasazhdeniya;
    public Sprite kartinka;
}

// Ãðóïïà âàðèàíòîâ äëÿ îäíîé êàòåãîðèè ("Äåðåâüÿ", "Êóñòû", "Öâåòû"...).
[System.Serializable]
public class KategoriyaZameny
{
    [Tooltip("Äîëæíî òî÷íî ñîâïàäàòü ñ Nasazhdenie.kategoriya")]
    public string kategoriya;
    [Tooltip("0 = êîëè÷åñòâî êîëîíîê áåð¸òñÿ èç GridLayoutGroup")]
    public int kolonok = 0;
    public VariantZameny[] varianty;
}

// Ïðåôàá êíîïêè âàðèàíòà. Íàâèãàòîð ñàì ñîçäà¸ò êîïèè,
// çàïîëíÿåò êàðòèíêó/ïîäïèñü è ïîäïèñûâàåòñÿ íà êëèê.
public class KnopkaZamenyVida : MonoBehaviour
{
    [Header("Êàðòèíêà âèäà (åñëè ïóñòî — âîçüì¸òñÿ Image íà ýòîì îáúåêòå)")]
    public Image kartinka;

    [Header("Ïîäïèñü èìåíè, íåîáÿçàòåëüíî")]
    public Text podpis;

    [Header("Ìåòêà 'òåêóùèé âèä' (ãàëî÷êà/ðàìêà), íåîáÿçàòåëüíî")]
    public GameObject metkaVybrano;

    private Button knopka;
    public Button Knopka
    {
        get
        {
            if (knopka == null) knopka = GetComponent<Button>();
            return knopka;
        }
    }

    public void Nastroit(VariantZameny variant, bool etoTekushiy)
    {
        if (kartinka == null) kartinka = GetComponent<Image>();
        if (kartinka != null && variant.kartinka != null) kartinka.sprite = variant.kartinka;
        if (podpis != null) podpis.text = variant.imya;
        gameObject.name = "KnopkaZameny_" + variant.imya;
        UstanovitMetku(etoTekushiy);
    }

    public void UstanovitMetku(bool vklyucheno)
    {
        if (metkaVybrano != null) metkaVybrano.SetActive(vklyucheno);
    }

    public void Nazhat()
    {
        if (Knopka != null && Knopka.isActiveAndEnabled && Knopka.IsInteractable()) Knopka.onClick.Invoke();
    }
}