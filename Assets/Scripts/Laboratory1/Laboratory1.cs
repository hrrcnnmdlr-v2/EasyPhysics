using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Лабораторна робота №1: Дослідження рівномірного руху
/// 
/// TODO: Заплановані покращення:
/// - Додати звукові ефекти для кращого зворотного зв'язку
///   - Звук при встановленні кульки
///   - Звук при запуску експерименту
///   - Звук при завершенні спроби
/// - Додати голосові інструкції для користувача
///   - Початкові інструкції при старті
///   - Підказки під час виконання
///   - Пояснення результатів
/// - Додати детальні текстові інструкції
///   - Покрокове керівництво по виконанню
///   - Теоретичні відомості
///   - Формули для розрахунків
/// </summary>
public class Laboratory1 : MonoBehaviour
{
    // Singleton для легкого доступу з інших скриптів
    public static Laboratory1 Instance { get; private set; }

    [Header("Experiment Settings")]
    private const int REQUIRED_ATTEMPTS = 3; // Кількість необхідних спроб
    private List<float> attemptTimes = new List<float>(); // Список часів для кожної спроби
    private int currentAttempt = 0; // Поточна спроба

    [Header("Main Objects")]
    [SerializeField] private GameObject ball;
    [SerializeField] private GameObject startButton;
    [SerializeField] private GameObject timerObject; // Об'єкт з TextMeshPro компонентом
    [SerializeField] private GameObject cylinder;

    [Header("Results Table")]
    [SerializeField] private GameObject distanceObject; // Об'єкт з текстом для відстані
    [SerializeField] private GameObject[] timeObjects = new GameObject[3]; // Масив об'єктів для трьох вимірювань часу
    [SerializeField] private GameObject averageTimeObject; // Об'єкт з текстом для середнього часу
    [SerializeField] private GameObject averageVelocityObject; // Об'єкт з текстом для середньої швидкості

    private TextMeshPro timerText; // Компонент тексту для таймера
    private TextMeshPro distanceText; // Компонент тексту для відстані
    private TextMeshPro[] timeTexts = new TextMeshPro[3]; // Масив компонентів тексту для вимірювань
    private TextMeshPro averageTimeText; // Компонент тексту для середнього часу
    private TextMeshPro averageVelocityText; // Компонент тексту для середньої швидкості

    private GameObject currentBallSocket; // Поточний активний сокет

    // Публічні властивості для доступу з інших скриптів
    public bool IsExperimentRunning => isExperimentRunning;
    public GameObject CurrentPartition => currentPartition;
    public float SelectedDistance => selectedDistance;

    [Header("Lists")]
    // Список сокетів для кульки (Ball20 - Ball90)
    [SerializeField] private List<GameObject> ballSockets = new List<GameObject>();
    // Masking - це прочерки на лінійці
    [SerializeField] private List<GameObject> masking = new List<GameObject>();
    // Partitions - це перегородки за якими ставимо кульку
    [SerializeField] private List<GameObject> partitions = new List<GameObject>();

    // Внутрішні змінні для відслідковування стану
    private GameObject currentPartition; // Поточна активна перегородка
    private GameObject currentMask; // Поточний активний прочерк
    private float startTime; // Час початку експерименту
    private bool isExperimentRunning; // Чи експеримент запущений
    private float selectedDistance; // Вибрана відстань

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    void Start()
    {
        Debug.Log("[Lab] Ініціалізація компонентів...");
        
        // Отримуємо компонент таймера
        if (timerObject != null)
        {
            timerText = timerObject.GetComponent<TextMeshPro>();
            if (timerText != null)
            {
                Debug.Log("[Lab] Знайдено компонент таймера");
                timerText.text = "00.00";
                timerText.ForceMeshUpdate();
                Debug.Log($"[Lab] Початковий текст таймера встановлено: {timerText.text}");
            }
            else
                Debug.LogError("[Lab] Помилка: На timerObject відсутній компонент TextMeshPro");
        }
        else
            Debug.LogError("[Lab] Помилка: timerObject не призначено в інспекторі");

        // Отримуємо компонент відстані
        if (distanceObject != null)
        {
            distanceText = distanceObject.GetComponent<TextMeshPro>();
            if (distanceText != null)
                Debug.Log("[Lab] Знайдено компонент відстані");
            else
                Debug.LogError("[Lab] Помилка: На distanceObject відсутній компонент TextMeshPro");
        }
        else
            Debug.LogError("[Lab] Помилка: distanceObject не призначено в інспекторі");

        // Отримуємо компонент середнього часу
        if (averageTimeObject != null)
        {
            averageTimeText = averageTimeObject.GetComponent<TextMeshPro>();
            if (averageTimeText != null)
                Debug.Log("[Lab] Знайдено компонент середнього часу");
            else
                Debug.LogError("[Lab] Помилка: На averageTimeObject відсутній компонент TextMeshPro");
        }
        else
            Debug.LogError("[Lab] Помилка: averageTimeObject не призначено в інспекторі");

        // Отримуємо компонент середньої швидкості
        if (averageVelocityObject != null)
        {
            averageVelocityText = averageVelocityObject.GetComponent<TextMeshPro>();
            if (averageVelocityText != null)
                Debug.Log("[Lab] Знайдено компонент середньої швидкості");
            else
                Debug.LogError("[Lab] Помилка: На averageVelocityObject відсутній компонент TextMeshPro");
        }
        else
            Debug.LogError("[Lab] Помилка: averageVelocityObject не призначено в інспекторі");

        // Отримуємо компоненти для всіх вимірювань часу
        for (int i = 0; i < timeObjects.Length && i < timeTexts.Length; i++)
        {
            if (timeObjects[i] != null)
            {
                timeTexts[i] = timeObjects[i].GetComponent<TextMeshPro>();
                if (timeTexts[i] != null)
                    Debug.Log($"[Lab] Знайдено компонент часу спроби {i + 1}");
                else
                    Debug.LogError($"[Lab] Помилка: На timeObjects[{i}] відсутній компонент TextMeshPro");
            }
            else
                Debug.LogError($"[Lab] Помилка: timeObjects[{i}] не призначено в інспекторі");
        }
        
        InitializeExperiment();
    }

    void Update()
    {
        if (isExperimentRunning)
        {
            UpdateTimer();
        }
    }

    private void InitializeExperiment()
    {
        Debug.Log("[Lab] Ініціалізація експерименту");
        
        // Перевірити наявність всіх компонентів TextMeshPro
        if (timerText == null)
            Debug.LogError("[Lab] Помилка: компонент таймера відсутній");
        if (distanceText == null)
            Debug.LogError("[Lab] Помилка: компонент відстані відсутній");
        if (averageTimeText == null)
            Debug.LogError("[Lab] Помилка: компонент середнього часу відсутній");
        if (averageVelocityText == null)
            Debug.LogError("[Lab] Помилка: компонент середньої швидкості відсутній");

        // Перевірити компоненти для всіх вимірювань часу
        for (int i = 0; i < timeTexts.Length; i++)
        {
            if (timeTexts[i] == null)
                Debug.LogError($"[Lab] Помилка: компонент часу {i + 1} відсутній");
        }
        
        // Очистити попередні спроби
        attemptTimes.Clear();
        currentAttempt = 0;
        Debug.Log("[Lab] Очищено попередні спроби");

        // Зробити всі прочерки напівпрозорими
        foreach (var mask in masking)
        {
            SetMaskTransparency(mask, 0.5f);
        }
        Debug.Log("[Lab] Встановлено прозорість прочерків");

        // Сховати кнопку старту
        if (startButton != null)
            startButton.SetActive(false);
        Debug.Log("[Lab] Кнопку старту приховано");

        // Обнулити таймер
        UpdateTimerDisplay("0.00");
        Debug.Log("[Lab] Таймер скинуто");

        isExperimentRunning = false;
        Debug.Log("[Lab] Експеримент готовий до запуску");
    }

    public void OnMaskSelected(GameObject mask)
    {
        // Зробити всі прочерки напівпрозорими
        foreach (var m in masking)
        {
            SetMaskTransparency(m, 0.5f);
        }

        // Зробити вибраний прочерк непрозорим (білим)
        SetMaskTransparency(mask, 1f);
        currentMask = mask;

        // Активувати відповідну перегородку і сокет
        ActivatePartitionAndSocket(mask);
    }

    private void SetMaskTransparency(GameObject mask, float alpha)
    {
        var renderer = mask.GetComponent<Renderer>();
        if (renderer != null)
        {
            Color color = renderer.material.color;
            color.a = alpha;
            renderer.material.color = color;
        }
    }

    private void ActivatePartitionAndSocket(GameObject mask)
    {
        string maskNumber = mask.name.Replace("Dash", "");
        
        // Шукаємо відповідну перегородку
        GameObject partition = partitions.Find(p => p.name == "Partition" + maskNumber);
        // Шукаємо відповідний сокет
        GameObject socket = ballSockets.Find(s => s.name == "Ball" + maskNumber);

        if (partition != null && socket != null)
        {
            // Сховати всі перегородки і сокети
            foreach (var p in partitions) p.SetActive(false);
            foreach (var s in ballSockets) s.SetActive(false);

            // Показати потрібну перегородку і сокет
            partition.SetActive(true);
            socket.SetActive(true);
            
            currentPartition = partition;
            currentBallSocket = socket;
            selectedDistance = float.Parse(maskNumber);

            // Оновити позицію сокета
            socket.transform.position = partition.transform.position + Vector3.up * 0.1f;
        }
    }

    public void OnBallPlaced()
    {
        Debug.Log($"[Lab] Перевірка розміщення кульки (спроба {currentAttempt + 1} з {REQUIRED_ATTEMPTS})");
        
        // Перевіряємо чи кулька в правильному сокеті
        bool isInCorrectSocket = false;
        
        if (ball != null)
        {
            var ballController = ball.GetComponent<BallController>();
            if (ballController != null)
            {
                isInCorrectSocket = ballController.IsInCorrectSocket(currentBallSocket);
                Debug.Log($"[Lab] Перевірка сокета: {(isInCorrectSocket ? "кулька в правильному сокеті" : "кулька в неправильному сокеті або не в сокеті")}");
            }
        }

        // Завжди показуємо кнопку якщо:
        // 1. Експеримент не запущений
        // 2. Ще не виконали всі спроби
        // 3. Кулька в правильному сокеті
        if (!isExperimentRunning && currentAttempt < REQUIRED_ATTEMPTS && isInCorrectSocket)
        {
            if (startButton != null)
            {
                startButton.SetActive(true);
                Debug.Log($"[Lab] Кнопку старту показано для спроби {currentAttempt + 1}");

                // Зробити кнопку інтерактивною
                var buttonInteractable = startButton.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
                if (buttonInteractable != null)
                {
                    buttonInteractable.enabled = true;
                    Debug.Log("[Lab] Кнопку старту зроблено інтерактивною");
                }
            }
            else
            {
                Debug.LogError("[Lab] Помилка: кнопка старту відсутня");
            }
        }
        else
        {
            if (startButton != null)
            {
                startButton.SetActive(false);
            }
            Debug.Log("[Lab] Кнопку старту НЕ показано: " + 
                     (isExperimentRunning ? "експеримент вже запущено; " : "") +
                     (currentAttempt >= REQUIRED_ATTEMPTS ? "всі спроби завершено; " : "") +
                     (!isInCorrectSocket ? "кулька не в правильному сокеті; " : ""));
        }
    }

    public void StartExperiment()
    {
        Debug.Log("[Lab] Спроба запуску експерименту");
        
        if (!isExperimentRunning && currentPartition != null)
        {
            // Розблокувати кульку щоб вона могла рухатись
            if (ball != null)
            {
                var ballController = ball.GetComponent<BallController>();
                if (ballController != null)
                {
                    ballController.OnExperimentStarted();
                    Debug.Log("[Lab] Кульку розблоковано");
                }
            }

            // Опустити перегородку
            currentPartition.transform.Translate(Vector3.down);
            Debug.Log("[Lab] Перегородку опущено");
            
            // Запустити таймер
            startTime = Time.time;
            isExperimentRunning = true;
            Debug.Log("[Lab] Таймер запущено в " + startTime);
            
            // Сховати кнопку старту
            if (startButton != null)
            {
                startButton.SetActive(false);
                Debug.Log("[Lab] Кнопку старту приховано");
            }
            
            Debug.Log($"[Lab] Експеримент запущено. Спроба {currentAttempt + 1} з {REQUIRED_ATTEMPTS}");
        }
        else if (currentPartition == null)
        {
            Debug.LogError("[Lab] Помилка: перегородка не знайдена!");
        }
        else
        {
            Debug.LogWarning("[Lab] Не можу запустити експеримент - він вже запущений");
        }
    }

    public void StopExperiment()
    {
        if (!isExperimentRunning)
        {
            Debug.Log("[Lab] Спроба зупинити неактивний експеримент");
            return;
        }

        isExperimentRunning = false;
        float elapsedTime = Time.time - startTime;
        string formattedTime = FormatTime(elapsedTime);
        Debug.Log($"[Lab] Зупинка експерименту. Час: {formattedTime}");
        
        // Зберегти час спроби
        attemptTimes.Add(elapsedTime);
        currentAttempt++;
        Debug.Log($"[Lab] Збережено результат спроби {currentAttempt}: {formattedTime}");

        UpdateTimerDisplay(formattedTime);

        if (currentAttempt < REQUIRED_ATTEMPTS)
        {
            Debug.Log($"[Lab] Підготовка до наступної спроби ({currentAttempt + 1} з {REQUIRED_ATTEMPTS})");
            PrepareNextAttempt();
        }
        else
        {
            Debug.Log("[Lab] Всі спроби завершено. Обчислення результатів...");
            CalculateFinalResults();
        }
    }

    private void PrepareNextAttempt()
    {
        // Повернути перегородку вгору
        if (currentPartition != null)
        {
            currentPartition.transform.Translate(Vector3.up);
            Debug.Log("[Lab] Перегородку піднято");
        }

        // Активувати поточний сокет знову
        if (currentBallSocket != null)
        {
            // Переконатися що сокет активний
            currentBallSocket.SetActive(true);
            
            // Перевірити і активувати компоненти сокета
            var socketCollider = currentBallSocket.GetComponent<Collider>();
            if (socketCollider != null)
            {
                socketCollider.enabled = true;
                Debug.Log("[Lab] Колайдер сокета активовано");
            }

            var socketInteractable = currentBallSocket.GetComponent<XRBaseInteractable>();
            if (socketInteractable != null)
            {
                socketInteractable.enabled = true;
                Debug.Log("[Lab] Інтерактивність сокета активовано");
            }

            Debug.Log("[Lab] Сокет повністю активовано знову");
        }
        else
        {
            Debug.LogError("[Lab] Помилка: немає активного сокета");
            // Спробувати знайти сокет знову
            if (currentMask != null)
            {
                ActivatePartitionAndSocket(currentMask);
                Debug.Log("[Lab] Виконано повторну активацію сокета");
            }
        }
        
        // Оновити текст таймера
        UpdateTimerDisplay("00.00");
        Debug.Log("[Lab] Таймер скинуто для наступної спроби");
    }

    private void CalculateFinalResults()
    {
        Debug.Log("[Lab] Початок обчислення фінальних результатів");
        
        float sumTime = 0;
        foreach (float time in attemptTimes)
        {
            sumTime += time;
        }

        float averageTime = sumTime / attemptTimes.Count;
        float distance = selectedDistance / 100f; // переводимо в метри
        float averageVelocity = distance / averageTime;

        Debug.Log($"[Lab] Обчислено середні значення:\n" +
                 $"Сума часу: {sumTime:F2}с\n" +
                 $"Середній час: {averageTime:F2}с\n" +
                 $"Відстань: {distance}м\n" +
                 $"Середня швидкість: {averageVelocity:F2}м/с");

        // Оновлюємо таблицю результатів
        UpdateResultsTable(distance, attemptTimes.ToArray(), averageTime, averageVelocity);
        Debug.Log("[Lab] Таблицю результатів оновлено");

        if (timerText != null)
        {
            timerText.text = "00:00";
        }

        Debug.Log($"[Lab] ФІНАЛЬНІ РЕЗУЛЬТАТИ:\n" +
                 $"Відстань: {distance}м\n" +
                 $"Час 1: {attemptTimes[0]:F2}с\n" +
                 $"Час 2: {attemptTimes[1]:F2}с\n" +
                 $"Час 3: {attemptTimes[2]:F2}с\n" +
                 $"Середній час: {averageTime:F2}с\n" +
                 $"Середня швидкість: {averageVelocity:F2}м/с");
    }

    private void UpdateResultsTable(float distance, float[] times, float averageTime, float averageVelocity)
    {
        Debug.Log("[Lab] Оновлення таблиці результатів");
        
        // Оновлюємо відстань
        if (distanceText != null)
        {
            distanceText.text = $"{distance:F2} м";
            Debug.Log($"[Lab] Оновлено відстань: {distanceText.text}");
        }
        else
        {
            Debug.LogError("[Lab] Помилка: компонент тексту відстані не знайдено");
        }

        // Оновлюємо часи вимірювань
        for (int i = 0; i < times.Length && i < timeTexts.Length; i++)
        {
            if (timeTexts[i] != null)
            {
                string formattedTime = FormatTime(times[i]);
                timeTexts[i].text = formattedTime;
                Debug.Log($"[Lab] Оновлено час спроби {i + 1}: {formattedTime}");
            }
            else
            {
                Debug.LogError($"[Lab] Помилка: компонент тексту часу {i + 1} не знайдено");
            }
        }

        // Оновлюємо середній час
        if (averageTimeText != null)
        {
            string formattedAvgTime = FormatTime(averageTime);
            averageTimeText.text = formattedAvgTime;
            Debug.Log($"[Lab] Оновлено середній час: {formattedAvgTime}");
        }
        else
        {
            Debug.LogError("[Lab] Помилка: компонент тексту середнього часу не знайдено");
        }

        // Оновлюємо середню швидкість
        if (averageVelocityText != null)
        {
            averageVelocityText.text = $"{averageVelocity:F2} м/с";
            Debug.Log($"[Lab] Оновлено середню швидкість: {averageVelocityText.text}");
        }
        else
        {
            Debug.LogError("[Lab] Помилка: компонент тексту швидкості не знайдено");
        }
    }

    private void UpdateTimer()
    {
        if (timerText == null)
        {
            Debug.LogError("[Lab] timerText відсутній при оновленні таймера!");
            return;
        }

        float elapsedTime = Time.time - startTime;
        string formattedTime = FormatTime(elapsedTime);
        
        // Пряме оновлення тексту без додаткових методів
        timerText.text = formattedTime;
        timerText.SetText(formattedTime); // Альтернативний метод оновлення
        
        // Форсуємо оновлення меша
        timerText.ForceMeshUpdate();
        
        Debug.Log($"[Lab] Оновлення таймера: поточний текст = {timerText.text}, заданий час = {formattedTime}");
    }

    private string FormatTime(float timeInSeconds)
    {
        int seconds = Mathf.FloorToInt(timeInSeconds);
        int milliseconds = Mathf.FloorToInt((timeInSeconds * 100) % 100);
        return string.Format("{0:00}.{1:00}", seconds, milliseconds);
    }

    private void UpdateTimerDisplay(string time)
    {
        if (timerText == null)
        {
            Debug.LogError("[Lab] Помилка: timerText є null в UpdateTimerDisplay");
            return;
        }
        
        timerText.text = time;
        Debug.Log($"[Lab] Оновлено текст таймера: {time}");
    }

    public void ResetExperiment()
    {
        isExperimentRunning = false;
        InitializeExperiment();
    }
}