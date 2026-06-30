using System;
using System.Collections.Generic;
using UnityEngine;

/// 稀有度概率配置
[Serializable]
public class RarityWeight
{
    public UpgradeRarity rarity;

    [Range(0f, 100f)]
    public float weight = 10f; // 权重值
}

/// 升级选项运行时管理器，负责加载SO并生成随机选项
public class UpgradeOptionsManager : MonoBehaviour
{
    public static UpgradeOptionsManager Instance;

    [Header("稀有度概率配置")]
    [Tooltip("权重越高，该稀有度出现概率越大")]
    public List<RarityWeight> rarityWeights = new List<RarityWeight>
    {
        new RarityWeight { rarity = UpgradeRarity.Common, weight = 50f },
        new RarityWeight { rarity = UpgradeRarity.Uncommon, weight = 30f },
        new RarityWeight { rarity = UpgradeRarity.Rare, weight = 15f },
        new RarityWeight { rarity = UpgradeRarity.Epic, weight = 4f },
        new RarityWeight { rarity = UpgradeRarity.Legendary, weight = 1f },
    };

    private List<UpgradeOptionSO> allUpgradeOptions = new List<UpgradeOptionSO>();
    private Dictionary<UpgradeRarity, List<UpgradeOptionSO>> optionsByRarity =
        new Dictionary<UpgradeRarity, List<UpgradeOptionSO>>();

    private void Awake()
    {
        Instance = this;
        LoadUpgradeOptions();
    }

    /// 从Resources文件夹加载所有升级选项SO
    private void LoadUpgradeOptions()
    {
        allUpgradeOptions.Clear();
        optionsByRarity.Clear();

        var loadedOptions = Resources.LoadAll<UpgradeOptionSO>("SO/UpgradeOptions");
        var loadedOptions2 = Resources.LoadAll<UpgradeOptionSO>("SO/MyUpgradeOptions");
        allUpgradeOptions.AddRange(loadedOptions);
        allUpgradeOptions.AddRange(loadedOptions2);

        // 按稀有度分类
        foreach (UpgradeRarity rarity in Enum.GetValues(typeof(UpgradeRarity)))
        {
            optionsByRarity[rarity] = new List<UpgradeOptionSO>();
        }

        foreach (var option in allUpgradeOptions)
        {
            optionsByRarity[option.rarity].Add(option);
        }

#if UNITY_EDITOR
        Debug.Log($"已加载 {allUpgradeOptions.Count} 个升级选项");
        foreach (var kvp in optionsByRarity)
        {
            if (kvp.Value.Count > 0)
                Debug.Log($"  - {kvp.Key}: {kvp.Value.Count}个");
        }
#endif
    }

    /// 根据权重随机获取一个稀有度
    private UpgradeRarity GetRandomRarity()
    {
        float totalWeight = 0f;
        for (int i = 0; i < rarityWeights.Count; i++)
            totalWeight += rarityWeights[i].weight;
        float randomValue = UnityEngine.Random.Range(0f, totalWeight);

        float cumulative = 0f;
        foreach (var rw in rarityWeights)
        {
            cumulative += rw.weight;
            if (randomValue <= cumulative)
            {
                return rw.rarity;
            }
        }

        return UpgradeRarity.Common;
    }

    /// 根据稀有度权重随机获取指定数量的升级选项（不重复）
    public List<UpgradeOptionSO> GetRandomUpgradeOptions(int count)
    {
        var result = new List<UpgradeOptionSO>();
        var usedOptions = new HashSet<UpgradeOptionSO>();
        int maxAttempts = count * 10; // 防止死循环
        int attempts = 0;

        while (result.Count < count && attempts < maxAttempts)
        {
            attempts++;

            // 先根据权重选择稀有度
            var rarity = GetRandomRarity();
            var optionsOfRarity = optionsByRarity[rarity];

            if (optionsOfRarity.Count == 0)
                continue;

            // 从该稀有度中随机选择一个（不使用 LINQ 避免 GC）
            int availableCount = 0;
            for (int i = 0; i < optionsOfRarity.Count; i++)
            {
                if (!usedOptions.Contains(optionsOfRarity[i]))
                    availableCount++;
            }
            if (availableCount == 0)
                continue;

            int targetIndex = UnityEngine.Random.Range(0, availableCount);
            int currentIndex = 0;
            UpgradeOptionSO selected = null;
            for (int i = 0; i < optionsOfRarity.Count; i++)
            {
                if (!usedOptions.Contains(optionsOfRarity[i]))
                {
                    if (currentIndex == targetIndex)
                    {
                        selected = optionsOfRarity[i];
                        break;
                    }
                    currentIndex++;
                }
            }

            result.Add(selected);
            usedOptions.Add(selected);
        }

        // 如果选项不够，从所有选项中补充
        if (result.Count < count)
        {
            // 从剩余选项中补充（不使用 LINQ 避免 GC）
            for (int i = 0; i < allUpgradeOptions.Count && result.Count < count; i++)
            {
                if (!usedOptions.Contains(allUpgradeOptions[i]))
                {
                    result.Add(allUpgradeOptions[i]);
                    usedOptions.Add(allUpgradeOptions[i]);
                }
            }
        }

        return result;
    }

    /// 获取所有升级选项
    public List<UpgradeOptionSO> GetAllUpgradeOptions()
    {
        return new List<UpgradeOptionSO>(allUpgradeOptions);
    }

    /// 获取指定稀有度的所有选项
    public List<UpgradeOptionSO> GetOptionsByRarity(UpgradeRarity rarity)
    {
        return optionsByRarity.ContainsKey(rarity)
            ? new List<UpgradeOptionSO>(optionsByRarity[rarity])
            : new List<UpgradeOptionSO>();
    }
}
