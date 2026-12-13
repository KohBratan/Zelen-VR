using UnityEngine;
using UnityEngine.InputSystem;

// Открывает/закрывает панель UI по нажатию кнопки на контроллере.
// ВАЖНО: вешать этот скрипт нужно на отдельный объект, который сам
// никогда не выключается (например, ToolsMenuManager или InventoryManager),
// а не на саму панель — иначе скрипт перестанет слышать нажатия кнопки,
// когда панель скрыта.
public class PanelPereklyuchatel : MonoBehaviour
{
    [Header("Панель, которую нужно показывать/прятать")]
    public GameObject panel;

    [Header("Действие открытия/закрытия панели")]
    [SerializeField] private InputActionReference togglePanelRef;

    private System.IDisposable podpiskaVvoda;
    private bool panelOtkryta = false;

    void Start()
    {
        panelOtkryta = false;
        if (panel != null)
        {
            panel.SetActive(panelOtkryta);
        }
    }

    void OnEnable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = VrInputRouter.Instance.Subscribe(this, togglePanelRef, "Открытие/закрытие панели меню", NazhatieKnopki);
    }

    void OnDisable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = null;
    }

    private void NazhatieKnopki(InputAction.CallbackContext context)
    {
        Debug.Log("PanelPereklyuchatel: нажатие кнопки '" + context.action.name + "' сработало!");
        panelOtkryta = !panelOtkryta;
        if (panel != null)
        {
            panel.SetActive(panelOtkryta);
        }
    }
    public void Zakryt()
    {
        if (panelOtkryta)
        {
            panelOtkryta = false;
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }
    }

    public void Otkryt()
    {
        if (!panelOtkryta)
        {
            panelOtkryta = true;
            if (panel != null)
            {
                panel.SetActive(true);
            }
        }
    }
}