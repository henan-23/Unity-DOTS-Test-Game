using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

/// 伤害数字浮动显示管理器
/// 支持4段伤害等级、防重叠、密集合并、每次伤害随机微变化
public class DamageNumberManager : MonoBehaviour
{
    public static DamageNumberManager Instance { get; private set; }

    #region 伤害动画类型

    public enum DamageAnimType
    {
        Normal, // 小字体快速上飘淡出
        PunchScale, // 弹跳缩放 + 上飘
        ShakeAndFloat, // 震动 + 大字体 + 慢飘
        CriticalExplosion, // 爆炸缩放 + 颜色闪烁
    }

    #endregion

    #region 伤害等级配置

    [Serializable]
    public class DamageTierConfig
    {
        [Tooltip("伤害 >= 此值时使用本等级")]
        public int damageThreshold;
        public Color color = Color.white;

        [Tooltip("字体大小倍率（基于 baseFontSize）")]
        public float fontSizeMultiplier = 1f;

        [Tooltip("缩放倍率")]
        public float scaleMultiplier = 1f;

        [Tooltip("浮动高度倍率")]
        public float floatHeightMultiplier = 1f;
        public DamageAnimType animationType = DamageAnimType.Normal;
    }

    #endregion

    #region 序列化字段

    [Header("预制体 & 池")]
    [SerializeField]
    private GameObject damageTextPrefab;

    [SerializeField]
    private int initialPoolSize = 30;

    [Header("基础参数")]
    [Tooltip("基础字体大小，各等级在此基础上乘以倍率")]
    [SerializeField]
    private float baseFontSize = 36f;

    [Tooltip("基础浮动高度")]
    [SerializeField]
    private float baseFloatHeight = 60f;

    [Tooltip("动画总时长")]
    [SerializeField]
    private float animDuration = 0.8f;

    [Header("玩家伤害效果 (受到伤害)")]
    [Tooltip("玩家受到伤害时的字体大小")]
    [SerializeField]
    private float playerFontSize = 60f;

    [Tooltip("玩家受到伤害时的字体颜色")]
    [SerializeField]
    private Color playerDamageColor = Color.red;

    [Tooltip("玩家受到伤害时的初始缩放比例")]
    [SerializeField]
    private float playerInitialScale = 1.5f;

    [Tooltip("震动持续时间")]
    [SerializeField]
    private float playerShakeDuration = 0.5f;

    [Tooltip("震动强度")]
    [SerializeField]
    private float playerShakeStrength = 30f;

    [Tooltip("震动频率")]
    [SerializeField]
    private int playerShakeVibrato = 10;

    [Tooltip("向上漂浮的高度")]
    [SerializeField]
    private float playerFloatHeight = 120f;

    [Tooltip("漂浮持续时间")]
    [SerializeField]
    private float playerFloatDuration = 0.8f;

    [Tooltip("颜色闪烁持续时间")]
    [SerializeField]
    private float playerColorFlashDuration = 0.2f;

    [Tooltip("开始淡出的延迟时间")]
    [SerializeField]
    private float playerFadeDelay = 0.2f;

    [Tooltip("淡出持续时间")]
    [SerializeField]
    private float playerFadeDuration = 0.3f;

    [Header("回血效果")]
    [Tooltip("回血数字颜色")]
    [SerializeField]
    private Color healColor = new Color(0.29f, 1f, 0.5f); // #4AFF7F

    [Tooltip("回血数字上飘高度")]
    [SerializeField]
    private float healFloatHeight = 50f;

    [Tooltip("回血动画时长")]
    [SerializeField]
    private float healAnimDuration = 0.8f;

    [Header("回血数值缩放配置")]
    [Tooltip("最小回血量（对应最小尺寸）")]
    [SerializeField]
    private int healMinAmount = 5;

    [Tooltip("最大回血量（对应最大尺寸）")]
    [SerializeField]
    private int healMaxAmount = 50;

    [Tooltip("最小回血量的字体大小")]
    [SerializeField]
    private float healMinFontSize = 32f;

    [Tooltip("最大回血量的字体大小")]
    [SerializeField]
    private float healMaxFontSize = 60f;

    [Tooltip("最小回血量的缩放比例")]
    [SerializeField]
    private float healMinScale = 0.8f;

    [Tooltip("最大回血量的缩放比例")]
    [SerializeField]
    private float healMaxScale = 1.5f;

    [Header("敌人伤害等级（按伤害从高到低排列）")]
    [SerializeField]
    private DamageTierConfig[] damageTiers = new DamageTierConfig[]
    {
        new()
        {
            damageThreshold = 100,
            color = new Color(1f, 0.1f, 0.1f),
            fontSizeMultiplier = 2.0f,
            scaleMultiplier = 1.8f,
            floatHeightMultiplier = 1.6f,
            animationType = DamageAnimType.CriticalExplosion,
        },
        new()
        {
            damageThreshold = 50,
            color = new Color(1f, 0.5f, 0.1f),
            fontSizeMultiplier = 1.5f,
            scaleMultiplier = 1.4f,
            floatHeightMultiplier = 1.3f,
            animationType = DamageAnimType.ShakeAndFloat,
        },
        new()
        {
            damageThreshold = 20,
            color = new Color(1f, 0.8f, 0.2f),
            fontSizeMultiplier = 1.2f,
            scaleMultiplier = 1.2f,
            floatHeightMultiplier = 1.1f,
            animationType = DamageAnimType.PunchScale,
        },
        new()
        {
            damageThreshold = 0,
            color = new Color(1f, 0.95f, 0.4f),
            fontSizeMultiplier = 1.0f,
            scaleMultiplier = 1.0f,
            floatHeightMultiplier = 1.0f,
            animationType = DamageAnimType.Normal,
        },
    };

    [Header("性能限制")]
    [SerializeField] private int maxNumbersPerFrame = 12;

    [Header("防重叠")]
    [Tooltip("检测半径（屏幕像素），此范围内的文本视为重叠")]
    [SerializeField]
    private float overlapRadius = 40f;

    [Tooltip("螺旋偏移步进距离")]
    [SerializeField]
    private float spiralStep = 25f;

    [Tooltip("同区域文本超过此数量时切换为精简模式")]
    [SerializeField]
    private int compactThreshold = 6;

    [Tooltip("活跃文本记录保留时长（秒）")]
    [SerializeField]
    private float activeTextLifetime = 0.6f;

    [Header("随机微变化")]
    [Tooltip("颜色 Hue 随机偏移范围（0~1）")]
    [SerializeField]
    private float hueRandomRange = 0.03f;

    [Tooltip("大小随机浮动范围（±百分比）")]
    [SerializeField]
    private float sizeRandomRange = 0.1f;

    #endregion

    #region 私有字段

    private Canvas _canvas;
    private Camera _mainCamera;
    private RectTransform _canvasRect;
    private RectTransform _enemyLayer;
    private RectTransform _playerLayer;
    private RectTransform _healLayer;
    private readonly Queue<TextMeshProUGUI> _pool = new();

    private EntityManager _entityManager;
    private EntityQuery _eventQuery;
    private bool _ecsInitialized;

    // 活跃文本位置追踪，用于防重叠
    private struct ActiveTextRecord
    {
        public Vector2 ScreenPos;
        public float SpawnTime;
        public int AreaKey;
    }

    private readonly List<ActiveTextRecord> _activeTexts = new(64);

    // 每个区域的活跃文本计数，用 O(1) 查询替代 O(n) 遍历
    private readonly Dictionary<int, int> _areaActiveCount = new(32);

    // 当前帧同位置的累积计数，用于精简模式判定
    private readonly Dictionary<int, int> _frameAreaCounts = new(16);
    private readonly Dictionary<int, int> _frameAreaDamageSum = new(16);

    #endregion

    #region 生命周期

    private void Awake()
    {
        Instance = this;

        _canvas = GetComponent<Canvas>();
        if (_canvas == null)
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        _canvasRect = _canvas.GetComponent<RectTransform>();

        _enemyLayer = CreateLayer("EnemyLayer");
        _playerLayer = CreateLayer("PlayerLayer");
        _healLayer = CreateLayer("HealLayer");

        for (int i = 0; i < initialPoolSize; i++)
        {
            var textObj = CreateTextInstance();
            textObj.gameObject.SetActive(false);
            _pool.Enqueue(textObj);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (_mainCamera == null)
            _mainCamera = Camera.main;
        if (_mainCamera == null)
            return;

        CleanExpiredRecords();

        TryInitializeECS();
        if (_ecsInitialized)
            ConsumeEvents();
    }

    #endregion

    #region ECS 交互

    private void TryInitializeECS()
    {
        if (_ecsInitialized)
            return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
            return;

        _entityManager = world.EntityManager;
        _eventQuery = _entityManager.CreateEntityQuery(typeof(DamageEvent));
        _ecsInitialized = true;
    }

    /// 从 ECS buffer 中读取本帧伤害事件
    private void ConsumeEvents()
    {
        if (_eventQuery.IsEmpty)
            return;

        var entity = _eventQuery.GetSingletonEntity();
        var buffer = _entityManager.GetBuffer<DamageEvent>(entity, true);

        if (buffer.Length == 0)
            return;

        _frameAreaCounts.Clear();
        _frameAreaDamageSum.Clear();

        // 第一遍：统计每个区域的文本数量和伤害总和（用 _areaActiveCount O(1) 查询替代遍历）
        for (int i = 0; i < buffer.Length; i++)
        {
            var evt = buffer[i];
            if (evt.IsPlayerDamage)
                continue;

            var screenPos = _mainCamera.WorldToScreenPoint(
                new Vector3(evt.WorldPosition.x, evt.WorldPosition.y, evt.WorldPosition.z)
            );
            if (screenPos.z < 0)
                continue;

            int areaKey = GetAreaKey(screenPos);

            if (!_frameAreaCounts.ContainsKey(areaKey))
            {
                _areaActiveCount.TryGetValue(areaKey, out int existingInArea);
                _frameAreaCounts[areaKey] = existingInArea;
                _frameAreaDamageSum[areaKey] = 0;
            }

            _frameAreaCounts[areaKey]++;
            _frameAreaDamageSum[areaKey] += evt.Damage;
        }

        // 跟踪已合并的区域
        HashSet<int> compactedAreas = null;
        int spawnedThisFrame = 0;

        for (int i = 0; i < buffer.Length; i++)
        {
            var evt = buffer[i];

            // 回血事件走独立显示（不受上限限制）
            if (evt.IsHeal)
            {
                SpawnHealText(evt.Damage, evt.WorldPosition);
                continue;
            }

            if (evt.IsPlayerDamage)
            {
                SpawnPlayerDamageText(evt.Damage, evt.WorldPosition);
                continue;
            }

            // P0: 每帧显示上限
            if (spawnedThisFrame >= maxNumbersPerFrame)
                continue;

            var screenPos = _mainCamera.WorldToScreenPoint(
                new Vector3(evt.WorldPosition.x, evt.WorldPosition.y, evt.WorldPosition.z)
            );
            if (screenPos.z < 0)
                continue;

            int areaKey = GetAreaKey(screenPos);

            // 密集区域合并显示
            if (_frameAreaCounts.TryGetValue(areaKey, out int count) && count >= compactThreshold)
            {
                compactedAreas ??= new HashSet<int>(4);
                if (compactedAreas.Add(areaKey))
                {
                    SpawnCompactDamageText(
                        _frameAreaDamageSum[areaKey],
                        _frameAreaCounts[areaKey],
                        evt.WorldPosition
                    );
                    spawnedThisFrame++;
                }
                continue;
            }

            SpawnEnemyDamageText(evt.Damage, evt.WorldPosition);
            spawnedThisFrame++;
        }
    }

    #endregion

    #region 回血文本

    private void SpawnHealText(int healAmount, float3 worldPos)
    {
        var screenPos = _mainCamera.WorldToScreenPoint(
            new Vector3(worldPos.x, worldPos.y, worldPos.z)
        );
        if (screenPos.z < 0)
            return;

        var text = GetFromPool();
        text.gameObject.SetActive(true);
        text.transform.SetParent(_healLayer, false);
        text.transform.SetAsLastSibling();

        text.text = $"+{healAmount}";
        text.color = healColor;
        text.alpha = 1f;

        // 计算插值进度 t (0~1)
        float t = Mathf.InverseLerp(healMinAmount, healMaxAmount, healAmount);

        // 根据 t 计算字体大小和目标缩放
        float finalFontSize = Mathf.Lerp(healMinFontSize, healMaxFontSize, t);
        float targetScale = Mathf.Lerp(healMinScale, healMaxScale, t);

        text.fontSize = finalFontSize;
        text.transform.localScale = Vector3.one * 0.5f; // 初始缩放设小一点，便于弹出效果
        text.transform.localRotation = Quaternion.identity;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            new Vector2(screenPos.x, screenPos.y),
            null,
            out var localPos
        );
        var rt = text.rectTransform;
        rt.anchoredPosition = localPos;

        Sequence seq = DOTween.Sequence();
        seq.SetTarget(text.gameObject);

        // 从小弹出到正常大小 (使用 targetScale)
        seq.Append(text.transform.DOScale(targetScale * 1.2f, 0.15f).SetEase(Ease.OutBack));
        seq.Append(text.transform.DOScale(targetScale, 0.08f).SetEase(Ease.InOutSine));

        // 缓慢上飘
        seq.Insert(
            0f,
            rt.DOAnchorPosY(localPos.y + healFloatHeight, healAnimDuration).SetEase(Ease.OutCubic)
        );

        // 后半段淡出
        seq.Insert(healAnimDuration * 0.5f, text.DOFade(0f, healAnimDuration * 0.5f));

        seq.OnComplete(() => ReturnToPool(text));
    }

    #endregion

    #region 文本生成

    private void SpawnPlayerDamageText(int damage, float3 worldPos)
    {
        var screenPos = _mainCamera.WorldToScreenPoint(
            new Vector3(worldPos.x, worldPos.y, worldPos.z)
        );
        if (screenPos.z < 0)
            return;

        var text = GetFromPool();
        text.gameObject.SetActive(true);
        text.transform.SetParent(_playerLayer, false);
        text.transform.SetAsLastSibling();

        text.text = damage.ToString();
        text.color = Color.white;
        text.alpha = 1f;
        text.fontSize = playerFontSize;
        text.transform.localScale = Vector3.one * playerInitialScale;
        text.transform.localRotation = Quaternion.identity;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            new Vector2(screenPos.x, screenPos.y),
            null,
            out var localPos
        );
        var rt = text.rectTransform;
        rt.anchoredPosition = localPos;

        Sequence seq = DOTween.Sequence();
        seq.SetTarget(text.gameObject);

        // 震动 + 向上飘
        seq.Append(
                rt.DOShakeAnchorPos(
                    playerShakeDuration,
                    strength: playerShakeStrength,
                    vibrato: playerShakeVibrato,
                    randomness: 90,
                    snapping: false
                )
            )
            .Join(
                rt.DOAnchorPosY(localPos.y + playerFloatHeight, playerFloatDuration)
                    .SetEase(Ease.OutBack)
            );

        seq.Join(text.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBounce));
        seq.Join(text.DOColor(playerDamageColor, playerColorFlashDuration));

        seq.AppendInterval(playerFadeDelay);
        seq.Append(text.DOFade(0f, playerFadeDuration));

        seq.OnComplete(() => ReturnToPool(text));
    }

    private void SpawnEnemyDamageText(int damage, float3 worldPos)
    {
        var screenPos = _mainCamera.WorldToScreenPoint(
            new Vector3(worldPos.x, worldPos.y, worldPos.z)
        );
        if (screenPos.z < 0)
            return;

        Vector2 screenPos2D = new Vector2(screenPos.x, screenPos.y);

        // 确定伤害等级
        var tier = GetDamageTier(damage);

        // 随机微变化
        Color finalColor = RandomizeColor(tier.color);
        float finalFontSize =
            baseFontSize
            * tier.fontSizeMultiplier
            * UnityEngine.Random.Range(1f - sizeRandomRange, 1f + sizeRandomRange);
        float finalFloatHeight = baseFloatHeight * tier.floatHeightMultiplier;
        float finalScale = tier.scaleMultiplier;

        // 防重叠偏移
        Vector2 offset = CalculateAntiOverlapOffset(screenPos2D);
        screenPos2D += offset;

        // 记录活跃文本并更新区域计数
        int areaKey = GetAreaKey(new Vector3(screenPos2D.x, screenPos2D.y, 0));
        _activeTexts.Add(new ActiveTextRecord { ScreenPos = screenPos2D, SpawnTime = Time.time, AreaKey = areaKey });
        _areaActiveCount[areaKey] = _areaActiveCount.TryGetValue(areaKey, out int c) ? c + 1 : 1;

        var text = GetFromPool();
        text.gameObject.SetActive(true);
        text.transform.SetParent(_enemyLayer, false);
        text.transform.SetAsLastSibling();

        text.text = damage.ToString();
        text.color = finalColor;
        text.alpha = 1f;
        text.fontSize = finalFontSize;
        text.transform.localScale = Vector3.one;
        text.transform.localRotation = Quaternion.identity;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            screenPos2D,
            null,
            out var localPos
        );
        var rt = text.rectTransform;
        rt.anchoredPosition = localPos;

        // 随机上飘角度
        float randomAngle = UnityEngine.Random.Range(-30f, 30f);
        float radians = randomAngle * Mathf.Deg2Rad;
        float targetX = localPos.x + Mathf.Sin(radians) * finalFloatHeight * 0.5f;
        float targetY = localPos.y + finalFloatHeight;

        ApplyEnemyAnimation(
            text,
            rt,
            localPos,
            targetX,
            targetY,
            finalScale,
            finalColor,
            tier.animationType
        );
    }

    /// 密集区域精简模式：显示合并伤害
    private void SpawnCompactDamageText(int totalDamage, int hitCount, float3 worldPos)
    {
        var screenPos = _mainCamera.WorldToScreenPoint(
            new Vector3(worldPos.x, worldPos.y, worldPos.z)
        );
        if (screenPos.z < 0)
            return;

        Vector2 screenPos2D = new Vector2(screenPos.x, screenPos.y);

        int areaKey = GetAreaKey(screenPos);
        _activeTexts.Add(new ActiveTextRecord { ScreenPos = screenPos2D, SpawnTime = Time.time, AreaKey = areaKey });
        _areaActiveCount[areaKey] = _areaActiveCount.TryGetValue(areaKey, out int c) ? c + 1 : 1;

        var text = GetFromPool();
        text.gameObject.SetActive(true);
        text.transform.SetParent(_enemyLayer, false);
        text.transform.SetAsLastSibling();

        // 合并格式：总伤害 x命中数
        text.text = $"{totalDamage} <size=60%>x{hitCount}</size>";

        var tier = GetDamageTier(totalDamage / hitCount);
        Color compactColor = tier.color;
        // 合并模式颜色稍亮
        compactColor = Color.Lerp(compactColor, Color.white, 0.3f);

        text.color = compactColor;
        text.alpha = 1f;
        text.fontSize = baseFontSize * 1.6f;
        text.transform.localScale = Vector3.one;
        text.transform.localRotation = Quaternion.identity;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            screenPos2D,
            null,
            out var localPos
        );
        var rt = text.rectTransform;
        rt.anchoredPosition = localPos;

        float floatH = baseFloatHeight * 1.4f;

        Sequence seq = DOTween.Sequence();
        seq.SetTarget(text.gameObject);

        // 合并文本用爆裂缩放效果
        text.transform.localScale = Vector3.one * 0.5f;
        seq.Append(text.transform.DOScale(1.6f, 0.12f).SetEase(Ease.OutBack));
        seq.Append(text.transform.DOScale(1.2f, 0.1f).SetEase(Ease.InOutSine));

        seq.Insert(0f, rt.DOAnchorPosY(localPos.y + floatH, animDuration).SetEase(Ease.OutCubic));

        seq.Insert(animDuration * 0.55f, text.DOFade(0f, animDuration * 0.45f));

        seq.OnComplete(() => ReturnToPool(text));
    }

    #endregion

    #region 4种敌人伤害动画

    private void ApplyEnemyAnimation(
        TextMeshProUGUI text,
        RectTransform rt,
        Vector2 localPos,
        float targetX,
        float targetY,
        float scale,
        Color color,
        DamageAnimType animType
    )
    {
        Sequence seq = DOTween.Sequence();
        seq.SetTarget(text.gameObject);

        switch (animType)
        {
            case DamageAnimType.Normal:
                AnimNormal(seq, text, rt, localPos, targetX, targetY);
                break;
            case DamageAnimType.PunchScale:
                AnimPunchScale(seq, text, rt, localPos, targetX, targetY, scale);
                break;
            case DamageAnimType.ShakeAndFloat:
                AnimShakeAndFloat(seq, text, rt, localPos, targetX, targetY, scale, color);
                break;
            case DamageAnimType.CriticalExplosion:
                AnimCriticalExplosion(seq, text, rt, localPos, targetX, targetY, scale, color);
                break;
        }

        seq.OnComplete(() => ReturnToPool(text));
    }

    /// 低伤害：小字体快速上飘淡出
    private void AnimNormal(
        Sequence seq,
        TextMeshProUGUI text,
        RectTransform rt,
        Vector2 localPos,
        float targetX,
        float targetY
    )
    {
        float dur = animDuration * 0.7f;

        seq.Insert(0f, rt.DOAnchorPos(new Vector2(targetX, targetY), dur).SetEase(Ease.OutQuad));
        seq.Insert(dur * 0.4f, text.DOFade(0f, dur * 0.6f));
    }

    /// 中伤害：弹跳缩放 + 上飘
    private void AnimPunchScale(
        Sequence seq,
        TextMeshProUGUI text,
        RectTransform rt,
        Vector2 localPos,
        float targetX,
        float targetY,
        float scale
    )
    {
        text.transform.localScale = Vector3.one * 0.6f;

        seq.Append(text.transform.DOScale(scale, 0.12f).SetEase(Ease.OutBack));
        seq.Append(text.transform.DOScale(1f, 0.08f).SetEase(Ease.InOutSine));

        seq.Insert(
            0f,
            rt.DOAnchorPos(new Vector2(targetX, targetY), animDuration).SetEase(Ease.OutQuad)
        );
        seq.Insert(animDuration * 0.55f, text.DOFade(0f, animDuration * 0.45f));
    }

    /// 高伤害：震动 + 大字体 + 慢飘
    private void AnimShakeAndFloat(
        Sequence seq,
        TextMeshProUGUI text,
        RectTransform rt,
        Vector2 localPos,
        float targetX,
        float targetY,
        float scale,
        Color color
    )
    {
        text.transform.localScale = Vector3.one * scale;

        // 短暂震动
        seq.Append(
            rt.DOShakeAnchorPos(0.2f, strength: 15f, vibrato: 8, randomness: 90, snapping: false)
        );

        // 缩放回弹
        seq.Join(text.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBounce));

        // 慢飘
        float slowDur = animDuration * 1.2f;
        seq.Insert(
            0f,
            rt.DOAnchorPosY(localPos.y + (targetY - localPos.y) * 1.3f, slowDur)
                .SetEase(Ease.OutCubic)
        );
        seq.Insert(0f, rt.DOAnchorPosX(targetX, slowDur).SetEase(Ease.OutQuad));

        seq.Insert(slowDur * 0.6f, text.DOFade(0f, slowDur * 0.4f));
    }

    /// 超高伤害：爆炸缩放 + 颜色闪烁
    private void AnimCriticalExplosion(
        Sequence seq,
        TextMeshProUGUI text,
        RectTransform rt,
        Vector2 localPos,
        float targetX,
        float targetY,
        float scale,
        Color color
    )
    {
        // 从超大缩进
        text.transform.localScale = Vector3.one * (scale * 1.5f);
        text.color = Color.white;

        // 爆炸缩放
        seq.Append(text.transform.DOScale(scale * 1.8f, 0.08f).SetEase(Ease.OutFlash));
        seq.Append(text.transform.DOScale(scale, 0.15f).SetEase(Ease.OutBounce));

        // 颜色闪烁 白 -> 红 -> 原色
        seq.Insert(0f, text.DOColor(Color.red, 0.1f));
        seq.Insert(0.1f, text.DOColor(color, 0.15f));

        // 震动
        seq.Insert(
            0f,
            rt.DOShakeAnchorPos(0.25f, strength: 20f, vibrato: 12, randomness: 90, snapping: false)
        );

        // 上飘
        float dur = animDuration * 1.4f;
        seq.Insert(
            0.1f,
            rt.DOAnchorPosY(localPos.y + (targetY - localPos.y) * 1.5f, dur).SetEase(Ease.OutCubic)
        );
        seq.Insert(0.1f, rt.DOAnchorPosX(targetX, dur).SetEase(Ease.OutQuad));

        // 缓慢缩小 + 淡出
        seq.Insert(0.25f, text.transform.DOScale(0.8f, dur * 0.7f).SetEase(Ease.InQuad));
        seq.Insert(dur * 0.5f, text.DOFade(0f, dur * 0.5f));
    }

    #endregion

    #region 防重叠逻辑

    /// 将屏幕坐标映射到网格 key，用于快速区域判定
    private int GetAreaKey(Vector3 screenPos)
    {
        int gx = Mathf.FloorToInt(screenPos.x / (overlapRadius * 2f));
        int gy = Mathf.FloorToInt(screenPos.y / (overlapRadius * 2f));
        return gx * 10000 + gy;
    }

    /// 统计指定位置附近的活跃文本数量（O(1) 字典查询）
    private int CountActiveInArea(Vector2 pos)
    {
        int areaKey = GetAreaKey(new Vector3(pos.x, pos.y, 0));
        _areaActiveCount.TryGetValue(areaKey, out int count);
        return count;
    }

    /// 计算防重叠的螺旋偏移
    private Vector2 CalculateAntiOverlapOffset(Vector2 screenPos)
    {
        int nearbyCount = CountActiveInArea(screenPos);
        if (nearbyCount == 0)
            return Vector2.zero;

        // 黄金角螺旋偏移，每个后续文本沿不同方向分散
        float angle = nearbyCount * 137.508f * Mathf.Deg2Rad;
        float distance = spiralStep * Mathf.Sqrt(nearbyCount);
        return new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);
    }

    /// 清理过期的活跃文本记录（SwapBack 避免内存移动，并重建区域计数）
    private void CleanExpiredRecords()
    {
        float threshold = Time.time - activeTextLifetime;
        bool anyRemoved = false;
        for (int i = _activeTexts.Count - 1; i >= 0; i--)
        {
            if (_activeTexts[i].SpawnTime < threshold)
            {
                // SwapBack：用末尾元素覆盖当前位置
                _activeTexts[i] = _activeTexts[_activeTexts.Count - 1];
                _activeTexts.RemoveAt(_activeTexts.Count - 1);
                anyRemoved = true;
            }
        }

        // 有删除时重建区域计数（比逐条维护更简单可靠）
        if (anyRemoved)
        {
            _areaActiveCount.Clear();
            for (int i = 0; i < _activeTexts.Count; i++)
            {
                int key = _activeTexts[i].AreaKey;
                _areaActiveCount[key] = _areaActiveCount.TryGetValue(key, out int v) ? v + 1 : 1;
            }
        }
    }

    #endregion

    #region 辅助方法

    /// 根据伤害值获取对应等级配置
    private DamageTierConfig GetDamageTier(int damage)
    {
        // 等级按阈值从高到低排列
        for (int i = 0; i < damageTiers.Length; i++)
        {
            if (damage >= damageTiers[i].damageThreshold)
                return damageTiers[i];
        }
        // 兜底返回最后一个
        return damageTiers[damageTiers.Length - 1];
    }

    /// 在基础颜色上做 Hue 随机微偏移
    private Color RandomizeColor(Color baseColor)
    {
        Color.RGBToHSV(baseColor, out float h, out float s, out float v);
        h += UnityEngine.Random.Range(-hueRandomRange, hueRandomRange);
        h = Mathf.Repeat(h, 1f);
        return Color.HSVToRGB(h, s, v);
    }

    #endregion

    #region 对象池 & 工厂

    private RectTransform CreateLayer(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private void ReturnToPool(TextMeshProUGUI text)
    {
        text.DOKill();
        text.gameObject.SetActive(false);
        _pool.Enqueue(text);
    }

    private TextMeshProUGUI GetFromPool()
    {
        if (_pool.Count > 0)
            return _pool.Dequeue();
        return CreateTextInstance();
    }

    private TextMeshProUGUI CreateTextInstance()
    {
        if (damageTextPrefab != null)
        {
            var go = Instantiate(damageTextPrefab, transform);
            go.transform.DOKill();
            return go.GetComponent<TextMeshProUGUI>();
        }

        var obj = new GameObject("DamageText", typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 36;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        var rt = tmp.rectTransform;
        rt.sizeDelta = new Vector2(300, 80);

        return tmp;
    }

    #endregion
}
