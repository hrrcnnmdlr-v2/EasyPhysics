using UnityEngine;

/// <summary>
/// Attach this to the socket collider (Is Trigger = true). It detects when a holder
/// enters the socket and snaps/locks the holder in place. Supports both grabbed holders
/// (XRGrabInteractable/VerticalOnlyGrab) and simple pushed holders marked with HolderMarker.
/// </summary>
[RequireComponent(typeof(Collider))]
public class HolderSocket : MonoBehaviour
{
    [Tooltip("Optional transform representing the exact snap position/rotation inside the socket")]
    public Transform snapPoint;

    [Tooltip("If true, the holder will be parented under the socket when snapped")]
    public bool parentOnSnap = true;

    private GameObject currentHolder;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // detect holder by HolderMarker first (preferred for push-up workflow)
        var holderMarker = other.GetComponentInParent<HolderMarker>();
        GameObject holderRoot = null;
        if (holderMarker != null) holderRoot = holderMarker.gameObject;
        else holderRoot = other.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>()?.gameObject;

        if (holderRoot != null)
        {
            currentHolder = holderRoot;
            Debug.Log("[HolderSocket] Holder entered socket: " + holderRoot.name);
            // If holder is a simple pushed object (has HolderMarker), snap immediately
            if (holderMarker != null)
            {
                Debug.Log("[HolderSocket] Detected HolderMarker — snapping immediately.");
                SnapHolder(holderRoot);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        var holderMarker = other.GetComponentInParent<HolderMarker>();
        GameObject holderRoot = null;
        if (holderMarker != null) holderRoot = holderMarker.gameObject;
        else holderRoot = other.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>()?.gameObject;

        if (holderRoot != null && currentHolder == holderRoot)
        {
            Debug.Log("[HolderSocket] Holder exited socket: " + holderRoot.name);
            currentHolder = null;
        }
    }

    // Called by holder on release (via SendMessageUpwards) — kept for compatibility
    private void OnHolderReleased(Component holderScript)
    {
        if (holderScript == null) return;
        GameObject holder = holderScript.gameObject;
        if (currentHolder == holder)
        {
            SnapHolder(holder);
        }
    }

    public void SnapHolder(GameObject holder)
    {
        if (holder == null) return;

        Debug.Log("[HolderSocket] SnapHolder(): snapping " + holder.name + " into socket.");

        // move/rotate holder to snap point if provided, otherwise center of socket
        if (snapPoint != null)
        {
            holder.transform.position = snapPoint.position;
            holder.transform.rotation = snapPoint.rotation;
        }
        else
        {
            holder.transform.position = transform.position;
            holder.transform.rotation = transform.rotation;
        }

        // optionally parent
        if (parentOnSnap)
        {
            holder.transform.SetParent(this.transform, true);
        }

        // lock holder: if it has Rigidbody, make it kinematic or freeze all constraints
        var rb = holder.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            Debug.Log("[HolderSocket] SnapHolder(): Rigidbody set to kinematic.");
        }

        // disable XRGrabInteractable if present so it can't be grabbed until explicitly released
        var grab = holder.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null)
        {
            grab.enabled = false;
            Debug.Log("[HolderSocket] SnapHolder(): XRGrabInteractable disabled on holder.");
        }
    }

    // Optional method to release holder (undo snap)
    public void ReleaseHolder(GameObject holder)
    {
        if (holder == null) return;
        if (holder.transform.parent == this.transform) holder.transform.SetParent(null, true);
        var rb = holder.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;
        var grab = holder.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null) grab.enabled = true;
        Debug.Log("[HolderSocket] ReleaseHolder(): released " + holder.name);
    }
}
