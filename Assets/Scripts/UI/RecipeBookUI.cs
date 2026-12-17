using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RecipeBookUI : MonoBehaviour
{
    [Header("Book UI")]
    [SerializeField] private GameObject _bookRoot;
    [SerializeField] private Button _closedBookButton;
    [SerializeField] private Image _pageImage;
    [SerializeField] private Button _previousPageButton;
    [SerializeField] private Button _nextPageButton;
    [SerializeField] private Button _closeButton;

    [Header("Pages")]
    [SerializeField] private Sprite[] _pages = new Sprite[3];

    [Header("Big Book Pop")]
    [SerializeField] private float _popDuration = 0.22f;
    [SerializeField] private float _popScale = 1.1f;

    private Action<bool> _onClosed;
    private Coroutine _openingCoroutine;
    private Vector3 _closedBookBaseScale;
    private int _currentPage;
    private bool _isOpen;
    private bool _isAnimating;
    private bool _hasViewedThirdPage;
    private bool _pagesAreOpen;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (_closedBookButton != null)
        {
            _closedBookBaseScale = _closedBookButton.transform.localScale;
            _closedBookButton.onClick.AddListener(OpenPages);
        }

        if (_previousPageButton != null)
        {
            _previousPageButton.onClick.AddListener(PreviousPage);
        }

        if (_nextPageButton != null)
        {
            _nextPageButton.onClick.AddListener(NextPage);
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.AddListener(CloseBook);
        }

        if (_bookRoot != null)
        {
            _bookRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (!_isOpen || _isAnimating || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseBook();
            return;
        }

        if (!_pagesAreOpen)
        {
            return;
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            PreviousPage();
        }
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            NextPage();
        }
    }

    public bool Open(Action<bool> onClosed)
    {
        if (_isOpen)
        {
            return false;
        }

        if (_bookRoot == null ||
            _closedBookButton == null ||
            _pageImage == null ||
            _previousPageButton == null ||
            _nextPageButton == null ||
            _closeButton == null ||
            _pages == null ||
            _pages.Length < 3 ||
            _pages[0] == null ||
            _pages[1] == null ||
            _pages[2] == null)
        {
            Debug.LogError("RecipeBookUI: Assign the book UI and all three pages in Inspector.", this);
            return false;
        }

        _onClosed = onClosed;
        _isOpen = true;
        _isAnimating = false;
        _pagesAreOpen = false;
        _hasViewedThirdPage = false;
        _currentPage = 0;

        _bookRoot.SetActive(true);
        _closedBookButton.gameObject.SetActive(true);
        _closedBookButton.transform.localScale = _closedBookBaseScale;
        _pageImage.gameObject.SetActive(false);
        _previousPageButton.gameObject.SetActive(false);
        _nextPageButton.gameObject.SetActive(false);
        _closeButton.gameObject.SetActive(true);

        return true;
    }

    public void OpenPages()
    {
        if (!_isOpen || _pagesAreOpen || _isAnimating)
        {
            return;
        }

        _openingCoroutine = StartCoroutine(AnimateOpening());
    }

    private IEnumerator AnimateOpening()
    {
        _isAnimating = true;

        float duration = Mathf.Max(0.01f, _popDuration);
        float elapsed = 0f;
        float peak = Mathf.Max(1f, _popScale);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = 1f + (peak - 1f) * Mathf.Sin(t * Mathf.PI);
            _closedBookButton.transform.localScale = _closedBookBaseScale * scale;
            yield return null;
        }

        _closedBookButton.transform.localScale = _closedBookBaseScale;
        _closedBookButton.gameObject.SetActive(false);
        _pageImage.gameObject.SetActive(true);
        _previousPageButton.gameObject.SetActive(true);
        _nextPageButton.gameObject.SetActive(true);
        _pagesAreOpen = true;

        ShowPage(0);

        _isAnimating = false;
        _openingCoroutine = null;
    }

    public void PreviousPage()
    {
        if (!_isOpen || !_pagesAreOpen || _isAnimating)
        {
            return;
        }

        ShowPage(_currentPage - 1);
    }

    public void NextPage()
    {
        if (!_isOpen || !_pagesAreOpen || _isAnimating)
        {
            return;
        }

        ShowPage(_currentPage + 1);
    }

    private void ShowPage(int pageIndex)
    {
        _currentPage = Mathf.Clamp(pageIndex, 0, 2);
        _pageImage.sprite = _pages[_currentPage];
        _pageImage.preserveAspect = true;

        if (_currentPage == 2)
        {
            _hasViewedThirdPage = true;
        }

        _previousPageButton.interactable = _currentPage > 0;
        _nextPageButton.interactable = _currentPage < 2;
    }

    public void CloseBook()
    {
        if (!_isOpen || _isAnimating)
        {
            return;
        }

        _isOpen = false;
        _pagesAreOpen = false;
        _bookRoot.SetActive(false);

        Action<bool> callback = _onClosed;
        _onClosed = null;
        callback?.Invoke(_hasViewedThirdPage);
    }

    private void OnDestroy()
    {
        if (_closedBookButton != null)
        {
            _closedBookButton.onClick.RemoveListener(OpenPages);
        }

        if (_previousPageButton != null)
        {
            _previousPageButton.onClick.RemoveListener(PreviousPage);
        }

        if (_nextPageButton != null)
        {
            _nextPageButton.onClick.RemoveListener(NextPage);
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(CloseBook);
        }
    }
}
