using System.Collections;
using UnityEngine;

public class Zone31Cutscene : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Zone31VNController _vnController;
    [SerializeField] private Zone31AudioDirector _audioDirector;
    [SerializeField] private CanvasGroup _blackFadeGroup;
    [SerializeField] private Camera _targetCamera;
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private Rigidbody2D _playerBody;

    [Header("Flashback Transition")]
    [SerializeField] private float _pickupPause = 0.15f;
    [SerializeField] private float _zoomDuration = 0.75f;
    [SerializeField] private float _zoomAmount = 1.2f;
    [SerializeField] private float _fadeStartTime = 0.28f;
    [SerializeField] private float _fadeDuration = 0.47f;

    public IEnumerator PlayCutscene(int index)
    {
        if (_vnController == null)
        {
            Debug.LogError("Zone31Cutscene: VN Controller is not assigned.", this);
            yield break;
        }

        bool movementWasEnabled = _phoebeMovement != null && _phoebeMovement.enabled;

        if (_phoebeMovement != null)
            _phoebeMovement.enabled = false;

        if (_playerBody != null)
            _playerBody.linearVelocity = Vector2.zero;

        if (_audioDirector != null)
            _audioDirector.PlayGlassShard();

        yield return new WaitForSecondsRealtime(Mathf.Max(0.75f, _pickupPause));

        if (_audioDirector != null)
            _audioDirector.PlayFlashbackTransition();

        Camera camera = _targetCamera != null ? _targetCamera : Camera.main;
        bool canZoom = camera != null && camera.orthographic;
        float originalSize = canZoom ? camera.orthographicSize : 0f;

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.alpha = 0f;
            _blackFadeGroup.interactable = false;
            _blackFadeGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _zoomDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = t * t * (3f - 2f * t);

            if (canZoom)
                camera.orthographicSize = Mathf.Lerp(
                    originalSize,
                    Mathf.Max(0.1f, originalSize - _zoomAmount),
                    smoothT);

            if (_blackFadeGroup != null)
            {
                float fadeT = Mathf.Clamp01(
                    (elapsed - _fadeStartTime) / Mathf.Max(0.01f, _fadeDuration));
                _blackFadeGroup.alpha = fadeT;
            }

            yield return null;
        }

        if (_blackFadeGroup != null)
            _blackFadeGroup.alpha = 1f;

        if (canZoom)
            camera.orthographicSize = originalSize;

        if (_audioDirector != null)
            _audioDirector.PlayMemoryMusic(index);

        yield return null;

        if (_blackFadeGroup != null)
            _blackFadeGroup.alpha = 0f;

        yield return StartCoroutine(_vnController.PlayMemory(index));

        if (index < 4)
        {
            if(_phoebeMovement!=null)_phoebeMovement.enabled=false;
            if (_blackFadeGroup != null)
            {
                float reveal=0f;
                _blackFadeGroup.alpha=1f;
                while(reveal<.55f){reveal+=Time.unscaledDeltaTime;_blackFadeGroup.alpha=1f-Mathf.SmoothStep(0,1,Mathf.Clamp01(reveal/.55f));yield return null;}
                _blackFadeGroup.alpha=0f;
            }
            if (_phoebeMovement != null)
                _phoebeMovement.enabled = movementWasEnabled;

            if (_audioDirector != null)
                _audioDirector.PlayExplorationMusic();
        }
        else if (_phoebeMovement != null)
        {
            _phoebeMovement.enabled = false;
        }
    }
}
