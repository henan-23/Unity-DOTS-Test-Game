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
                fpsText.text = $"FPS: {(_frameCount / _fpsTimer):F0}";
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
        if (levelText != null)
        {
            levelText.text = $"Lv.{level}";
        }
    }

    public void UpdateEnemyCount(int count)
    {
        if (enemyCountText != null)
        {
            enemyCountText.text = $"敌人: {count}";
        }
    }
}
