using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.Events;

[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable))]
public class StartButtonController : MonoBehaviour
{
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable interactable;
    
    [SerializeField]
    private UnityEvent onButtonPressed;

    private void Awake()
    {
        interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(OnButtonPressed);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnButtonPressed);
    }

    private void OnButtonPressed(SelectEnterEventArgs args)
    {
        Debug.Log("[Button] Натиснуто кнопку старту");
        
        // Викликати StartExperiment у Laboratory1
        Laboratory1.Instance.StartExperiment();
        
        // Викликати додаткові події якщо потрібно
        onButtonPressed?.Invoke();
        
        Debug.Log("[Button] Експеримент запущено");
    }
}