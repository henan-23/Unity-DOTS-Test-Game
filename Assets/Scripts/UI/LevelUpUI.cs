using System;
using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

/// 稀有度预制体配置
[Serializable]
public class RarityButtonConfig
{
    public UpgradeRarity rarity;
    public GameObject buttonPrefab;
    public Color nameColor = Color.white;
}

/// 升级UI界面
public class LevelUpUI : MonoBehaviour
{
    [Header("UI引用")]
    public Transform buttonsContainer;
    public TextMeshProUGUI titleText;

    [Header("刷新选项")]
    public Button refreshButton;
    public TextMeshProUGUI refreshCountText;

    [Tooltip("每次升级可刷新的次数，-1表示无限")]
    public int maxRefreshCount = 2;

    [Tooltip("刷新次数是否在每次升级时重置")]
    public bool resetRefreshOnLevelUp = true;

    private int currentRefreshCount;

    [Header("默认预制体")]
    public GameObject defaultButtonPrefab;

    [Header("稀有度预制体配置")]
    public List<RarityButtonConfig> rarityConfigs = new List<RarityButtonConfig>
    {
        new RarityButtonConfig
        {
            rarity = UpgradeRarity.Common,
            nameColor = new Color(0.8f, 0.8f, 0.8f),
        },
        new RarityButtonConfig
        {
            rarity = UpgradeRarity.Uncommon,
            nameColor = new Color(0.2f, 0.8f, 0.2f),
        },
        new RarityButtonConfig
        {
            rarity = UpgradeRarity.Rare,
            nameColor = new Color(0.2f, 0.4f, 1f),
        },
        new RarityButtonConfig
        {
            rarity = UpgradeRarity.Epic,
            nameColor = new Color(0.6f, 0.2f, 0.8f),
        },
        new RarityButtonConfig
        {
            rarity = UpgradeRarity.Legendary,
            nameColor = new Color(1f, 0.5f, 0f),
        },
    };

    private Dictionary<UpgradeRarity, RarityButtonConfig> rarityConfigMap;
    private List<GameObject> currentButtons = new List<GameObject>();

    private void Awake()
    {
        rarityConfigMap = new Dictionary<UpgradeRarity, RarityButtonConfig>();
        foreach (var config in rarityConfigs)
        {
            rarityConfigMap[config.rarity] = config;
        }

        if (refreshButton != null)
        {
            refreshButton.onClick.AddListener(OnRefreshClicked);
        }
    }

    private void OnEnable()
    {
        Time.timeScale = 0f;

        if (resetRefreshOnLevelUp)
        {
            currentRefreshCount = maxRefreshCount;
        }

        UpdateRefreshUI();
        StartCoroutine(ShowUpgradeOptionsDelayed());
    }

    /// 延迟显示升级选项，确保UpgradeOptionsManager已初始化
    private System.Collections.IEnumerator ShowUpgradeOptionsDelayed()
    {
        // 使用WaitForSecondsRealtime确保在TimeScale=0时也能工作
        float waitTime = 0f;
        while (UpgradeOptionsManager.Instance == null && waitTime < 5f)
        {
            yield return new WaitForSecondsRealtime(0.1f);
            waitTime += 0.1f;
        }

        if (UpgradeOptionsManager.Instance == null)
        {
            Debug.LogError("等待超时：UpgradeOptionsManager未初始化");
            yield break;
        }

        ShowUpgradeOptions();
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        ClearButtons();
    }

    /// 刷新按钮点击
    public void OnRefreshClicked()
    {
        if (maxRefreshCount >= 0 && currentRefreshCount <= 0)
        {
#if UNITY_EDITOR
            Debug.Log("刷新次数已用完");
#endif
            return;
        }

        if (maxRefreshCount >= 0)
        {
            currentRefreshCount--;
        }

        UpdateRefreshUI();
        ShowUpgradeOptions();
    }

    /// 更新刷新按钮UI
    private void UpdateRefreshUI()
    {
        if (refreshCountText != null)
        {
            if (maxRefreshCount < 0)
            {
                refreshCountText.text = "∞";
            }
            else
            {
                refreshCountText.text = $"{currentRefreshCount}/{maxRefreshCount}";
            }
        }

        if (refreshButton != null)
        {
            bool canRefresh = maxRefreshCount < 0 || currentRefreshCount > 0;
            refreshButton.interactable = canRefresh;
        }
    }

    /// 显示升级选项
    private void ShowUpgradeOptions()
    {
        ClearButtons();

        if (UpgradeOptionsManager.Instance == null)
        {
            Debug.LogError("UpgradeOptionsManager未初始化");
            return;
        }

        var options = UpgradeOptionsManager.Instance.GetRandomUpgradeOptions(3);

        foreach (var option in options)
        {
            CreateUpgradeButton(option);
        }
    }

    /// 获取稀有度对应的预制体
    private GameObject GetPrefabForRarity(UpgradeRarity rarity)
    {
        if (rarityConfigMap.TryGetValue(rarity, out var config) && config.buttonPrefab != null)
        {
            return config.buttonPrefab;
        }
        return defaultButtonPrefab;
    }

    /// 获取稀有度对应的名称颜色
    private Color GetColorForRarity(UpgradeRarity rarity)
    {
        if (rarityConfigMap.TryGetValue(rarity, out var config))
        {
            return config.nameColor;
        }
        return Color.white;
    }

    /// 创建升级选项按钮
    private void CreateUpgradeButton(UpgradeOptionSO option)
    {
        var prefab = GetPrefabForRarity(option.rarity);
        if (prefab == null)
        {
            Debug.LogError("没有可用的按钮预制体");
            return;
        }

        var buttonObj = Instantiate(prefab, buttonsContainer);
        currentButtons.Add(buttonObj);

        // 设置按钮文本
        var nameText = buttonObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        var descText = buttonObj.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
        var rarityText = buttonObj.transform.Find("RarityText")?.GetComponent<TextMeshProUGUI>();
        var iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
        var button = buttonObj.GetComponent<Button>();

        if (nameText != null)
        {
            nameText.text = option.upgradeName;
            nameText.color = GetColorForRarity(option.rarity);
        }

        if (descText != null)
            descText.text = option.description;

        if (rarityText != null)
        {
            rarityText.text = GetRarityDisplayName(option.rarity);
            rarityText.color = GetColorForRarity(option.rarity);
        }

        if (iconImage != null && option.icon != null)
            iconImage.sprite = option.icon;

        button?.onClick.AddListener(() => OnUpgradeSelected(option));
    }

    /// 获取稀有度显示名称
    private string GetRarityDisplayName(UpgradeRarity rarity)
    {
        return rarity switch
        {
            UpgradeRarity.Common => "普通",
            UpgradeRarity.Uncommon => "优秀",
            UpgradeRarity.Rare => "稀有",
            UpgradeRarity.Epic => "史诗",
            UpgradeRarity.Legendary => "传说",
            _ => rarity.ToString(),
        };
    }

    /// 玩家选择升级
    private void OnUpgradeSelected(UpgradeOptionSO option)
    {
#if UNITY_EDITOR
        Debug.Log($"选择升级: {option.upgradeName}");
#endif
        ApplyUpgradeToPlayer(option);
        gameObject.SetActive(false);
    }

    /// 将升级应用到ECS玩家实体
    private void ApplyUpgradeToPlayer(UpgradeOptionSO option)
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null)
        {
            Debug.LogError("ECS World未初始化");
            return;
        }

        var entityManager = world.EntityManager;

        // 查找玩家实体（忽略IEnableableComponent的启用状态）
        var playerQuery = new EntityQueryBuilder(Unity.Collections.Allocator.Temp)
            .WithAll<PlayerTag, SelectedUpgrade, ApplyUpgradeFlag, LevelUpFlag>()
            .WithOptions(EntityQueryOptions.IgnoreComponentEnabledState)
            .Build(entityManager);

        if (playerQuery.IsEmpty)
        {
            Debug.LogError("找不到玩家实体");
            playerQuery.Dispose();
            return;
        }

        var playerEntity = playerQuery.GetSingletonEntity();
        playerQuery.Dispose();

        // 设置选中的升级
        entityManager.SetComponentData(
            playerEntity,
            new SelectedUpgrade
            {
                Type = option.upgradeType,
                Value = option.value,
                IsPercentage = option.isPercentage,
            }
        );

        // 启用应用升级标记
        entityManager.SetComponentEnabled<ApplyUpgradeFlag>(playerEntity, true);

        // 禁用升级标记
        entityManager.SetComponentEnabled<LevelUpFlag>(playerEntity, false);
    }

    private void ClearButtons()
    {
        foreach (var button in currentButtons)
        {
            Destroy(button);
        }
        currentButtons.Clear();
    }
}
