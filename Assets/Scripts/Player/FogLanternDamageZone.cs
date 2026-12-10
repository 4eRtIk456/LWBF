using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FogLanternDamageZone : MonoBehaviour
{
    [SerializeField] private float _damagePerSecond = 3f;

    private void OnTriggerStay2D(Collider2D other)
    {
        LanternEnergy energy = other.GetComponentInParent<LanternEnergy>();

        if (energy != null && Time.timeScale > 0f)
        {
            energy.ApplyDamage(_damagePerSecond * Time.fixedDeltaTime);
        }
    }
}
