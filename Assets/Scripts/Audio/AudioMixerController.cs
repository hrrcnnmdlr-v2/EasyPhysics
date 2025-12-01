using UnityEngine;
using UnityEngine.Audio;

public class AudioMixerController : MonoBehaviour
{
    public AudioMixer mixer;
    public string masterExposedName = "MasterVolume"; // expose in mixer
    public string musicExposedName = "MusicVolume";
    public string voiceExposedName = "VoiceVolume";
    public string sfxExposedName = "SFXVolume";

    public void SetMasterVolume(float linear01)
    {
        float v = Mathf.Clamp01(linear01);
        // convert linear 0..1 to dB
        float dB = (v <= 0f) ? -80f : Mathf.Log10(v) * 20f;
        if (mixer != null) mixer.SetFloat(masterExposedName, dB);
        PlayerPrefs.SetFloat("MM_MasterVolume", v);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float linear01)
    {
        float v = Mathf.Clamp01(linear01);
        float dB = (v <= 0f) ? -80f : Mathf.Log10(v) * 20f;
        if (mixer != null) mixer.SetFloat(musicExposedName, dB);
        PlayerPrefs.SetFloat("MM_MusicVolume", v);
        PlayerPrefs.Save();
    }

    public void SetVoiceVolume(float linear01)
    {
        float v = Mathf.Clamp01(linear01);
        float dB = (v <= 0f) ? -80f : Mathf.Log10(v) * 20f;
        if (mixer != null) mixer.SetFloat(voiceExposedName, dB);
        PlayerPrefs.SetFloat("MM_VoiceVolume", v);
        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float linear01)
    {
        float v = Mathf.Clamp01(linear01);
        float dB = (v <= 0f) ? -80f : Mathf.Log10(v) * 20f;
        if (mixer != null) mixer.SetFloat(sfxExposedName, dB);
        PlayerPrefs.SetFloat("MM_SFXVolume", v);
        PlayerPrefs.Save();
    }

    public void LoadSaved()
    {
        float v = PlayerPrefs.GetFloat("MM_MasterVolume", 1f);
        SetMasterVolume(v);
        float mv = PlayerPrefs.GetFloat("MM_MusicVolume", 1f);
        SetMusicVolume(mv);
        float vv = PlayerPrefs.GetFloat("MM_VoiceVolume", 1f);
        SetVoiceVolume(vv);
        float sv = PlayerPrefs.GetFloat("MM_SFXVolume", 1f);
        SetSFXVolume(sv);
    }
}
