using UnityEngine;
using TMPro;

/// <summary>
/// Laboratory2Manager - controls the flow of the second lab (period/frequency measurement).
/// Attach to a manager GameObject in the scene. Assign ball (spin object), revolution marker,
/// and optional TextMeshPro objects for timer/result display.
/// </summary>
public class Laboratory2Manager : MonoBehaviour
{
    [Header("Experiment objects")]
    public GameObject ball; // the small body to spin
    public Transform centerPoint; // center of the circular trajectory (e.g. marker on sheet)

    [Header("Detector")]
    public GameObject revolutionMarker; // trigger object used to count revolutions (set in scene)

    [Header("Measurement")]
    public int revolutionsToMeasure = 10;
    [Tooltip("Radius in meters (e.g. 0.15 for 15 cm)")]
    public float radiusMeters = 0.15f;
    [Tooltip("Initial tangential speed applied when Start is pressed (m/s). If 0, user spins manually.")]
    public float initialTangentialSpeed = 3f;
    [Tooltip("Allowed difference (seconds) between consecutive revolution periods to consider the spin stable")]
    public float periodDifferenceThresholdSeconds = 1.5f;
    [Tooltip("How many similar period pairs are required before automatically starting measurement (1 = two similar intervals)")]
    public int requiredStablePairs = 1;
    [Tooltip("Allowed tolerance for radius check (meters). Ball must be within this tolerance from center to accept a revolution for stability check")]
    public float radiusToleranceMeters = 0.02f;
    [Tooltip("World scale factor: if your scene units are scaled (e.g. objects twice as large), set this to that factor. Displayed distances/speeds will be divided by this factor.")]
    public float worldScale = 1f;
    [Tooltip("Optional: the Start button GameObject to reveal when the rope is attached to the socket (not required if measurement auto-starts)")]
    public GameObject startButtonObject;

    [Header("UI (optional)")]
    public GameObject timerTextObject;
    public GameObject resultTextObject;
    
    [Header("Whiteboard fields (TextMeshPro)")]
    [Tooltip("Загальний час спостереження (t)")]
    public TextMeshPro tNum;
    [Tooltip("Кількість обертів N")]
    public TextMeshPro NNum;
    [Tooltip("Радіус кола (R) — показується в см")]
    public TextMeshPro RNum;
    [Tooltip("Період обертання T")]
    public TextMeshPro TNum;
    [Tooltip("Обертова частота n")]
    public TextMeshPro nNum;
    [Tooltip("Лінійна швидкість v (показується в см/с)")]
    public TextMeshPro vNum;

    private TextMeshPro timerText;
    private TextMeshPro resultText;

    private Rigidbody ballRb;

    // state
    private enum ExperimentState { Idle, AwaitingAttach, ObservingStability, Measuring, Finished }
    private ExperimentState state = ExperimentState.Idle;
    private float startTime = 0f;
    // stability detection state
    private float lastHitTime = -1f;
    private float lastDelta = -1f;
    private int stablePairsCount = 0;

    // measurement
    private int measurementCount = 0;

    private void Start()
    {
        if (timerTextObject != null) timerText = timerTextObject.GetComponent<TextMeshPro>();
        if (resultTextObject != null) resultText = resultTextObject.GetComponent<TextMeshPro>();

    if (ball != null) ballRb = ball.GetComponent<Rigidbody>();

    Debug.Log("[Lab2] Start(): Laboratory2Manager initialized. Ball=" + (ball ? ball.name : "null") + ", centerPoint=" + (centerPoint ? centerPoint.name : "null"));
    ResetExperiment();
    }

    private void Update()
    {
        if (state == ExperimentState.Measuring)
        {
            float elapsed = Time.time - startTime;
            UpdateTimerDisplay(elapsed);
            // occasional status log
            if (Mathf.FloorToInt(elapsed) % 5 == 0)
            {
                Debug.Log("[Lab2] Update(): measuring, elapsed=" + elapsed.ToString("F2") + ", revolutions=" + measurementCount);
            }
        }
    }

    private void UpdateTimerDisplay(float elapsedSeconds)
    {
        if (timerText == null) return;
        int seconds = Mathf.FloorToInt(elapsedSeconds);
        int centiseconds = Mathf.FloorToInt((elapsedSeconds * 100f) % 100f);
        timerText.text = string.Format("{0:00}.{1:00}", seconds, centiseconds);
    }

    /// <summary>
    /// Start the experiment: reset counters, optionally apply tangential velocity to the ball.
    /// </summary>
    /// <summary>
    /// Called when the user presses Start (or via StartButtonController2).
    /// This begins the spin-up/warmup phase: the ball is given the initial tangential speed and
    /// warmup revolutions are collected (these are ignored for measurement). After warmup completes
    /// (warmupRevolutions at the correct radius), measurement timer starts and measurement counting begins.
    /// </summary>
    public void StartExperiment()
    {
        if (ball == null)
        {
            Debug.LogError("[Lab2] Ball not assigned to Laboratory2Manager.");
            return;
        }

        // Prepare to observe stability: reset detection state
        lastHitTime = -1f;
        lastDelta = -1f;
        stablePairsCount = 0;
        measurementCount = 0;
        startTime = 0f;
        state = ExperimentState.ObservingStability;
        if (resultText != null) resultText.text = "";

        // Make sure ball's Rigidbody is available and free to spin (non-kinematic)
        if (ballRb == null && ball != null) ballRb = ball.GetComponent<Rigidbody>();
        if (ballRb == null)
        {
            Debug.LogWarning("[Lab2] StartExperiment(): ball has no Rigidbody attached or could not be found.");
        }
        else
        {
            ballRb.isKinematic = false;
            // small nudge to help user see motion if initialTangentialSpeed provided
            if (initialTangentialSpeed > 0f && centerPoint != null)
            {
                Vector3 dir = ball.transform.position - centerPoint.position;
                dir.y = 0f;
                if (dir.sqrMagnitude >= 1e-4f)
                {
                    Vector3 tangent = Vector3.Cross(Vector3.up, dir).normalized;
                    ballRb.velocity = tangent * initialTangentialSpeed * 0.25f; // small nudge fraction
                    Debug.Log("[Lab2] StartExperiment(): applied small nudge to ball (" + (initialTangentialSpeed * 0.25f).ToString("F2") + " m/s)");
                }
            }
        }

        Debug.Log("[Lab2] StartExperiment(): observing stability. Waiting for consistent hits to begin measurement.");
    }

    /// <summary>
    /// Called by RevolutionsDetector when the ball crosses the marker.
    /// Receives the hit timestamp so the manager can check period stability and start measurement.
    /// </summary>
    public void OnRevolutionDetected(float hitTime)
    {
        Debug.Log("[Lab2] OnRevolutionDetected(): called in state=" + state.ToString() + ", hitTime=" + hitTime.ToString("F3"));

        // If manager is idle (e.g., user didn't press Start or socket attach wasn't detected),
        // begin observing stability automatically on first valid hit so the flow is tolerant.
        if (state == ExperimentState.Idle)
        {
            Debug.Log("[Lab2] OnRevolutionDetected(): manager was Idle — switching to ObservingStability automatically.");
            state = ExperimentState.ObservingStability;
            lastHitTime = -1f;
            lastDelta = -1f;
            stablePairsCount = 0;
        }

        // Only observe stability when in ObservingStability state
        if (state == ExperimentState.ObservingStability)
        {
            // compute period between this hit and previous
            if (lastHitTime < 0f)
            {
                lastHitTime = hitTime;
                Debug.Log("[Lab2] Observing: first hit at " + hitTime.ToString("F3") + ". Waiting for next hit.");
                return;
            }

            float delta = hitTime - lastHitTime;

            // verify radius proximity if possible
            bool radiusOk = true;
            float measuredRadius = -1f;
            if (centerPoint != null && ball != null)
            {
                measuredRadius = Vector3.Distance(new Vector3(ball.transform.position.x, 0f, ball.transform.position.z), new Vector3(centerPoint.position.x, 0f, centerPoint.position.z));
                float diff = Mathf.Abs(measuredRadius - radiusMeters);
                radiusOk = diff <= radiusToleranceMeters;

                // also accept when scene/world is scaled (e.g. everything is twice as large)
                if (!radiusOk && worldScale > 1f)
                {
                    float scaledTarget = radiusMeters * worldScale;
                    float diffScaled = Mathf.Abs(measuredRadius - scaledTarget);
                    if (diffScaled <= radiusToleranceMeters * Mathf.Max(1f, worldScale))
                    {
                        radiusOk = true;
                        Debug.Log($"[Lab2] Observing hit: measured radius matches scaled target (measured={measuredRadius:F3}m, scaledTarget={scaledTarget:F3}m, diffScaled={diffScaled:F3}m)");
                    }
                }

                Debug.Log($"[Lab2] Observing hit: measuredRadius={measuredRadius:F3}m, target={radiusMeters:F3}m, radiusOk={radiusOk}");
            }

            if (!radiusOk)
            {
                // reset stability tracking if hit is off-radius
                lastDelta = -1f;
                stablePairsCount = 0;
                lastHitTime = hitTime;
                Debug.Log("[Lab2] Observing: hit ignored due to radius mismatch; stability tracking reset.");
                return;
            }

            if (lastDelta < 0f)
            {
                lastDelta = delta;
                lastHitTime = hitTime;
                Debug.Log($"[Lab2] Observing: recorded first interval = {delta:F3}s");
                return;
            }

            float diffDelta = Mathf.Abs(delta - lastDelta);
            if (diffDelta <= periodDifferenceThresholdSeconds)
            {
                stablePairsCount++;
                Debug.Log($"[Lab2] Observing: intervals similar (prev={lastDelta:F3}s, curr={delta:F3}s, diff={diffDelta:F3}s). stablePairs={stablePairsCount}");
            }
            else
            {
                stablePairsCount = 0;
                Debug.Log($"[Lab2] Observing: intervals NOT similar (prev={lastDelta:F3}s, curr={delta:F3}s, diff={diffDelta:F3}s). Resetting stablePairs.");
            }

            lastDelta = delta;
            lastHitTime = hitTime;

            if (stablePairsCount >= requiredStablePairs)
            {
                // Stability detected — begin measurement
                measurementCount = 0;
                startTime = Time.time;
                state = ExperimentState.Measuring;
                Debug.Log($"[Lab2] Stability confirmed. Measurement started at {startTime:F3}. Target revolutions = {revolutionsToMeasure}");
            }

            return;
        }

        // If we're measuring, count measurement revolutions
        if (state == ExperimentState.Measuring)
        {
            measurementCount++;
            Debug.Log($"[Lab2] Measurement revolution detected: {measurementCount}/{revolutionsToMeasure} (hitTime={hitTime.ToString("F3")})");
            if (measurementCount >= revolutionsToMeasure)
            {
                StopExperiment();
            }
        }
    }

    private void BeginMeasurement()
    {
        measurementCount = 0;
        startTime = Time.time;
        state = ExperimentState.Measuring;
        Debug.Log("[Lab2] Warmup complete — measurement started at time=" + startTime.ToString("F3"));
        // If you want to reset or disable certain UI while measuring, do it here.
    }

    public void StopExperiment()
    {
    if (state != ExperimentState.Measuring) return;
    state = ExperimentState.Finished;

    float elapsed = Time.time - startTime;
    int usedRevolutions = Mathf.Max(1, measurementCount);
    float period = elapsed / usedRevolutions;
    float frequency = period > 0f ? 1f / period : 0f;
    float linearSpeed = (2f * Mathf.PI * radiusMeters) / period;

    string formatted = string.Format(
            "T (period) = {0:F3} s\nf (frequency) = {1:F3} Hz\nv (linear speed) = {2:F3} m/s\nRevolutions: {3}\nTotal time: {4:F3} s",
            period, frequency, linearSpeed, measurementCount, elapsed);

    if (resultText != null) resultText.text = formatted;
    Debug.Log("[Lab2] Experiment finished:\n" + formatted);
    Debug.Log("[Lab2] StopExperiment(): updated resultText and preparing to fill whiteboard fields.");

    // Update whiteboard numeric fields if assigned
        if (tNum != null) { tNum.text = string.Format("{0:F3} с", elapsed); Debug.Log("[Lab2] Whiteboard tNum set to " + tNum.text); }
    if (NNum != null) { NNum.text = string.Format("{0} об", measurementCount); Debug.Log("[Lab2] Whiteboard NNum set to " + NNum.text); }
    if (RNum != null) { RNum.text = string.Format("{0:F1} см", radiusMeters * 100f); Debug.Log("[Lab2] Whiteboard RNum set to " + RNum.text); }
    if (TNum != null) { TNum.text = string.Format("{0:F3} с", period); Debug.Log("[Lab2] Whiteboard TNum set to " + TNum.text); }
    if (nNum != null) { nNum.text = string.Format("{0:F3} об/с", frequency); Debug.Log("[Lab2] Whiteboard nNum set to " + nNum.text); }
    if (vNum != null) { vNum.text = string.Format("{0:F2} см/с", linearSpeed * 100f); Debug.Log("[Lab2] Whiteboard vNum set to " + vNum.text); }
    }

    public void ResetExperiment()
    {
        state = ExperimentState.Idle;
        measurementCount = 0;
        startTime = 0f;
        if (timerText != null) timerText.text = "00.00";
        if (resultText != null) resultText.text = "Готово до вимірювань";

        Debug.Log("[Lab2] ResetExperiment(): timer and result text reset.");

        // Optionally stop ball motion
        if (ballRb != null)
        {
            ballRb.velocity = Vector3.zero;
            ballRb.angularVelocity = Vector3.zero;
            //ballRb.isKinematic = true; // keep it in socket until attached again
        }
        // Reset whiteboard numeric fields to defaults
        if (tNum != null) tNum.text = "0 с";
        if (NNum != null) NNum.text = "0 об";
        if (RNum != null) RNum.text = string.Format("{0:F1} см", radiusMeters * 100f);
        if (TNum != null) TNum.text = "0 с";
        if (nNum != null) nNum.text = "0 об/с";
        if (vNum != null) vNum.text = "0 см/с";
        Debug.Log("[Lab2] Experiment reset (ball stopped and kinematic). Whiteboard fields reset too.");
        // Optionally hide start button until socket re-attached
        if (startButtonObject != null)
        {
            startButtonObject.SetActive(false);
            Debug.Log("[Lab2] ResetExperiment(): startButtonObject hidden until socket attach.");
        }
    }

    /// <summary>
    /// Called by SocketAttachDetector when the rope is placed into its socket.
    /// Reveals the Start button (if assigned) and prepares the manager to accept Start presses.
    /// </summary>
    public void OnSocketAttached()
    {
        Debug.Log("[Lab2] OnSocketAttached(): socket detected.");
        state = ExperimentState.ObservingStability;
        // reset detection state
        lastHitTime = -1f;
        lastDelta = -1f;
        stablePairsCount = 0;
        measurementCount = 0;

        // By default we auto-start measurement when stability is detected, so hide start button if present
        if (startButtonObject != null)
        {
            startButtonObject.SetActive(false);
            Debug.Log("[Lab2] OnSocketAttached(): hiding Start button; measurement will auto-start after stability detection.");
        }

        // Ensure we have the Rigidbody and allow the ball to move so user can spin manually
        if (ballRb == null && ball != null) ballRb = ball.GetComponent<Rigidbody>();
        if (ballRb != null)
        {
            ballRb.isKinematic = false;
            // clear residual velocities to make behaviour consistent
            ballRb.velocity = Vector3.zero;
            ballRb.angularVelocity = Vector3.zero;
            Debug.Log("[Lab2] OnSocketAttached(): ball Rigidbody released (isKinematic=false) and velocities cleared.");
        }
        else
        {
            Debug.LogWarning("[Lab2] OnSocketAttached(): ball Rigidbody not found; cannot release ball.");
        }
    }
}
