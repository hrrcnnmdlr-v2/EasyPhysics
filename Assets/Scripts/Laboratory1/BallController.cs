using UnityEngine;


[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
public class BallController : MonoBehaviour
{
    private Rigidbody rb;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private Vector3 initialPosition;
    private bool isInSocket;
    private bool isLocked; // Чи заблокована кулька
    private GameObject currentSocket; // Поточний сокет

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        initialPosition = transform.position;
        
        // Підписуємось на події взяття/відпускання кульки
        grabInteractable.selectEntered.AddListener(OnBallGrabbed);
        grabInteractable.selectExited.AddListener(OnBallReleased);
    }

    private void OnBallGrabbed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
    {
        Debug.Log("[Ball] Спроба взяти кульку");
        if (isLocked)
        {
            Debug.Log("[Ball] Кулька заблокована - не можна взяти");
            grabInteractable.enabled = false; // Тимчасово вимикаємо можливість взяти
        }
        else
        {
            Debug.Log("[Ball] Кулька взята");
        }
    }

    private void OnBallReleased(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
    {
        Debug.Log("[Ball] Кулька відпущена");
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[Ball] Тригер з об'єктом: {other.gameObject.name}, таг: {other.gameObject.tag}");
        
        // Перевірка зіткнення з сокетом
        if (other.gameObject.CompareTag("BallSocket"))
        {
            isInSocket = true;
            currentSocket = other.gameObject;
            Debug.Log("[Ball] Кулька встановлена в сокет");
            
            // Фіксуємо кульку в сокеті
            LockBallInSocket();
            
            Laboratory1.Instance.OnBallPlaced();
        }
        // Перевірка зіткнення з кінцевим циліндром
        else if (other.gameObject.CompareTag("EndCylinder") && Laboratory1.Instance.IsExperimentRunning)
        {
            Debug.Log("[Ball] Кулька досягла кінцевого циліндра. Зупинка експерименту");
            Laboratory1.Instance.StopExperiment();
            // Розблоковуємо кульку
            UnlockBall();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Додаткова перевірка на зіткнення з кінцевим циліндром для надійності
        if (collision.gameObject.CompareTag("EndCylinder") && Laboratory1.Instance.IsExperimentRunning)
        {
            Debug.Log("[Ball] Колізія з кінцевим циліндром. Зупинка експерименту");
            Laboratory1.Instance.StopExperiment();
            UnlockBall();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("BallSocket"))
        {
            isInSocket = false;
            Debug.Log("[Ball] Кулька вийшла з сокета");
        }
    }

    public bool IsInCorrectSocket(GameObject expectedSocket)
    {
        return isInSocket && currentSocket == expectedSocket;
    }

    private void LockBallInSocket()
    {
        if (currentSocket != null)
        {
            Debug.Log("[Ball] Фіксація кульки в сокеті");
            isLocked = true;
            
            // Фіксуємо позицію
            transform.position = currentSocket.transform.position;
            rb.isKinematic = true;
            
            // Вимикаємо можливість взяти
            grabInteractable.enabled = false;
        }
    }

    public void OnExperimentStarted()
    {
        if (isLocked)
        {
            Debug.Log("[Ball] Експеримент почався - розблокування кульки");
            
            // Вимкнути поточний сокет
            if (currentSocket != null)
            {
                currentSocket.SetActive(false);
                Debug.Log("[Ball] Сокет вимкнено");
            }
            
            // Розблокувати кульку
            isLocked = false;
            rb.isKinematic = false;
            Debug.Log("[Ball] Кульку розблоковано для руху");
            
            // Очистити стан
            isInSocket = false;
            currentSocket = null;
        }
    }

    private void UnlockBall()
    {
        Debug.Log("[Ball] Розблокування кульки");
        isLocked = false;
        rb.isKinematic = false;
        grabInteractable.enabled = true; // Дозволяємо знову взяти кульку
        grabInteractable.enabled = true;
    }

    public void ResetPosition()
    {
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = initialPosition;
        isInSocket = false;
    }

    // Властивість для перевірки чи кулька в сокеті
    public bool IsInSocket => isInSocket;
}