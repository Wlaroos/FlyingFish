using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class FishingJournalUI : MonoBehaviour
{
    [Header("Journal & Layout")]
    [SerializeField] private FishingJournal _journal;
    [SerializeField] private Transform _slotContainer;
    [SerializeField] private FishJournalSlotUI _slotPrefab;
    [SerializeField, Min(1)] private int _fishPerPage = 6;

    [Header("Pagination UI")]
    [SerializeField] private Button _previousPageButton;
    [SerializeField] private Button _nextPageButton;
    [SerializeField] private TextMeshProUGUI _pageIndicatorText;

    [Header("Toggle Settings")]
    [SerializeField] private bool _startHidden = true;
    [SerializeField] private Key _toggleKey = Key.J;

    private CanvasGroup _canvasGroup;
    private readonly List<FishJournalSlotUI> _spawnedSlots = new List<FishJournalSlotUI>();
    private int _currentPage = 0;
    private bool _isOpen = false;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_journal == null)
        {
            _journal = FishingJournal.Instance != null ? FishingJournal.Instance : FindFirstObjectByType<FishingJournal>();
        }

        if (_previousPageButton != null)
            _previousPageButton.onClick.AddListener(PreviousPage);

        if (_nextPageButton != null)
            _nextPageButton.onClick.AddListener(NextPage);

        BuildSlotPool();

        if (_startHidden)
            Hide();
        else
            Show();
    }

    private void OnEnable()
    {
        if (_journal != null)
            _journal.OnJournalUpdated += RefreshCurrentPage;
    }

    private void OnDisable()
    {
        if (_journal != null)
            _journal.OnJournalUpdated -= RefreshCurrentPage;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[_toggleKey].wasPressedThisFrame)
        {
            Toggle();
        }
    }

    private void BuildSlotPool()
    {
        if (_slotContainer == null || _slotPrefab == null) return;

        foreach (FishJournalSlotUI slot in _spawnedSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        _spawnedSlots.Clear();

        for (int i = 0; i < _fishPerPage; i++)
        {
            FishJournalSlotUI slotInstance = Instantiate(_slotPrefab, _slotContainer);
            slotInstance.gameObject.SetActive(false);
            _spawnedSlots.Add(slotInstance);
        }
    }

    public void Show()
    {
        _isOpen = true;
        SetCanvasGroupState(true);
        RefreshCurrentPage();
    }

    public void Hide()
    {
        _isOpen = false;
        SetCanvasGroupState(false);
    }

    public void Toggle()
    {
        if (_isOpen)
            Hide();
        else
            Show();
    }

    public void NextPage()
    {
        int totalPages = GetTotalPages();
        if (_currentPage < totalPages - 1)
        {
            _currentPage++;
            RefreshCurrentPage();
        }
    }

    public void PreviousPage()
    {
        if (_currentPage > 0)
        {
            _currentPage--;
            RefreshCurrentPage();
        }
    }

    public void SetFishPerPage(int newCount)
    {
        _fishPerPage = Mathf.Max(1, newCount);
        _currentPage = 0;
        BuildSlotPool();
        RefreshCurrentPage();
    }

    private int GetTotalPages()
    {
        if (_journal == null || _journal.AllFish.Count == 0) return 1;
        return Mathf.CeilToInt(_journal.AllFish.Count / (float)_fishPerPage);
    }

    public void RefreshCurrentPage()
    {
        if (_journal == null)
        {
            _journal = FishingJournal.Instance;
            if (_journal == null) return;
        }

        IReadOnlyList<FishData> allFish = _journal.AllFish;
        int totalPages = GetTotalPages();
        _currentPage = Mathf.Clamp(_currentPage, 0, totalPages - 1);

        int startIndex = _currentPage * _fishPerPage;

        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            int fishIndex = startIndex + i;
            if (fishIndex < allFish.Count)
            {
                FishData fish = allFish[fishIndex];
                int count = _journal.GetCatchCount(fish);
                float largestWeight = _journal.GetLargestWeight(fish);
                _spawnedSlots[i].SetFishData(fish, count, largestWeight);
            }
            else
            {
                _spawnedSlots[i].gameObject.SetActive(false);
            }
        }

        if (_pageIndicatorText != null)
        {
            _pageIndicatorText.text = $"Page {_currentPage + 1} / {totalPages}";
        }

        if (_previousPageButton != null)
            _previousPageButton.interactable = _currentPage > 0;

        if (_nextPageButton != null)
            _nextPageButton.interactable = _currentPage < totalPages - 1;
    }

    private void SetCanvasGroupState(bool visible)
    {
        if (_canvasGroup == null) return;

        _canvasGroup.alpha = visible ? 1f : 0f;
        _canvasGroup.interactable = visible;
        _canvasGroup.blocksRaycasts = visible;
    }
}