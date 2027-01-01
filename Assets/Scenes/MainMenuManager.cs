using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    [Header("Giao Diện Menu Chính")]
    public GameObject mainMenuPanel;
    public GameObject howToPlayPanel;

    void Start()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    public void OnClickPlayGame()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    public void OnClickToggleHowToPlay(bool show)
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(show);
    }

    public void OnClickQuitGame()
    {
        Debug.Log("Thoát game Kingside Chain!");
        Application.Quit();
    }
}
