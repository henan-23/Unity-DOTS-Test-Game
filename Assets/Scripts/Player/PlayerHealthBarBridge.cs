using UnityEngine;

/// 持有血条 Prefab 引用（放在 SubScene 外部的场景物体上，避免 SubScene 烘焙剥离 UI 层级）
public class PlayerHealthBarBridge : MonoBehaviour
{
    public static PlayerHealthBarBridge Instance { get; private set; }

    [Tooltip("血条 WorldSpace Canvas 预制体")]
    public GameObject HealthBarPrefab;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
