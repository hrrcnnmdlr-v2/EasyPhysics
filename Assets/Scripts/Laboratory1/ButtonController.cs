using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class ButtonController : MonoBehaviour
{
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable;
    private Laboratory1 lab;
    private bool isPressed = false;

    void Start()
    {
        // Отримати компонент для взаємодії
        interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnPressed);
        }
        else 
        {
            Debug.LogError("[Button] Не знайдено XRBaseInteractable компонент");
        }

        // Знайти лабораторію
        lab = FindObjectOfType<Laboratory1>();
        if (lab == null)
        {
            Debug.LogError("[Button] Не знайдено Laboratory1 об'єкт");
        }
    }

    private void OnPressed(SelectEnterEventArgs args)
    {
        if (!isPressed)
        {
            isPressed = true;
            Debug.Log("[Button] Кнопку натиснуто");
            
            if (lab != null)
            {
                lab.StartExperiment();
            }
            else
            {
                Debug.LogError("[Button] Не можу запустити експеримент - відсутній Laboratory1");
            }
        }
    }

    public void Reset()
    {
        isPressed = false;
        Debug.Log("[Button] Кнопку скинуто");
    }
}