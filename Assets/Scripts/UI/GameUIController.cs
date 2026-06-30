using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUIController : MonoBehaviour
{
    public static GameUIController Instance;
    public GameOverUI gameOverUI;
    public InGameUI inGameUI;
    public PauseGameUI pauseGameUI;
    public LevelUpUI levelUpUI;

    private void Awake()
    {
        Instance = this;
        inGameUI.transform.SetAsFirstSibling();
    }

    // 暂停操作已改为由 InGameUI 上的暂停按钮触发，不再依赖键盘 Escape 键
    // PC 端仍可通过键盘快捷键暂停，由 InGameUI 处理

    public void ShowGameOverUI()
    {
        gameOverUI.gameObject.SetActive(true);
    }

    public void ShowMainMenuUI()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenuScene");
    }

    public void ShowPauseGameUI()
    {
        pauseGameUI.gameObject.SetActive(!pauseGameUI.gameObject.activeSelf);
    }

    public void ShowLevelUpUI()
    {
        if (levelUpUI != null)
        {
            levelUpUI.gameObject.SetActive(true);
        }
    }

    public void HideLevelUpUI()
    {
        if (levelUpUI != null)
        {
            levelUpUI.gameObject.SetActive(false);
        }
    }

    private void SetEcsEnabled(bool shouldEnable)
    {
        var defaultWorld = World.DefaultGameObjectInjectionWorld;
        if (defaultWorld == null)
            return;
        var initializationSystemGroup =
            defaultWorld.GetExistingSystemManaged<InitializationSystemGroup>();
        initializationSystemGroup.Enabled = shouldEnable;

        var simulationSystemGroup = defaultWorld.GetExistingSystemManaged<SimulationSystemGroup>();
        simulationSystemGroup.Enabled = shouldEnable;
    }
}
