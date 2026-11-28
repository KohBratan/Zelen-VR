using UnityEngine;
using UnityEngine.UI;

public class KnopkaPredmeta : MonoBehaviour
{
    public enum TipKnopki { Predmet, Cikl, Deystvie }

    [Header("Ссылки на элементы внутри префаба")]
    public Button knopka;
    public Image ikonka;
    public Text nazvanie;
    [Tooltip("Подпись значения для кнопок-циклов (малый/средний/большой и т.п.)")]
    public Text znachenie;
    [Tooltip("Зелёная галочка-стрелка 'выбрано'")]
    public GameObject metkaVybrano;

    [HideInInspector] public TipKnopki tip;
    [HideInInspector] public GameObject prefabPredmeta;

    public void NastroitPredmet(GameObject prefab, Sprite sprIkonki, string imya)
    {
        tip = TipKnopki.Predmet;
        prefabPredmeta = prefab;
        NastroitObshee(sprIkonki, imya);
        if (znachenie != null) znachenie.gameObject.SetActive(false);
        UstanovitMetku(false);
    }

    public void NastroitCikl(Sprite sprIkonki, string imya)
    {
        tip = TipKnopki.Cikl;
        prefabPredmeta = null;
        NastroitObshee(sprIkonki, imya);
        if (znachenie != null) znachenie.gameObject.SetActive(true);
        UstanovitMetku(false);
    }

    public void NastroitDeystvie(Sprite sprIkonki, string imya)
    {
        tip = TipKnopki.Deystvie;
        prefabPredmeta = null;
        NastroitObshee(sprIkonki, imya);
        if (znachenie != null) znachenie.gameObject.SetActive(false);
        UstanovitMetku(false);
    }

    private void NastroitObshee(Sprite sprIkonki, string imya)
    {
        gameObject.name = "Knopka_" + imya;

        if (ikonka != null)
        {
            ikonka.sprite = sprIkonki;
            ikonka.gameObject.SetActive(sprIkonki != null);
        }
        if (nazvanie != null) nazvanie.text = imya;

        if (knopka != null)
        {
            knopka.onClick.RemoveAllListeners();
            knopka.interactable = true;
            // Навигацией управляет наш скрипт, встроенную навигацию EventSystem глушим
            knopka.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }

    public void UstanovitMetku(bool vklyuchit)
    {
        if (metkaVybrano != null && metkaVybrano.activeSelf != vklyuchit)
            metkaVybrano.SetActive(vklyuchit);
    }

    // Динамическая смена иконки (у кнопок-циклов своя картинка на каждый уровень)
    public void UstanovitIkonku(Sprite sprIkonki)
    {
        if (ikonka == null) return;
        ikonka.sprite = sprIkonki;
        ikonka.gameObject.SetActive(sprIkonki != null);
    }

    public void UstanovitZnachenie(string tekst)
    {
        if (znachenie != null) znachenie.text = tekst;
    }
}