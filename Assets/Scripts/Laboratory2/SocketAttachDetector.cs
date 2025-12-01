using UnityEngine;

/// <summary>
/// Detect when the rope (or its end) is placed into the socket.
/// When detected, notifies the Laboratory2Manager so it can reveal the Start button.
/// Attach to the socket collider (Is Trigger = true).
/// </summary>
public class SocketAttachDetector : MonoBehaviour
{
    [Tooltip("Reference to the Laboratory2Manager to notify when socket attachment happens.")]
    public Laboratory2Manager laboratoryManager;

    [Tooltip("Optional: specific GameObject expected to be placed into the socket (e.g. rope end). If left null, attachTag will be used.")]
    public GameObject expectedAttachObject;

    [Tooltip("Optional: tag of the attachable object (used if expectedAttachObject is null)")]
    public string attachTag = "RopeEnd";

    private bool attached = false;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
        Debug.Log("[SocketAttachDetector] Reset(): collider set to trigger (if present)");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (attached)
        {
            Debug.Log("[SocketAttachDetector] OnTriggerEnter: already attached, ignoring further triggers.");
            return;
        }

        if (other == null) return;

        bool match = false;
        if (expectedAttachObject != null)
        {
            match = (other.gameObject == expectedAttachObject);
        }
        else if (!string.IsNullOrEmpty(attachTag))
        {
            match = other.gameObject.CompareTag(attachTag);
        }

        if (!match)
        {
            Debug.Log("[SocketAttachDetector] OnTriggerEnter: object does not match expected attachable (" + other.gameObject.name + ")");
            return;
        }

        attached = true;
        Debug.Log("[SocketAttachDetector] OnTriggerEnter: attach detected for " + other.gameObject.name);

        if (laboratoryManager != null)
        {
            laboratoryManager.OnSocketAttached();
            Debug.Log("[SocketAttachDetector] Notified Laboratory2Manager of socket attachment.");
        }
        else
        {
            Debug.LogWarning("[SocketAttachDetector] laboratoryManager not assigned!");
        }
    }
}
