using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Simple MenuManager for world-space VR menu.
// Provides: Pause/Resume, Show Subjects/Settings/About panels,
// show/hide lab root GameObjects (in-scene labs), and Restart current lab
// by invoking a "ResetExperiment" method (if present) on child MonoBehaviours.

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject menuPanel;
    public GameObject pausePanel;
    public GameObject subjectsPanel;
    public GameObject settingsPanel;
    public GameObject aboutPanel;
    public GameObject labsPanel;
    
    [Header("Buttons")]
    // Container holding the left-column menu buttons. These should be shown only when menu is opened.
    public GameObject buttonsContainer;
    [Header("Dynamic UI Prefabs / Parents")]
    // Optional: prefab to use for dynamically created buttons. If null, buttons will be created in code.
    public GameObject buttonPrefab;
    // Optional specialized prefab for subject buttons (allows custom visuals). If set, subject buttons will be positioned manually.
    public GameObject subjectButtonPrefab;
    // Spacing (in local units) between subject buttons. Default 0.3 as requested.
    public float subjectButtonSpacing = 0.3f;
    // Parent transform where subject buttons will be created (if null, buttonsContainer will be used)
    public Transform subjectsButtonsParent;
    // Parent transform inside subjectsPanel where lab buttons will be created
    public Transform labsListParent;

    // Data: subjects and their labs (editable in inspector)
    [System.Serializable]
    public class SubjectDefinition { public string name; public bool inDevelopment = false; public string[] labs; }
    public SubjectDefinition[] subjects;

    [Header("Labs (in-scene roots)")]
    public GameObject[] labRoots;

    [Header("Decorations")]
    [Tooltip("Optional decoration GameObjects to hide when a lab is shown (e.g. scenery).")]
    public GameObject[] decorationRoots;

    [Header("Lab Buttons Layout")]
    public float labButtonColumnOffset = 0.4f; // x offset for second column
    public float labButtonRowOffset = 0.3f; // y offset between rows

    int activeLabIndex = -1;

    void Start()
    {
        if (menuPanel != null) menuPanel.SetActive(true);
        HideAllPanels();
        // Ensure the buttons container is hidden at start so menu is closed by default
        ShowButtonsContainer(false);
    }

    void EnsureDefaultSubjects()
    {
        if (subjects != null && subjects.Length > 0) return;
        subjects = new SubjectDefinition[] {
            new SubjectDefinition { name = "Фізика", inDevelopment = false, labs = new string[] { "Лаб 1", "Лаб 2" } },
            new SubjectDefinition { name = "Хімія", inDevelopment = true, labs = new string[] {  } },
            new SubjectDefinition { name = "Біологія", inDevelopment = true, labs = new string[] {  } },
        };
    }

    void Awake()
    {
        // Ensure any world-space Canvas under this menu has an Event Camera set (helps mouse raycasts)
        var canvases = GetComponentsInChildren<Canvas>(true);
        foreach (var c in canvases)
        {
            if (c.renderMode == RenderMode.WorldSpace && c.worldCamera == null)
            {
                if (Camera.main != null)
                {
                    c.worldCamera = Camera.main;
                    Debug.Log($"MenuManager: Assigned Camera.main to world-space Canvas '{c.gameObject.name}' as Event Camera to improve pointer accuracy.");
                }
            }
        }
    }

    void HideAllPanels()
    {
        if (pausePanel) pausePanel.SetActive(false);
        if (subjectsPanel) subjectsPanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(false);
        if (aboutPanel) aboutPanel.SetActive(false);
        if (labsPanel) labsPanel.SetActive(false);
    }

    void ShowButtonsContainer(bool show)
    {
        if (buttonsContainer != null) buttonsContainer.SetActive(show);
    }

    // Show a single panel and hide the others
    void ShowOnlyPanel(GameObject panel)
    {
        HideAllPanels();
        if (panel != null) panel.SetActive(true);
    }

    // UI button callbacks
    public void ShowPauseOverlay()
    {
        // Open the menu: show buttons and pause overlay (if any)
        ShowButtonsContainer(true);
        if (pausePanel) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Debug.Log("MenuManager: Paused and menu opened (Time.timeScale=0)");
    }

    public void Resume()
    {
        // Close menu and resume
        if (pausePanel) pausePanel.SetActive(false);
        ShowButtonsContainer(false);
        HideAllPanels();
        Time.timeScale = 1f;
        Debug.Log("MenuManager: Resumed and menu closed (Time.timeScale=1)");
    }

    // Note: we intentionally keep UI buttons interactive while paused so users can change settings.

    public void ShowSubjects()
    {
        // Ensure menu buttons are visible and show only the subjects panel
        ShowButtonsContainer(true);
        ShowOnlyPanel(subjectsPanel);

        Debug.Log("MenuManager: ShowSubjects() called.");

        // Populate subject buttons programmatically
        EnsureDefaultSubjects();
        Debug.Log($"MenuManager: subjects.Length = {subjects?.Length ?? 0}");
        // Prefer an explicit parent, otherwise put subject buttons inside the subjectsPanel so they appear in that tab.
        var parent = subjectsButtonsParent != null ? subjectsButtonsParent : (subjectsPanel != null ? subjectsPanel.transform : (buttonsContainer != null ? buttonsContainer.transform : null));
        if (parent == null)
        {
            Debug.LogWarning("MenuManager: No parent available for subject buttons. Assign 'subjectsButtonsParent' or 'buttonsContainer'.");
            return;
        }

        // If user provided a subjectButtonPrefab, create buttons manually and position them at fixed spacing.
        if (subjectButtonPrefab != null)
        {
            // Clear previous dynamic subject buttons
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i);
                if (c != null && c.name.StartsWith("SubjectButton_")) GameObject.DestroyImmediate(c.gameObject);
            }

            // compute center index to place middle at y=0
            int n = subjects.Length;
            int mid = (n - 1) / 2;
            for (int i = 0; i < n; i++)
            {
                var s = subjects[i];
                string label = s.name + (s.inDevelopment ? " (в розробці)" : "");
                var inst = GameObject.Instantiate(subjectButtonPrefab, parent);
                inst.name = "SubjectButton_" + i;
                // set local position: middle index -> y=0, others spaced by subjectButtonSpacing
                float y = (mid - i) * subjectButtonSpacing;
                var rt = inst.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(0f, y);
                else inst.transform.localPosition = new Vector3(0f, y, 0f);

                // wire button callback and text
                var b = inst.GetComponent<Button>();
                if (b != null)
                {
                    b.onClick.RemoveAllListeners();
                    int idx = i;
                    b.onClick.AddListener(() => OnSubjectSelected(idx));
                    b.interactable = !s.inDevelopment;
                }
                var t = inst.GetComponentInChildren<Text>(true);
                if (t != null) t.text = label;
                var tmp = inst.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (tmp != null) tmp.text = label;
            }

            Debug.Log($"MenuManager: Created {subjects.Length} subject buttons using subjectButtonPrefab with spacing={subjectButtonSpacing}.");
            return;
        }

        // Ensure parent has a layout group for proper positioning when prefab is not used
        var layout = parent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = parent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 8f;
            var fitter = parent.gameObject.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            if (fitter == null) parent.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        // Clear existing dynamic subject buttons (we tag them with name prefix)
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var c = parent.GetChild(i);
            if (c != null && c.name.StartsWith("SubjectButton_")) GameObject.DestroyImmediate(c.gameObject);
        }

        for (int i = 0; i < subjects.Length; i++)
        {
            var s = subjects[i];
            string label = s.name + (s.inDevelopment ? " (в розробці)" : "");
            int idx = i; // capture
            var btnObj = CreateUIButton("SubjectButton_" + i, label, parent, () => OnSubjectSelected(idx), interactable: !s.inDevelopment);
            Debug.Log($"MenuManager: Created subject button '{label}' under '{parent.name}' (obj: {btnObj?.name}).");
        }
    }

    void OnSubjectSelected(int subjectIndex)
    {
        Debug.Log($"MenuManager: OnSubjectSelected({subjectIndex}) called.");
        if (subjectIndex < 0 || subjectIndex >= subjects.Length) return;
        var s = subjects[subjectIndex];
        // Show labs list in the subjectsPanel (use labsListParent if provided, else subjectsPanel)
        var parent = labsListParent != null ? labsListParent : (subjectsPanel != null ? subjectsPanel.transform : null);
        Debug.Log($"MenuManager: labsListParent assigned? {(labsListParent!=null)}; subjectsPanel assigned? {(subjectsPanel!=null)}");
        if (parent == null)
        {
            Debug.LogWarning("MenuManager: No parent for labs list. Assign 'labsListParent' or ensure subjectsPanel exists.");
            return;
        }

        Debug.Log($"MenuManager: labs parent is '{parent.name}', current childCount={parent.childCount}");
        Debug.Log($"MenuManager: Subject '{s.name}' has labs.Length = {s.labs?.Length ?? 0}");

        // Ensure the labs list parent is visible (some layouts may keep it hidden)
        if (parent.gameObject != null) parent.gameObject.SetActive(true);

        // Clear previous lab buttons
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var c = parent.GetChild(i);
            if (c != null && c.name.StartsWith("LabButton_")) GameObject.DestroyImmediate(c.gameObject);
        }

            // Create lab buttons
            // Disable any parent layout components so we can position buttons manually
            var parentLayout = parent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            if (parentLayout != null) parentLayout.enabled = false;
            var parentFitter = parent.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            if (parentFitter != null) parentFitter.enabled = false;

            int displayIndex = 0;
            if (s.labs == null || s.labs.Length == 0)
            {
                // Fallback: create lab buttons from labRoots names so user doesn't have to list them manually
                if (labRoots != null)
                {
                    for (int r = 0; r < labRoots.Length; r++)
                    {
                        var go = labRoots[r];
                        if (go == null) continue;
                        string labName = go.name;
                        Debug.Log($"MenuManager: Creating lab button from labRoots: '{labName}' (root index {r})");
                        int captured = r;
                        var labBtn = CreateUIButton("LabButton_root_" + r, labName, parent, () => { ShowLabByIndex(captured); });
                        // position in two columns: start from prefab position then add offsets
                        int col = displayIndex % 2;
                        int row = displayIndex / 2;
                        var rt = labBtn.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            var basePos = rt.anchoredPosition;
                            rt.anchoredPosition = basePos + new Vector2(col * labButtonColumnOffset, -row * labButtonRowOffset);
                        }
                        else
                        {
                            var lp = labBtn.transform.localPosition;
                            labBtn.transform.localPosition = lp + new Vector3(col * labButtonColumnOffset, -row * labButtonRowOffset, 0f);
                        }
                        displayIndex++;
                        Debug.Log($"MenuManager: Created lab button '{labName}' from labRoots under '{parent.name}' (obj: {labBtn?.name}).");
                    }
                }
                else
                {
                    Debug.LogWarning("MenuManager: No labRoots configured to populate labs fallback.");
                }
            }
            else
            {
                for (int i = 0; i < s.labs.Length; i++)
                {
                    string labName = s.labs[i];
                    Debug.Log($"MenuManager: Preparing lab button for '{labName}' (index {i})");
                    int li = i;
                    // Try to find a matching lab root index by name (case-insensitive contains or exact match)
                    int rootIndex = -1;
                    if (labRoots != null)
                    {
                        for (int r = 0; r < labRoots.Length; r++)
                        {
                            var go = labRoots[r];
                            if (go == null) continue;
                            if (string.Equals(go.name, labName, System.StringComparison.OrdinalIgnoreCase) || go.name.IndexOf(labName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                rootIndex = r;
                                break;
                            }
                        }
                    }

                    UnityEngine.Events.UnityAction action;
                    if (rootIndex >= 0)
                    {
                        // If we found a lab root, call ShowLabByIndex directly so it becomes active immediately
                        int capturedIndex = rootIndex;
                        action = () => { ShowLabByIndex(capturedIndex); };
                    }
                    else
                    {
                        // Fallback: call previous lookup routine which warns if not found
                        action = () => OnLabSelected(s, labName);
                    }

                    var labBtn = CreateUIButton("LabButton_" + i, labName, parent, action);
                    // position according to two-column layout, offset from prefab/local start
                    int col = displayIndex % 2;
                    int row = displayIndex / 2;
                    var rt = labBtn.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        var basePos = rt.anchoredPosition;
                        rt.anchoredPosition = basePos + new Vector2(col * labButtonColumnOffset, -row * labButtonRowOffset);
                    }
                    else
                    {
                        var lp = labBtn.transform.localPosition;
                        labBtn.transform.localPosition = lp + new Vector3(col * labButtonColumnOffset, -row * labButtonRowOffset, 0f);
                    }
                    displayIndex++;
                    Debug.Log($"MenuManager: Created lab button '{labName}' under '{parent.name}' (obj: {labBtn?.name}).");
                }
            }

            // Hide the subjects panel and left buttons so labs overlay is not obstructed
            if (subjectsPanel != null) subjectsPanel.SetActive(false);
    }

    void OnLabSelected(SubjectDefinition subject, string labName)
    {
        // Deactivate all lab roots first so choosing a lab will always result in only the chosen lab active
        if (labRoots != null)
        {
            for (int i = 0; i < labRoots.Length; i++)
            {
                var go = labRoots[i];
                if (go) go.SetActive(false);
            }
        }
        activeLabIndex = -1;

        // Try to find a lab root by name among labRoots and show it
        if (labRoots != null)
        {
            for (int i = 0; i < labRoots.Length; i++)
            {
                var go = labRoots[i];
                if (go == null) continue;
                if (go.name.IndexOf(labName, System.StringComparison.OrdinalIgnoreCase) >= 0 || string.Equals(go.name, labName, System.StringComparison.OrdinalIgnoreCase))
                {
                    ShowLabByIndex(i);
                    return;
                }
            }
        }

        Debug.LogWarning($"MenuManager: Lab '{labName}' not found among labRoots. All lab roots were deactivated. You may need to name the lab root accordingly or add mapping.");
        if (labsPanel) labsPanel.SetActive(false);
        // No lab active -> restore decorations
        if (decorationRoots != null)
        {
            for (int d = 0; d < decorationRoots.Length; d++) if (decorationRoots[d] != null) decorationRoots[d].SetActive(true);
        }
    }

    void SetDecorationsActive(bool active)
    {
        if (decorationRoots == null) return;
        for (int i = 0; i < decorationRoots.Length; i++)
        {
            var d = decorationRoots[i];
            if (d != null) d.SetActive(active);
        }
    }

    GameObject CreateUIButton(string internalName, string label, Transform parent, UnityAction onClick, bool interactable = true)
    {
        if (buttonPrefab != null)
        {
            var inst = GameObject.Instantiate(buttonPrefab, parent);
            inst.name = internalName;
            var instantiatedBtn = inst.GetComponent<Button>();
            if (instantiatedBtn != null)
            {
                instantiatedBtn.onClick.RemoveAllListeners();
                instantiatedBtn.onClick.AddListener(onClick);
                instantiatedBtn.interactable = interactable;
            }
            var t = inst.GetComponentInChildren<Text>(true);
            if (t != null) t.text = label;
            var tmp = inst.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (tmp != null) tmp.text = label;
            return inst;
        }

        // Create simple button hierarchy programmatically
        var go = new GameObject(internalName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260, 60);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.9f, 0.9f, 0.9f, 1f);
        var createdBtn = go.AddComponent<Button>();
        createdBtn.onClick.RemoveAllListeners();
        createdBtn.onClick.AddListener(onClick);
        createdBtn.interactable = interactable;

        var txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(go.transform, false);
        var txtRT = txtGO.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one; txtRT.offsetMin = Vector2.zero; txtRT.offsetMax = Vector2.zero;
        var txt = txtGO.AddComponent<Text>();
        txt.text = label;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.black;
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        return go;
    }

    public void ShowSettings()
    {
        ShowButtonsContainer(true);
        ShowOnlyPanel(settingsPanel);
    }

    public void ShowAbout()
    {
        ShowButtonsContainer(true);
        ShowOnlyPanel(aboutPanel);
    }

    // Show a lab root by index (hook to UI buttons that pass index)
    public void ShowLabByIndex(int index)
    {
        if (labRoots == null || labRoots.Length == 0)
        {
            Debug.LogWarning("MenuManager: No labRoots assigned.");
            return;
        }

        if (index < 0 || index >= labRoots.Length)
        {
            Debug.LogWarning($"MenuManager: ShowLabByIndex index out of range: {index}");
            return;
        }

        for (int i = 0; i < labRoots.Length; i++)
        {
            var go = labRoots[i];
            if (go) go.SetActive(i == index);
        }

        activeLabIndex = index;
        // Hide decorations while a lab is active
        if (decorationRoots != null)
        {
            for (int d = 0; d < decorationRoots.Length; d++) if (decorationRoots[d] != null) decorationRoots[d].SetActive(false);
        }
        // Close menu UI and resume the simulation
        HideAllPanels();
        ShowButtonsContainer(false);
        Time.timeScale = 1f;
        Debug.Log($"MenuManager: Activated lab root index {index}: {labRoots[index]?.name} and closed menu.");
    }

    // Alternate API: show by GameObject reference
    public void ShowLab(GameObject labRoot)
    {
        if (labRoots == null || labRoots.Length == 0) return;

        int found = -1;
        for (int i = 0; i < labRoots.Length; i++)
        {
            var go = labRoots[i];
            if (go == labRoot)
            {
                found = i; break;
            }
        }

        if (found >= 0) ShowLabByIndex(found);
        else Debug.LogWarning("MenuManager: labRoot not found in labRoots array.");
    }

    public GameObject GetActiveLabRoot()
    {
        if (activeLabIndex >= 0 && labRoots != null && activeLabIndex < labRoots.Length)
            return labRoots[activeLabIndex];
        return null;
    }

    // Restart: call ResetExperiment() on any child MonoBehaviour that has it.
    public void RestartCurrentLab()
    {
        var active = GetActiveLabRoot();
        if (active == null)
        {
            Debug.LogWarning("MenuManager: No active lab to restart.");
            return;
        }

        var monoBehaviours = active.GetComponentsInChildren<MonoBehaviour>(true);
        int invoked = 0;
        foreach (var mb in monoBehaviours)
        {
            if (mb == null) continue;
            var mi = mb.GetType().GetMethod("ResetExperiment", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi != null)
            {
                mi.Invoke(mb, null);
                invoked++;
                Debug.Log($"MenuManager: Invoked ResetExperiment on {mb.GetType().Name} ({mb.gameObject.name}).");
            }
        }

        if (invoked == 0)
        {
            Debug.LogWarning("MenuManager: No ResetExperiment() method found on active lab's children.");
        }
        else
        {
            // Ensure time scale is normal after restart
            Time.timeScale = 1f;
            Debug.Log("MenuManager: Restarted current lab and set Time.timeScale=1");
        }
    }
}
