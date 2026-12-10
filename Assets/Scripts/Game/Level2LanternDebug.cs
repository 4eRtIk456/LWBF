
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class Level2LanternDebug : MonoBehaviour
{
    private void Awake()
    {
#if UNITY_EDITOR
        if (!GameState.HasLantern)
        {
            GameState.CollectLantern();
        }
#endif
    }
}