using UnityEngine;

public class IvyBossProjectile : MonoBehaviour
{
    [SerializeField] private float _hitRadius = 0.8f;
    [SerializeField] private float _lifetime = 5f;
    [SerializeField] private float _visualScale = 1.5f;
    private Zone32BossController _boss;
    private Vector2 _direction;
    private float _speed;
    private float _damage;
    private float _age;
    private bool _finished;
    private float _homingTime;
    private float _turnSpeed;

    public void Initialize(Zone32BossController boss, Vector2 direction, float speed, float damage, float homingTime = 0f, float turnSpeed = 100f)
    {
        _boss = boss;
        _direction = direction.normalized;
        _speed = speed;
        _damage = damage;
        _homingTime = homingTime;
        _turnSpeed = turnSpeed;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
        SpriteRenderer visual = GetComponentInChildren<SpriteRenderer>();
        if (visual != null)
        {
            if (boss.Effects != null && boss.Effects.Pixel != null)
                boss.Effects.AssignSprite(visual, visual.sprite);
            if (_homingTime > 0f)
                visual.color = new Color(0.85f, 0.65f, 1f, 1f);
            visual.transform.localScale = Vector3.one * _visualScale;
            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            if (boss.Effects != null && boss.Effects.Pixel != null)
                boss.Effects.AssignTrail(trail);
            else
                trail.sharedMaterial = visual.sharedMaterial;
            trail.sortingLayerID = visual.sortingLayerID;
            trail.sortingOrder = visual.sortingOrder - 1;
            bool homing = _homingTime > 0f;
            trail.time = homing ? 0.55f : 0.34f;
            trail.minVertexDistance = homing ? 0.035f : 0.05f;
            trail.startWidth = homing ? 0.48f : 0.54f;
            trail.endWidth = 0.04f;
            trail.startColor = homing ? new Color(0.70f, 0.30f, 0.96f, 0.92f) : new Color(0.22f, 0.07f, 0.38f, 0.86f);
            trail.endColor = homing ? new Color(0.23f, 0.05f, 0.43f, 0f) : new Color(0.03f, 0.015f, 0.05f, 0f);
        }
    }

    private void Update()
    {
        if (_finished || _boss == null || !_boss.IsCombatActive || Time.timeScale <= 0f)
            return;
        _age += Time.deltaTime;
        Vector2 start = transform.position;
        if (_age <= _homingTime)
        {
            Vector2 targetDirection = _boss.PlayerPosition - start;
            if (targetDirection.sqrMagnitude > 0.001f)
            {
                float angle = Vector2.SignedAngle(_direction, targetDirection);
                float turn = Mathf.Clamp(angle, -_turnSpeed * Time.deltaTime, _turnSpeed * Time.deltaTime);
                _direction = ((Vector2)(Quaternion.Euler(0f, 0f, turn) * _direction)).normalized;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            }
        }
        Vector2 end = start + _direction * _speed * Time.deltaTime;
        Vector2 delta = end - start;
        Vector2 target = _boss.PlayerPosition;
        float t = delta.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(target - start, delta) / delta.sqrMagnitude) : 0f;
        if (Vector2.Distance(target, start + t * delta) <= _hitRadius)
        {
            _boss.HitPlayer(_damage);
            Finish();
            return;
        }
        transform.position = end;
        if (_age >= _lifetime || Mathf.Abs(end.x) > 11f || Mathf.Abs(end.y) > 7f)
            Finish();
    }

    private void Finish()
    {
        if (_finished)
            return;
        _finished = true;
        _boss.ProjectileFinished(this);
        Destroy(gameObject);
    }
}
