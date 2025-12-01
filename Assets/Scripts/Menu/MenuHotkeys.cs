using UnityEngine;

// Runtime helper: allow keyboard keys to resume or toggle pause overlay.
// Useful during Editor testing when UI interaction is blocked.
[RequireComponent(typeof(MenuManager))]
public class MenuHotkeys : MonoBehaviour
{
    public KeyCode resumeKey = KeyCode.Escape;
    public KeyCode togglePauseKey = KeyCode.M;

    MenuManager menuManager;

    void Awake()
    {
        menuManager = GetComponent<MenuManager>();
        if (menuManager == null)
        {
            Debug.LogWarning("MenuHotkeys: MenuManager not found on the same GameObject.");
        }
    }

    void Update()
    {
        if (menuManager == null) return;

        if (Input.GetKeyDown(resumeKey))
        {
            menuManager.Resume();
            Debug.Log("MenuHotkeys: Resume key pressed; calling Resume().");
        }

        if (Input.GetKeyDown(togglePauseKey))
        {
            // Toggle pause overlay
            var pausePanel = menuManager.pausePanel;
            if (pausePanel != null)
            {
                if (pausePanel.activeSelf) menuManager.Resume();
                else menuManager.ShowPauseOverlay();
            }
        }
    }
}
