using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseGameUI : MonoBehaviour
{
    public TextMeshProUGUI pauseText;
    public Button resumeButton;
    public Button quitButton;

    private void Awake()
    {
        resumeButton.onClick.AddListener(ResumeGame);
        quitButton.onClick.AddListener(QuitGame);
    }

    private void OnEnable()
    {
        Time.timeScale = 0;
    }

    private void OnDisable()
    {
        Time.timeScale = 1;
    }

    private void ResumeGame()
    {
        gameObject.SetActive(false);
    }

    private void QuitGame()
    {
        GameUIController.Instance.ShowMainMenuUI();
    }
}
