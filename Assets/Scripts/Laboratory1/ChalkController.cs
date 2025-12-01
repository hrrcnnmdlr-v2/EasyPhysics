using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class ChalkController : MonoBehaviour
{
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private bool isGrabbed;

    [SerializeField] private LayerMask collisionMask; // Маска шарів з якими крейда має колізію

    private void Awake()
    {
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        
        // Налаштування Rigidbody
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        // Налаштування XR Grab Interactable для роботи з Ray Interactor
        grabInteractable.movementType = UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable.MovementType.Kinematic;
        grabInteractable.trackPosition = true;
        grabInteractable.trackRotation = true;
        grabInteractable.throwOnDetach = true;
        grabInteractable.throwSmoothingDuration = 0.05f;
        grabInteractable.throwSmoothingCurve = AnimationCurve.Linear(0, 1, 1, 1);
    }

    private void OnEnable()
    {
        grabInteractable.selectEntered.AddListener(OnGrabbed);
        grabInteractable.selectExited.AddListener(OnReleased);
    }

    private void OnDisable()
    {
        grabInteractable.selectEntered.RemoveListener(OnGrabbed);
        grabInteractable.selectExited.RemoveListener(OnReleased);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        isGrabbed = true;
        Debug.Log($"[Chalk] Взяли крейду: {gameObject.name}");
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        isGrabbed = false;
        Debug.Log($"[Chalk] Відпустили крейду: {gameObject.name}");
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[Chalk] Тригер з об'єктом: {other.gameObject.name}, крейда в руках: {isGrabbed}");
        
        // Перевіряємо чи крейда в руках і чи це прочерк
        if (!isGrabbed) return;
        
        if (other.gameObject.name.StartsWith("Dash"))
        {
            Debug.Log($"[Chalk] Вибрано відмітку: {other.gameObject.name}");
            Laboratory1.Instance.OnMaskSelected(other.gameObject);
        }
    }
}