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
    }

    void Update()
    {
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
