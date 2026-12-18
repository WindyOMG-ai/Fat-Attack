using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    }

    private void Update()
    {
        if (gameOver && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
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
    }
}