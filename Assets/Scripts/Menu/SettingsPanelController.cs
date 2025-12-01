using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Builds three sliders under a settings parent at runtime and wires them to AudioMixerController
public class SettingsPanelController : MonoBehaviour
{
    public RectTransform settingsParent; // assign the content container inside settings panel
    public AudioMixerController audioController; // assign in inspector or will try to find

    [Tooltip("Optional prefab for a slider row with a Text/TMP and Slider. If empty, rows are created at runtime.")]
    public GameObject sliderRowPrefab;

    [Tooltip("Vertical offset applied to each slider row (local Y). Each subsequent row will be lowered by this amount.")]
    public float sliderRowVerticalOffset = 0.3f;

    void Start()
    {
        if (audioController == null)
        {
            audioController = FindObjectOfType<AudioMixerController>();
        }

        if (audioController != null)
        {
            audioController.LoadSaved();
        }

        if (settingsParent == null)
        {
            Debug.LogWarning("SettingsPanelController: settingsParent is not set.");
            return;
        }

        // Create three sliders (short Ukrainian labels): Музика, Голоси, СФХ
        CreateSliderRow("Фонова музика", "MM_MusicVolume", audioController != null ? GetMusicValue() : 1f, v => { if (audioController != null) audioController.SetMusicVolume(v); }, 0);
        CreateSliderRow("Голосовий супровід", "MM_VoiceVolume", audioController != null ? GetVoiceValue() : 1f, v => { if (audioController != null) audioController.SetVoiceVolume(v); }, 1);
        CreateSliderRow("Звукові ефекти", "MM_SFXVolume", audioController != null ? GetSFXValue() : 1f, v => { if (audioController != null) audioController.SetSFXVolume(v); }, 2);
    }

    float GetMusicValue() => PlayerPrefs.GetFloat("MM_MusicVolume", 1f);
    float GetVoiceValue() => PlayerPrefs.GetFloat("MM_VoiceVolume", 1f);
    float GetSFXValue() => PlayerPrefs.GetFloat("MM_SFXVolume", 1f);

    void CreateSliderRow(string label, string prefKey, float initialValue, System.Action<float> onChanged, int index)
    {
        GameObject row = null;

        if (sliderRowPrefab != null)
        {
            row = Instantiate(sliderRowPrefab, settingsParent);

            // Try to update any label inside the prefab (Text or TMP)
            var tmp = row.GetComponentInChildren<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = label;
            }
            else
            {
                var txt = row.GetComponentInChildren<Text>();
                if (txt != null) txt.text = label;
            }

            // Apply vertical offset per index
            var lp = row.transform.localPosition;
            lp.y = lp.y - sliderRowVerticalOffset * index;
            row.transform.localPosition = lp;
        }
        else
        {
            row = new GameObject("SliderRow_" + label);
            row.transform.SetParent(settingsParent, false);

            var rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 30);
            // Apply vertical offset so each row is lowered by sliderRowVerticalOffset * index
            var pos = row.transform.localPosition;
            pos.y = pos.y - sliderRowVerticalOffset * index;
            row.transform.localPosition = pos;

            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;
            layout.spacing = 8f;

            // Label
            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(row.transform, false);
            var lblRT = labelGO.AddComponent<RectTransform>();
            lblRT.sizeDelta = new Vector2(160, 30);
            var txt = labelGO.AddComponent<Text>();
            txt.text = label;
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.alignment = TextAnchor.MiddleLeft;

            // Slider
            var sliderGO = new GameObject("Slider");
            sliderGO.transform.SetParent(row.transform, false);
            var sRT = sliderGO.AddComponent<RectTransform>();
            sRT.sizeDelta = new Vector2(200, 20);
            var slider = sliderGO.AddComponent<Slider>();

            // Minimal visuals for slider: background and fill
            var background = new GameObject("Background");
            background.transform.SetParent(sliderGO.transform, false);
            var bgImage = background.AddComponent<Image>();
            bgImage.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            var bgRT = background.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.25f);
            bgRT.anchorMax = new Vector2(1f, 0.75f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0f);
            faRT.anchorMax = new Vector2(1f, 1f);
            faRT.offsetMin = new Vector2(5, 5);
            faRT.offsetMax = new Vector2(-5, -5);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.3f, 0.6f, 1f, 0.9f);
            var fillRT = fill.GetComponent<RectTransform>();
            fillRT.anchorMin = new Vector2(0f, 0f);
            fillRT.anchorMax = new Vector2(1f, 1f);
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;

            slider.fillRect = fillRT;
            slider.targetGraphic = bgImage;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = initialValue;

            slider.onValueChanged.AddListener(v => onChanged(v));

            return;
        }

        // If prefab used, try to find Slider component inside and set it up
        var s = row.GetComponentInChildren<Slider>();
        if (s != null)
        {
            s.minValue = 0f;
            s.maxValue = 1f;
            s.wholeNumbers = false;
            s.value = initialValue;
            s.onValueChanged.AddListener(v => onChanged(v));
        }
    }
}
