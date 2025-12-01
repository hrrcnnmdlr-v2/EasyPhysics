using UnityEngine;

/// <summary>
/// Простий контролер вкладок: масив панелей, виклик ShowTab(index).
/// </summary>
public class TabSwitcher : MonoBehaviour
{
    public GameObject[] tabs; // присвойте панелі інспектором

    public void ShowTab(int index)
    {
        if (tabs == null || tabs.Length == 0) return;
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].SetActive(i == index);
    }
}
