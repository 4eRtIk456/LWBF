using System.Collections;
using UnityEngine;

public class Zone31Cutscene : MonoBehaviour
{
    [SerializeField] private Zone31VNController _vnController;

    public IEnumerator PlayCutscene(int index)
    {
        if (_vnController == null)
        {
            Debug.LogError(
                "Zone31Cutscene: VN Controller is not assigned.",
                this
            );

            yield break;
        }

        yield return StartCoroutine(
            _vnController.PlayMemory(index)
        );
    }
}
