using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public class InGameUI : MonoBehaviour
{
    public static InGameUI Instance;

    [Header("EXP Ball")]
    public Slider expSlider;

    [Header("Level")]
    public TextMeshProUGUI levelText;

    [Header("Enemy Count")]
    public TextMeshProUGUI enemyCountText;

    [Header("FPS")]
    public TextMeshProUGUI fpsText;
    private float _fpsTimer;
    private int _frameCount;

    [Header("暂停按钮（移动端和 PC 端通用）")]
    [SerializeField] private Button pauseButton;

    // 缓存上次的值，只在变化时更新文本
    private int _lastLevel = -1;
    private int _lastEnemyCount = -1;
    private int _lastFps = -1;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        expSlider.value = 0;
        UpdateLevelText(1);
        UpdateEnemyCount(0);

        // 暂停按钮绑定
        if (pauseButton != null)
        {
            pauseButton.onClick.AddListener(OnPauseClicked);
        }
    }

    void Update()
    {
        // PC 端保留 Escape 键暂停（使用新输入系统 API 避免依赖旧输入系统）
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            OnPauseClicked();
        }

        if (fpsText != null)
        {
            _frameCount++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer > 0.5f)
            {
                int fps = (int)(_frameCount / _fpsTimer);
                if (fps != _lastFps)
                {
                    _lastFps = fps;
                    // SetText 使用模板参数避免字符串分配
                    fpsText.SetText("FPS: {0}", fps);
                }
                _frameCount = 0;
                _fpsTimer = 0;
            }
        }
    }

    /// 暂停按钮点击回调（移动端按钮 + PC 端 Escape 键共用）
    private void OnPauseClicked()
    {
        GameUIController.Instance?.ShowPauseGameUI();
    }

    public void UpdateExpBallSlider(int expBallCollected, int NextLevelNeedExpBallValue)
    {
        float sliderValue = math.clamp((float)expBallCollected / NextLevelNeedExpBallValue, 0, 1);
        expSlider.value = sliderValue;
    }

    public void UpdateLevelText(int level)
    {
        if (levelText != null && level != _lastLevel)
        {
            _lastLevel = level;
            levelText.SetText("Lv.{0}", level);
        }
    }

    public void UpdateEnemyCount(int count)
    {
        if (enemyCountText != null && count != _lastEnemyCount)
        {
            _lastEnemyCount = count;
            enemyCountText.SetText("敌人: {0}", count);
        }
    }
}
