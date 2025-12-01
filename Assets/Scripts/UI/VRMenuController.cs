using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;
using TMPro;
using Unity.XR.CoreUtils;

public class VRMenuController : MonoBehaviour
{
    [Header("Menu References")]
    [SerializeField] private GameObject menuCanvas;        // Головний XR Canvas
    [SerializeField] private GameObject mainMenuContent;   // Панель головного меню
    [SerializeField] private GameObject labSelectContent;  // Панель вибору лабораторних
    [SerializeField] private GameObject settingsContent;   // Панель налаштувань
    [SerializeField] private GameObject aboutContent;      // Панель "Про нас"

    [Header("Tab References")]
    [SerializeField] private GameObject mainMenuTab;       // Вкладка головного меню
    [SerializeField] private GameObject labSelectTab;      // Вкладка вибору лабораторних
    [SerializeField] private GameObject settingsTab;       // Вкладка налаштувань
    [SerializeField] private GameObject aboutTab;          // Вкладка "Про нас"

    [Header("Input Settings")]
    [SerializeField] private InputActionReference menuAction; // Посилання на дію меню в Input System

    [Header("Menu Position")]
    [SerializeField] private float menuDistance = 2f;      // Відстань від гравця
    [SerializeField] private float menuHeight = 1.6f;      // Висота відносно підлоги
    [SerializeField] private Vector3 menuRotation = new Vector3(0, 15, 0); // Кут повороту меню

    private bool isMenuVisible = false;
    private GameObject currentContent;
    private GameObject currentTab;

    private void Awake()
    {
        // Приховуємо меню при старті
        if (menuCanvas != null)
            menuCanvas.SetActive(false);

        // Ховаємо всі панелі контенту, крім головного меню
        HideAllContent();
        if (mainMenuContent != null)
            mainMenuContent.SetActive(true);
        currentContent = mainMenuContent;

        // Активуємо вкладку головного меню
        if (mainMenuTab != null)
            SetActiveTab(mainMenuTab);
    }

    private void OnEnable()
    {
        if (menuAction != null)
        {
            menuAction.action.performed += OnMenuButtonPressed;
            menuAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (menuAction != null)
        {
            menuAction.action.performed -= OnMenuButtonPressed;
            menuAction.action.Disable();
        }
    }

    private void OnMenuButtonPressed(InputAction.CallbackContext context)
    {
        ToggleMenu();
    }

    public void ToggleMenu()
    {
        isMenuVisible = !isMenuVisible;
        
        if (isMenuVisible)
            ShowMenu();
        else
            HideMenu();
    }

    private void ShowMenu()
    {
        if (menuCanvas != null)
        {
            menuCanvas.SetActive(true);
            PositionMenuInFrontOfPlayer();
        }
    }

    private void HideMenu()
    {
        if (menuCanvas != null)
            menuCanvas.SetActive(false);
    }

    private void PositionMenuInFrontOfPlayer()
    {
        var xrOrigin = FindObjectOfType<XROrigin>();
        if (xrOrigin != null && xrOrigin.Camera != null)
        {
            Vector3 headPosition = xrOrigin.Camera.transform.position;
            Vector3 forward = xrOrigin.Camera.transform.forward;
            forward.y = 0; // Прибираємо вертикальний компонент
            forward.Normalize();

            // Встановлюємо позицію меню
            Vector3 menuPosition = headPosition + forward * menuDistance;
            menuPosition.y = menuHeight;
            menuCanvas.transform.position = menuPosition;

            // Повертаємо меню до гравця
            menuCanvas.transform.LookAt(new Vector3(headPosition.x, menuHeight, headPosition.z));
            menuCanvas.transform.Rotate(menuRotation); // Додатковий поворот для кращого вигляду
        }
    }

    private void HideAllContent()
    {
        if (mainMenuContent != null) mainMenuContent.SetActive(false);
        if (labSelectContent != null) labSelectContent.SetActive(false);
        if (settingsContent != null) settingsContent.SetActive(false);
        if (aboutContent != null) aboutContent.SetActive(false);
    }

    public void ShowMainMenu()
    {
        HideAllContent();
        if (mainMenuContent != null)
        {
            mainMenuContent.SetActive(true);
            currentContent = mainMenuContent;
        }
        SetActiveTab(mainMenuTab);
    }

    public void ShowLabSelect()
    {
        HideAllContent();
        if (labSelectContent != null)
        {
            labSelectContent.SetActive(true);
            currentContent = labSelectContent;
        }
        SetActiveTab(labSelectTab);
    }

    public void ShowSettings()
    {
        HideAllContent();
        if (settingsContent != null)
        {
            settingsContent.SetActive(true);
            currentContent = settingsContent;
        }
        SetActiveTab(settingsTab);
    }

    public void ShowAbout()
    {
        HideAllContent();
        if (aboutContent != null)
        {
            aboutContent.SetActive(true);
            currentContent = aboutContent;
        }
        SetActiveTab(aboutTab);
    }

    private void SetActiveTab(GameObject tab)
    {
        // Тут можна додати візуальне виділення активної вкладки
        currentTab = tab;
    }
}