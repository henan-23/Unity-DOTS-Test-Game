using UnityEngine;

public class GamePerformance : MonoBehaviour
{
    void Start()
    {
#if UNITY_ANDROID || UNITY_IOS
        // 移动端 60fps，避免不必要的 GPU/CPU 负担、发热和耗电
        Application.targetFrameRate = 60;
#else
        Application.targetFrameRate = 120;
#endif
    }
}
