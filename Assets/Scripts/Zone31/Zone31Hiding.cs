using System.Collections.Generic;
using UnityEngine;

public class Zone31Hiding : MonoBehaviour
{
    [SerializeField] private Transform _hidingCheckPoint;
    [SerializeField] private Collider2D[] _hidingSpots;
    [SerializeField] private Transform _hidingSpotRoot;

    private Collider2D[] _activeHidingSpots;

    private void Awake()
    {
        if (_hidingSpotRoot == null)
        {
            _activeHidingSpots = _hidingSpots;
            Debug.LogWarning(
                "Zone31Hiding: Hiding Spot Root is not assigned. Using the manual list.",
                this
            );
            return;
        }

        Collider2D[] colliders =
            _hidingSpotRoot.GetComponentsInChildren<Collider2D>(true);

        List<Collider2D> spots = new List<Collider2D>();

        foreach (Collider2D collider in colliders)
        {
            if (collider != null &&
                collider.gameObject.name == "HidingSpot" &&
                collider.isTrigger)
            {
                spots.Add(collider);
            }
        }

        _activeHidingSpots = spots.ToArray();

        Debug.Log(
            "Zone31Hiding: Found " + _activeHidingSpots.Length + " hiding spots.",
            this
        );
    }

    public bool IsHiding
    {
        get
        {
            Vector2 position = _hidingCheckPoint != null
                ? _hidingCheckPoint.position
                : transform.position;

            Collider2D[] spots = _activeHidingSpots != null
                ? _activeHidingSpots
                : _hidingSpots;

            if (spots == null)
                return false;

            foreach (Collider2D spot in spots)
            {
                if (spot != null &&
                    spot.isActiveAndEnabled &&
                    spot.gameObject.activeInHierarchy &&
                    spot.OverlapPoint(position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
