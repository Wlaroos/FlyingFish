using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class IceFishingMinigame : BaseMinigame, IPointerDownHandler
{
    private enum FishingState
    {
        Idle,
        Waiting,
        Nibbling,
        Biting,
        Finished
    }

    [Header("UI References")]
    [SerializeField] private RectTransform _lineTransform;
    [SerializeField] private RectTransform _bobberTransform;

    [Header("Particles")]
    [SerializeField] private ParticleSystem _splashParticles;

    [Header("Bobber Movement")]
    [SerializeField] private float _idleBobAmplitude = 6f;
    [SerializeField] private float _idleBobFrequency = 2.5f;
    [SerializeField] private float _nibbleDepth = 22f;
    [SerializeField] private float _fullBiteDepth = 75f;
    [SerializeField] private float _moveSmoothSpeed = 14f;

    [Header("Timing Settings")]
    [SerializeField] private Vector2 _initialWaitRange = new Vector2(1.2f, 3.0f);
    [SerializeField] private Vector2Int _nibbleCountRange = new Vector2Int(1, 3);
    [SerializeField] private Vector2 _nibbleDownDurationRange = new Vector2(0.18f, 0.35f);
    [SerializeField] private Vector2 _pauseBetweenNibblesRange = new Vector2(0.6f, 1.8f);
    [SerializeField] private float _biteReactionWindow = 0.85f;
    [SerializeField] private float _endDelay = 0.35f;

    public event Action OnFishCaught;
    public event Action OnFishingFailed;

    private FishingState _state = FishingState.Idle;
    private Vector2 _initialAnchoredPos;
    private float _targetOffsetY;
    private float _currentOffsetY;
    private bool _referencesBound;
    private bool _isClosing;
    private Coroutine _fishingRoutine;

    private Action _onSuccessCallback;
    private Action _onFailCallback;

    protected override void Awake()
    {
        base.Awake();
        BindFishingReferences();
    }

    private void BindFishingReferences()
    {
        if (_referencesBound) return;

        if (_lineTransform != null)
        {
            _initialAnchoredPos = _lineTransform.anchoredPosition;
        }

        _referencesBound = true;
    }

    public void Init(Action onSuccess = null, Action onFail = null)
    {
        BindFishingReferences();
        ResetMinigame();

        _onSuccessCallback = onSuccess;
        _onFailCallback = onFail;

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.DisableInputs();
        }

        SetVisible(true);
        _state = FishingState.Waiting;
        _fishingRoutine = StartCoroutine(FishingSequence());
    }

    public override void ResetMinigame()
    {
        base.ResetMinigame();
        BindFishingReferences();

        if (_fishingRoutine != null)
        {
            StopCoroutine(_fishingRoutine);
            _fishingRoutine = null;
        }

        _state = FishingState.Idle;
        _isClosing = false;
        _targetOffsetY = 0f;
        _currentOffsetY = 0f;
        _onSuccessCallback = null;
        _onFailCallback = null;

        if (_lineTransform != null)
        {
            _lineTransform.anchoredPosition = _initialAnchoredPos;
        }
    }

    private void Update()
    {
        if (_state == FishingState.Idle || _lineTransform == null) return;

        float idleWave = (_state == FishingState.Waiting)
            ? Mathf.Sin(Time.time * _idleBobFrequency) * _idleBobAmplitude
            : 0f;

        float desiredY = _targetOffsetY + idleWave;
        _currentOffsetY = Mathf.Lerp(_currentOffsetY, desiredY, Time.deltaTime * _moveSmoothSpeed);

        _lineTransform.anchoredPosition = _initialAnchoredPos + new Vector2(0f, _currentOffsetY);
    }

    private IEnumerator FishingSequence()
    {
        yield return new WaitForSeconds(UnityEngine.Random.Range(_initialWaitRange.x, _initialWaitRange.y));

        int nibbleCount = UnityEngine.Random.Range(_nibbleCountRange.x, _nibbleCountRange.y + 1);
        for (int i = 0; i < nibbleCount; i++)
        {
            _state = FishingState.Nibbling;
            _targetOffsetY = -_nibbleDepth;

            float nibbleDuration = UnityEngine.Random.Range(_nibbleDownDurationRange.x, _nibbleDownDurationRange.y);
            yield return new WaitForSeconds(nibbleDuration);

            _state = FishingState.Waiting;
            _targetOffsetY = 0f;

            float pauseDuration = UnityEngine.Random.Range(_pauseBetweenNibblesRange.x, _pauseBetweenNibblesRange.y);
            yield return new WaitForSeconds(pauseDuration);
        }

        _state = FishingState.Biting;
        _targetOffsetY = -_fullBiteDepth;

        Instantiate(_splashParticles, _bobberTransform.position, Quaternion.identity);
        float elapsed = 0f;
        while (elapsed < _biteReactionWindow)
        {
            if (_state != FishingState.Biting) yield break;
            elapsed += Time.deltaTime;
            yield return null;
        }

        FailMinigame();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_state == FishingState.Idle || _state == FishingState.Finished) return;

        if (_state == FishingState.Biting)
        {
            CompleteMinigame();
        }
        else
        {
            FailMinigame();
        }
    }

    protected override void FailMinigame()
    {
        if (_state == FishingState.Finished) return;
        _state = FishingState.Finished;

        if (_fishingRoutine != null)
        {
            StopCoroutine(_fishingRoutine);
            _fishingRoutine = null;
        }

        _targetOffsetY = 0f;
        base.FailMinigame();
        OnFishingFailed?.Invoke();

        Action failCallback = _onFailCallback;
        _onSuccessCallback = null;
        _onFailCallback = null;
        failCallback?.Invoke();

        StartCoroutine(FinishAndClose());
    }

    protected override void CompleteMinigame()
    {
        if (_state == FishingState.Finished) return;
        _state = FishingState.Finished;

        if (_fishingRoutine != null)
        {
            StopCoroutine(_fishingRoutine);
            _fishingRoutine = null;
        }

        _targetOffsetY = 15f;
        base.CompleteMinigame();
        OnFishCaught?.Invoke();

        Action successCallback = _onSuccessCallback;
        _onSuccessCallback = null;
        _onFailCallback = null;
        successCallback?.Invoke();

        StartCoroutine(FinishAndClose());
    }

    private IEnumerator FinishAndClose()
    {
        if (_isClosing) yield break;
        _isClosing = true;

        yield return new WaitForSeconds(_endDelay);

        if (MinigameManager.Instance != null)
        {
            MinigameManager.Instance.CloseMinigame(this);
        }
        else
        {
            SetVisible(false);
            ResetMinigame();
        }
    }
}