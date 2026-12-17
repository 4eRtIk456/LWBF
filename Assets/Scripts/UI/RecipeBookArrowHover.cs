using UnityEngine;
using UnityEngine.EventSystems;

public class RecipeBookArrowHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Scale")]
    [SerializeField] private float _hoverScale = 1.1f;
    [SerializeField] private float _pressedScale = 1.15f;
    [SerializeField] private float _animationSpeed = 14f;

    private Vector3 _originalScale;
    private bool _isHovered;
    private bool _isPressed;

    private void Awake()
    {
        _originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        _isHovered = false;
        _isPressed = false;
    }

    private void Update()
    {
        float targetMultiplier = 1f;

        if (_isPressed)
        {
            targetMultiplier = _pressedScale;
        }
        else if (_isHovered)
        {
            targetMultiplier = _hoverScale;
        }

        Vector3 targetScale = _originalScale * targetMultiplier;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Mathf.Clamp01(Time.unscaledDeltaTime * _animationSpeed)
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        _isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isPressed = false;
    }

    private void OnDisable()
    {
        transform.localScale = _originalScale;
    }
}
