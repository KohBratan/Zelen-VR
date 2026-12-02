using UnityEngine;
using UnityEngine.UI;

// Один вариант замены: имя, префаб растения, картинка для кнопки.
[System.Serializable]
public class VkladkaTerreynaRazmeraVariantZameny
{
    public string imya;
    public GameObject prefabNasazhdeniya;
    public Sprite kartinka;
}

// Группа вариантов для одной категории ("Деревья", "Кусты", "Цветы"...).
[System.Serializable]
public class VkladkaTerreynaRazmeraKategoriyaZameny
{
    [Tooltip("Должно точно совпадать с Nasazhdenie.kategoriya")]
    public string kategoriya;
    [Tooltip("0 = количество колонок берётся из GridLayoutGroup")]
    public int kolonok = 0;
    public VkladkaTerreynaRazmeraVariantZameny[] varianty;
}

// Префаб кнопки варианта. Навигатор сам создаёт копии,
// заполняет картинку/подпись и подписывается на клик.
public class VkladkaTerreynaRazmera : MonoBehaviour
{
    [Header("Картинка вида (если пусто — возьмётся Image на этом объекте)")]
    public Image kartinka;

    [Header("Подпись имени, необязательно")]
    public Text podpis;

    [Header("Метка 'текущий вид' (галочка/рамка), необязательно")]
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

    public void Nastroit(VkladkaTerreynaRazmeraVariantZameny variant, bool etoTekushiy)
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
        if (Knopka != null && Knopka.interactable) Knopka.onClick.Invoke();
    }
}