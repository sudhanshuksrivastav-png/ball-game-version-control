using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SimpleMenuUI_Explicit : MonoBehaviour
{
    [Header("Main Menu Panel")]
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button exitButton;

    private void Start()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (replayButton != null)
            replayButton.onClick.AddListener(StartGame); // Replay loads Game too

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);
    }

    private void StartGame()
    {
        Debug.Log("Loading Game scene...");
        SceneManager.LoadScene("Game");   // <-- FIXED HERE
    }

    private void ExitGame()
    {
        Debug.Log("Exit button clicked");
        Application.Quit();
    }
}