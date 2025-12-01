using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Attach to the Start button GameObject (with XRSimpleInteractable). On select, it calls the Laboratory2Manager.StartExperiment.
/// Also optionally disables the button until ResetExperiment is called.
/// </summary>
[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable))]
public class StartButtonController2 : MonoBehaviour
{
    public Laboratory2Manager labManager;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable interactable;

    private void Awake()
    {
        interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        if (interactable != null)
        {
            interactable.selectEntered.AddListener(OnPressed);
            Debug.Log("[StartButton2] Awake(): interactable found and listener added.");
        }
    }

    private void OnDestroy()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveListener(OnPressed);
    }

    private void OnPressed(SelectEnterEventArgs args)
    {
        Debug.Log("[StartButton2] OnPressed(): button pressed by " + (args.interactorObject != null ? args.interactorObject.ToString() : "unknown"));
        if (labManager == null)
        {
            Debug.LogWarning("[StartButton2] labManager not assigned.");
        }
        else
        {
            labManager.StartExperiment();
            Debug.Log("[StartButton2] Called labManager.StartExperiment().");
        }

        // Optionally disable interaction to prevent multiple starts
        if (interactable != null)
        {
            interactable.enabled = false;
            Debug.Log("[StartButton2] interactable disabled to prevent multiple starts.");
        }
    }

    // Call this to re-enable the start button (e.g. after Reset)
    public void EnableButton()
    {
        if (interactable != null)
        {
            interactable.enabled = true;
            Debug.Log("[StartButton2] EnableButton(): interactable re-enabled.");
        }
    }
}
