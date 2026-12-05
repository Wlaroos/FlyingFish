using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LakeFishingMinigame : BaseMinigame
{
    [Header("UI References")]
    [SerializeField] private Slider _reelProgressSlider;
    [SerializeField] private Slider _tensionSlider;
    [SerializeField] private Image _tensionFillImage;

    [Header("Balance Settings")]
    [SerializeField] private float _reelGainPerSecond = 0.28f;
    [SerializeField] private float _reelDecayPerSecond = 0.06f;
    [SerializeField] private float _tensionGainWhileReeling = 0.35f;
    [SerializeField] private float _tensionDropWhenReleased = 0.45f;
    [SerializeField] private float _endDelay = 0.35f;

    [Header("Tension Colors")]
    [SerializeField] private Color _safeTensionColor = new Color(0.2f, 0.85f, 0.4f);
    [SerializeField] private Color _warningTensionColor = new Color(0.95f, 0.75f, 0.15f);
    [SerializeField] private Color _dangerTensionColor = new Color(0.95f, 0.25f, 0.25f);

    public event Action OnFishCaught;
    public event Action OnFishingFailed;

    private Action _onSuccessCallback;
    private Action _onFailCallback;
    private float _reelProgress;
    private float _tension;
    private bool _isRunning;
    private bool _isFinished;
    private bool _isClosing;
    private Coroutine _closeRoutine;

    protected override void Awake()
    {
        base.Awake();
    }

    public void Init(Action onSuccess = null, Action onFail = null)
    {
        ResetMinigame();

        _onSuccessCallback = onSuccess;
        _onFailCallback = onFail;

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.DisableInputs();
        }

        SetVisible(true);
        _isFinished = false;
        _isRunning = true;
        UpdateUI();
    }

    public override void ResetMinigame()
    {
        base.ResetMinigame();

        if (_closeRoutine != null)
        {
            StopCoroutine(_closeRoutine);
            _closeRoutine = null;
        }

        _reelProgress = 0f;
        _tension = 0f;
        _isRunning = false;
        _isFinished = false;
        _isClosing = false;
        _onSuccessCallback = null;
        _onFailCallback = null;
        UpdateUI();
    }

    private void Update()
    {
        if (!_isRunning || _isFinished) return;

        bool isHoldingReel = IsHoldingReelInput();

        if (isHoldingReel)
        {
            _reelProgress += _reelGainPerSecond * Time.deltaTime;
            _tension += _tensionGainWhileReeling * Time.deltaTime;
        }
        else
        {
            _reelProgress -= _reelDecayPerSecond * Time.deltaTime;
            _tension -= _tensionDropWhenReleased * Time.deltaTime;
        }

        _reelProgress = Mathf.Clamp01(_reelProgress);
        _tension = Mathf.Clamp01(_tension);

        UpdateUI();

        if (_tension >= 1f)
        {
            FailMinigame();
        }
        else if (_reelProgress >= 1f)
        {
            CompleteMinigame();
        }
    }

    private bool IsHoldingReelInput()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            return true;

        if (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.eKey.isPressed))
            return true;

        return false;
    }

    private void UpdateUI()
    {
        if (_reelProgressSlider != null)
            _reelProgressSlider.value = _reelProgress;

        if (_tensionSlider != null)
            _tensionSlider.value = _tension;

        if (_tensionFillImage != null)
        {
            if (_tension >= 0.75f)
                _tensionFillImage.color = _dangerTensionColor;
            else if (_tension >= 0.45f)
                _tensionFillImage.color = _warningTensionColor;
            else
                _tensionFillImage.color = _safeTensionColor;
        }
    }

    protected override void FailMinigame()
    {
        if (_isFinished) return;
        _isFinished = true;
        _isRunning = false;

        base.FailMinigame();
        OnFishingFailed?.Invoke();

        Action failCallback = _onFailCallback;
        _onSuccessCallback = null;
        _onFailCallback = null;
        failCallback?.Invoke();

        _closeRoutine = StartCoroutine(FinishAndClose());
    }

    protected override void CompleteMinigame()
    {
        if (_isFinished) return;
        _isFinished = true;
        _isRunning = false;

        base.CompleteMinigame();
        OnFishCaught?.Invoke();

        Action successCallback = _onSuccessCallback;
        _onSuccessCallback = null;
        _onFailCallback = null;
        successCallback?.Invoke();

        _closeRoutine = StartCoroutine(FinishAndClose());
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