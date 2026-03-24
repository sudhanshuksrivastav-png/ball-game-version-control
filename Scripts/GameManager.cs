using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public int coinScore = 0;
    public TextMeshProUGUI scoreText;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void Start()
    {
        UpdateScoreText();
    }

    public void AddCoin()
    {
        coinScore++;
        UpdateScoreText();
        Debug.Log("Coins: " + coinScore);
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = "Coins: " + coinScore;
        }
    }
}