using UnityEngine;
using UnityEngine.InputSystem;

// По нажатию кнопки на контроллере (Y слева или A справа) переключает
// вкладку/слот в указанном MenuVkladki на следующий по кругу.
public class PereklyuchenieKnopkoy : MonoBehaviour
{
    [Header("Меню, вкладки которого переключаем")]
    public MenuVkladki menu;

    [Header("Действие переключения вкладки")]
    [SerializeField] private InputActionReference cycleTabRef;

    private System.IDisposable podpiskaVvoda;

    void OnEnable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = VrInputRouter.Instance.Subscribe(this, cycleTabRef, "Переключение вкладки меню кнопкой", NazhatieKnopki);
    }

    void OnDisable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = null;
    }

    private void NazhatieKnopki(InputAction.CallbackContext context)
    {
        if (menu != null)
        {
            menu.SleduyuschayaVkladka();
        }
    }
}