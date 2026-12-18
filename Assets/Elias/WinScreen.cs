using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WinScreen : MonoBehaviour
{
    [Header("UI")]
    public GameObject winPanel;
    public TextMeshProUGUI winnerText;

    private bool gameOver = false;

    private void Start()
    {
        if (winPanel != null)
            winPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (gameOver && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void ShowWinner(string playerName)
    {
        if (gameOver) return;
        gameOver = true;

        if (winPanel != null)
            winPanel.SetActive(true);

        if (winnerText != null)
            winnerText.text = playerName + " Wins!";

        Time.timeScale = 0f;
    }
}