using UnityEngine;

public class BallCollisionHandler : MonoBehaviour
{
    private bool hasTriggeredStop = false;

    private void OnCollisionEnter(Collision collision)
    {
        // Перевіряємо чи кулька вдарилася об підлогу і чи це перший удар
        if (!hasTriggeredStop && collision.gameObject.CompareTag("Floor"))
        {
            hasTriggeredStop = true;
            Debug.Log("[Ball] Зіткнення з підлогою");
            
            // Зупиняємо експеримент
            if (Laboratory1.Instance != null)
            {
                Laboratory1.Instance.StopExperiment();
            }
            else
            {
                Debug.LogError("[Ball] Не знайдено екземпляр Laboratory1!");
            }
        }
    }

    private void OnEnable()
    {
        // Скидаємо прапорець при активації об'єкту
        hasTriggeredStop = false;
    }
}