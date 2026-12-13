using UnityEngine;
using UnityEngine.InputSystem;

public class ToggleInstrukcii : MonoBehaviour
{
    [Header("Сама панель инструкции (Canvas)")]
    public InstrukciyaPanel panel;

    [Header("Действие для кнопки 'Меню' (Button)")]
    [SerializeField] private InputActionReference toggleHelpRef;

    private System.IDisposable podpiskaVvoda;

    void OnEnable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = VrInputRouter.Instance.Subscribe(this, toggleHelpRef, "Открытие/закрытие панели инструкции", Nazhatie);
    }

    void OnDisable()
    {
        podpiskaVvoda?.Dispose();
        podpiskaVvoda = null;
    }

    private void Nazhatie(InputAction.CallbackContext context)
    {
        if (panel == null) return;

        // Если панель выключена - включаем и ставим перед игроком
        if (!panel.gameObject.activeSelf)
        {
            panel.gameObject.SetActive(true);
            panel.PostavitPeredIgrokom();
        }
        // Если включена - просто выключаем
        else
        {
            panel.gameObject.SetActive(false);
        }
    }
}