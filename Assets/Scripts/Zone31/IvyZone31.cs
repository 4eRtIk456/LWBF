using System.Collections;
using UnityEngine;

public class IvyZone31 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _player;
    [SerializeField] private Zone31Hiding _hiding;

    [Header("Movement")]
    [SerializeField] private float _movementSpeed = 2.5f;
    [SerializeField] private float _chaseDuration = 4f;
    [SerializeField] private float _stoppingDistance = 1.2f;

    [Header("Attack")]
    [SerializeField] private float _attackDelay = 0.3f;
    [SerializeField] private float _attackDuration = 0.2f;
    [SerializeField] private float _attackRange = 1.2f;
    [SerializeField] private float _damage = 25f;

    [Header("Searching")]
    [SerializeField] private float _searchDuration = 3f;

    private Vector3 _startPosition;
    private string _currentAnimation;

    private void Awake()
    {
        _startPosition = transform.position;
    }

    public IEnumerator PlayEncounter()
    {
        transform.position = _startPosition;
        _currentAnimation = null;

        gameObject.SetActive(true);

        float elapsed = 0f;

        while (elapsed < _chaseDuration)
        {
            MoveTowards(_player.position, _stoppingDistance);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (_hiding.IsHiding)
        {
            yield return Search();
        }
        else
        {
            yield return Attack();
        }

        while (Vector3.Distance(transform.position, _startPosition) > 0.05f)
        {
            MoveTowards(_startPosition, 0f);
            yield return null;
        }

        transform.position = _startPosition;

        gameObject.SetActive(false);
    }

    private IEnumerator Search()
    {
        PlayAnimation("IvyGhost_Searching");

        yield return new WaitForSeconds(_searchDuration);
    }

    private IEnumerator Attack()
    {
        while (Vector3.Distance(transform.position, _player.position)
               > _stoppingDistance)
        {
            if (_hiding.IsHiding)
            {
                yield return Search();
                yield break;
            }

            MoveTowards(_player.position, _stoppingDistance);

            yield return null;
        }

        UpdateDirection(_player.position - transform.position);

        yield return new WaitForSeconds(_attackDelay);

        if (_hiding.IsHiding)
        {
            yield return Search();
            yield break;
        }

        Vector3 start = transform.position;
        Vector3 target = _player.position;

        target.z = start.z;

        UpdateDirection(target - start);

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _attackDuration);

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            transform.position = Vector3.Lerp(start, target, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = target;

        if (!_hiding.IsHiding &&
            Vector2.Distance(transform.position, _player.position) <= _attackRange)
        {
            Debug.Log("Ivy caught Phoebe!");
        }

        yield return new WaitForSeconds(0.3f);
    }

    private void MoveTowards(Vector3 target, float stoppingDistance)
    {
        target.z = transform.position.z;

        Vector3 direction = target - transform.position;

        if (direction.magnitude <= stoppingDistance)
            return;

        UpdateDirection(direction);

        float step = Mathf.Min(
            _movementSpeed * Time.deltaTime,
            direction.magnitude - stoppingDistance
        );

        transform.position += direction.normalized * step;
    }

    private void UpdateDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            if (direction.x > 0f)
                PlayAnimation("IvyGhost_Floating_Right");
            else
                PlayAnimation("IvyGhost_Floating_Left");
        }
        else
        {
            if (direction.y > 0f)
                PlayAnimation("IvyGhost_Floating_Up");
            else
                PlayAnimation("IvyGhost_Floating_Down");
        }
    }

    private void PlayAnimation(string animationName)
    {
        if (_currentAnimation == animationName)
            return;

        _currentAnimation = animationName;

        _animator.Play(animationName, 0, 0f);
    }
}