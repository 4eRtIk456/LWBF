using UnityEngine;

public class LightFragmentPickup : MonoBehaviour
{
    [SerializeField] private float _recharge = 15f;
    [SerializeField] private float _attractRadius = 2.3f;
    [SerializeField] private float _collectRadius = 0.65f;
    [SerializeField] private float _attractSpeed = 7f;
    private Zone32BossController _boss;
    private Vector2 _position;
    private float _age;
    private bool _collected;

    public void Initialize(Zone32BossController boss, float recharge = 15f)
    {
        _boss = boss;
        _recharge = recharge;
        _position = transform.position;
    }

    private void Update()
    {
        if (_collected || _boss == null || !_boss.IsCombatActive || Time.timeScale <= 0f)
            return;
        _age += Time.deltaTime;
        Vector2 target = _boss.PlayerPosition;
        float distance = Vector2.Distance(_position, target);
        if (distance <= _collectRadius)
        {
            _collected = true;
            _boss.FragmentCollected(this, _recharge);
            Destroy(gameObject);
            return;
        }
        if (distance <= _attractRadius)
            _position = Vector2.MoveTowards(_position, target, _attractSpeed * Time.deltaTime);
        transform.position = _position + Vector2.up * Mathf.Sin(_age * 3.5f) * 0.1f;
    }
}
