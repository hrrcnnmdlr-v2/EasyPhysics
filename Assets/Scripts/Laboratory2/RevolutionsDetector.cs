using UnityEngine;

/// <summary>
/// Trigger-based detector to count revolutions.
/// Place this on a trigger collider at the circular path. Set the spin object tag (default: "SpinObject").
/// Uses a small debounce to avoid double counting.
/// </summary>
public class RevolutionsDetector : MonoBehaviour
{
    [Tooltip("Reference to Laboratory2Manager to notify")] public Laboratory2Manager laboratoryManager;
    [Tooltip("Tag of the spinning object")]
    public string spinObjectTag = "SpinObject";
    [Tooltip("Minimum seconds between counts to avoid double triggers")]
    public float minIntervalBetweenCounts = 0.12f;

    private float lastCountTime = -10f;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
        Debug.Log("[RevolutionsDetector] Reset(): collider set to trigger (if present)");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (laboratoryManager == null)
        {
            Debug.LogWarning("[RevolutionsDetector] OnTriggerEnter: laboratoryManager not assigned — ignoring trigger.");
            return;
        }

        if (other == null)
        {
            Debug.Log("[RevolutionsDetector] OnTriggerEnter: other collider is null — ignoring.");
            return;
        }

        // Prefer matching the exact ball assigned to the manager (more robust). If not assigned, fall back to tag.
        if (laboratoryManager.ball != null)
        {
            if (other.gameObject != laboratoryManager.ball)
            {
                Debug.Log("[RevolutionsDetector] OnTriggerEnter: collided object is not the assigned ball (" + other.gameObject.name + ") — ignoring.");
                return;
            }
            else
            {
                Debug.Log("[RevolutionsDetector] OnTriggerEnter: assigned ball entered trigger: " + other.gameObject.name);
            }
        }
        else
        {
            if (!other.gameObject.CompareTag(spinObjectTag))
            {
                Debug.Log("[RevolutionsDetector] OnTriggerEnter: object tag does not match spinObjectTag — " + other.gameObject.tag);
                return;
            }
            else
            {
                Debug.Log("[RevolutionsDetector] OnTriggerEnter: object with tag " + spinObjectTag + " entered trigger: " + other.gameObject.name);
            }
        }

        float now = Time.time;
        float timeSinceLast = now - lastCountTime;
        if (timeSinceLast < minIntervalBetweenCounts)
        {
            Debug.Log("[RevolutionsDetector] OnTriggerEnter: ignored due to debounce (time since last=" + timeSinceLast.ToString("F3") + " s)");
            return;
        }

        // Log delta since previous valid hit (if any)
        if (lastCountTime > 0f)
        {
            Debug.Log("[RevolutionsDetector] OnTriggerEnter: delta since previous hit = " + timeSinceLast.ToString("F3") + " s (" + (timeSinceLast * 1000f).ToString("F0") + " ms)");
        }

        lastCountTime = now;
        Debug.Log("[RevolutionsDetector] OnTriggerEnter: counting revolution at time=" + lastCountTime.ToString("F3"));
        // pass timestamp to manager so it can perform period/stability checks
        laboratoryManager.OnRevolutionDetected(lastCountTime);
    }
}
