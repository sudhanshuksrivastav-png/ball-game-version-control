using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI levelText;

    private void Start()
    {
        int levelNumber = SceneManager.GetActiveScene().buildIndex;
        levelText.text = "Level " + levelNumber;
    }
}