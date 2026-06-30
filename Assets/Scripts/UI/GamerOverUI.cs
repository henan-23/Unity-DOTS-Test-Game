using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    public Image backgroundImage;
    public TextMeshProUGUI finalText;
    public Button restartButton;
    public Button mainMenuButton;

    private Coroutine showGameOverCoroutine; //

    private void Awake()
    {
        restartButton?.onClick.AddListener(() =>
        {
            SceneManager.LoadScene("GameScene");
        });
        mainMenuButton?.onClick.AddListener(() =>
        {
            SceneManager.LoadScene("MainMenuScene");
        });
    }

    private void OnEnable()
    {
        showGameOverCoroutine = StartCoroutine(ShowGameOverAnimationCoroutine());
    }

    private void OnDisable()
    {
        if (showGameOverCoroutine != null)
        {
            StopCoroutine(showGameOverCoroutine);
            showGameOverCoroutine = null;
        }
    }

    private IEnumerator ShowGameOverAnimationCoroutine()
    {
        backgroundImage.CrossFadeAlpha(1f, 0.5f, false);
        // 使用 WaitForSecondsRealtime 确保在 TimeScale=0 时也能正常播放动画
        yield return new WaitForSecondsRealtime(0.5f);
        finalText.CrossFadeAlpha(1f, 0.5f, false);
    }
}
