using UnityEngine;

public class CameraTargetSingleton : MonoBehaviour
{
    public static CameraTargetSingleton Instance;

    void Awake()
    {
        if (Instance != null)
        {
            Debug.LogError("CameraTargetSingleton has exit", Instance);
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
}
