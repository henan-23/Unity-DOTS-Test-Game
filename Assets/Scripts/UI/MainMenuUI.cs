using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    public static MainMenuUI Instance;
    public Image backgroundImage;
    public TextMeshProUGUI TitleText;
    public Button playButton;
    public Button quitButton;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        playButton.onClick.AddListener(() =>
        {
            // 确保 "GameScene" 已经加入到 Build Settings 中
            SceneManager.LoadScene("GameScene");
        });
        quitButton.onClick.AddListener(() =>
        {
#if UNITY_EDITOR
            // 在编辑器模式下退出运行
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }
}
