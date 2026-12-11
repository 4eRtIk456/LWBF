using UnityEngine;

public class Zone31Hiding : MonoBehaviour
{
    [SerializeField] private Transform _hidingCheckPoint;
    [SerializeField] private Collider2D[] _hidingSpots;

    public bool IsHiding
    {
        get
        {
            Vector2 position = _hidingCheckPoint != null
                ? _hidingCheckPoint.position
                : transform.position;

            foreach (Collider2D spot in _hidingSpots)
            {
                if (spot != null && spot.isActiveAndEnabled
                    && spot.OverlapPoint(position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}