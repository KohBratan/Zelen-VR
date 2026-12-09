using UnityEngine;

// Снимает выбор с текущего объекта-насаждения, когда открывается любое меню
// (инвентарь или меню инструментов).
// Вешать на постоянно активный объект (например, ToolsMenuManager).
public class SbrosVyboraPriMenyu : MonoBehaviour
{
    [Header("Инвентарь (тот же компонент, что назначен в DzhoystikNavigatsiyaInventarya)")]
    public InventarDeystviy inventar;

    [Header("Заодно убирать инструмент из руки (TekushiyPrefab = null)")]
    public bool sbrositInstrumentTozhe = false;

    void OnEnable()
    {
        SostoyanieMenyu.MenyuOtkrylos += SbrositVybor;
    }

    void OnDisable()
    {
        SostoyanieMenyu.MenyuOtkrylos -= SbrositVybor;
    }

    private void SbrositVybor()
    {
        if (inventar != null)
        {
            inventar.ZakonchitRezhimy();
            inventar.UstanovitTekushiyObyekt(null);
        }

        if (sbrositInstrumentTozhe)
        {
            VyborInstrumenta.TekushiyPrefab = null;
        }
    }
}