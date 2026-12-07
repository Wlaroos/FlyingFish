using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class IceBreakMinigame : BaseMinigame
{
    private Tilemap _tilemap;
    private IceRefreeze _refreezeManager;
    private Vector3Int _currentHoveredCell;
    private TileBase _iceHoleFreshTile;
    private TileBase _iceHoleSaltTile;
    private bool _isSaltIce;

    [Header("Visuals")]
    [SerializeField] private Sprite[] _iceBreakSprites;
    [SerializeField] private Transform _iceContainer;
    [SerializeField] private ParticleSystem _iceBreakParticleSystem;

    private readonly List<Image> _iceBreakImages = new List<Image>();
    private readonly List<Button> _iceBreakButtons = new List<Button>();
    private readonly List<Sprite> _initialSprites = new List<Sprite>();
    private readonly List<Image> _clickedImages = new List<Image>();

    private bool _isCached;
    private bool _isRunning;

    protected override void Awake()
    {
        base.Awake();
        CacheIceRefs();
    }

    private void CacheIceRefs()
    {
        if (_isCached || _iceContainer == null) return;

        _iceBreakImages.Clear();
        _iceBreakButtons.Clear();
        _initialSprites.Clear();

        foreach (Transform child in _iceContainer)
        {
            Image img = child.GetComponent<Image>();
            if (img == null) continue;

            Button button = img.GetComponent<Button>();
            if (button == null)
            {
                button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
            }

            _iceBreakImages.Add(img);
            _iceBreakButtons.Add(button);
            _initialSprites.Add(img.sprite);
        }

        _isCached = true;
    }

    /// <summary>
    /// Initializes the ice-breaking minigame for either fresh or salt water ice.
    /// </summary>
    public void Init(Tilemap tm, IceRefreeze rm, Vector3Int chc, TileBase iht, bool isSalt = false)
    {
        CacheIceRefs();
        ResetMinigame();

        _tilemap = tm;
        _refreezeManager = rm;
        _currentHoveredCell = chc;
        _isSaltIce = isSalt;

        if (isSalt)
        {
            _iceHoleSaltTile = iht;
        }
        else
        {
            _iceHoleFreshTile = iht;
        }

        _isRunning = true;

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.DisableInputs();
        }

        RebindButtons();
        SetVisible(true);
    }

    private void RebindButtons()
    {
        for (int i = 0; i < _iceBreakImages.Count; i++)
        {
            Image img = _iceBreakImages[i];
            Button btn = _iceBreakButtons[i];

            if (img == null || btn == null) continue;

            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnIceImageClicked(img, btn));
        }
    }

    public override void ResetMinigame()
    {
        base.ResetMinigame();
        CacheIceRefs();

        _isRunning = false;
        _tilemap = null;
        _refreezeManager = null;
        _currentHoveredCell = Vector3Int.zero;
        _iceHoleFreshTile = null;
        _iceHoleSaltTile = null;
        _isSaltIce = false;
        _clickedImages.Clear();

        for (int i = 0; i < _iceBreakImages.Count; i++)
        {
            Image img = _iceBreakImages[i];
            Button btn = _iceBreakButtons[i];

            if (img != null && i < _initialSprites.Count)
            {
                img.sprite = _initialSprites[i];
            }

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.interactable = false;
            }
        }
    }

    private void OnIceImageClicked(Image clickedImage, Button clickedButton)
    {
        if (!_isRunning || _clickedImages.Contains(clickedImage)) return;

        if (_iceBreakSprites != null && _iceBreakSprites.Length > 0)
        {
            int randomIndex = Random.Range(0, _iceBreakSprites.Length);
            clickedImage.sprite = _iceBreakSprites[randomIndex];

            if (_iceBreakParticleSystem != null)
            {
                Instantiate(_iceBreakParticleSystem, clickedImage.transform.position, Quaternion.identity);
            }
        }

        _clickedImages.Add(clickedImage);

        if (clickedButton != null)
        {
            clickedButton.interactable = false;
            clickedButton.onClick.RemoveAllListeners();
        }

        if (_iceBreakImages.Count > 0 && _clickedImages.Count >= _iceBreakImages.Count)
        {
            CompleteMinigame();
        }
    }

    protected override void FailMinigame()
    {
        if (!_isRunning) return;
        _isRunning = false;

        base.FailMinigame();

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.EnableInputs();
        }

        CloseViaManager();
    }

    protected override void CompleteMinigame()
    {
        if (!_isRunning) return;
        _isRunning = false;

        base.CompleteMinigame();

        TileBase targetHoleTile = _isSaltIce ? _iceHoleSaltTile : _iceHoleFreshTile;

        if (_tilemap != null && targetHoleTile != null)
        {
            _tilemap.SetTile(_currentHoveredCell, targetHoleTile);
        }

        if (_refreezeManager != null)
        {
            _refreezeManager.StartRefreezingTile(_currentHoveredCell, _isSaltIce);
        }

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.EnableInputs();
        }

        CloseViaManager();
    }

    private void CloseViaManager()
    {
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