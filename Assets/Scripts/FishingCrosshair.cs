using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class FishingCrosshair : MonoBehaviour
{
    public enum CrosshairState
    {
        Default,
        OutOfRange,
        InRange,
        HoverSolidIce
    }

    [Header("References")]
    [SerializeField] private FishingManager _fishingManager;
    [SerializeField] private PlayerMovement _playerMovement;
    [SerializeField] private RectTransform _canvasRectTransform;

    [Header("Tilemap & Tiles")]
    [SerializeField] private Tilemap _tilemap;
    [SerializeField] private TileBase _solidFreshIceTile;
    [SerializeField] private TileBase _iceFreshHoleTile;
    [SerializeField] private TileBase _iceFreshHole2Tile;
    [SerializeField] private TileBase _iceFreshHole3Tile;
    [SerializeField] private TileBase _solidSaltIceTile;
    [SerializeField] private TileBase _iceSaltHoleTile;
    [SerializeField] private TileBase _iceSaltHole2Tile;
    [SerializeField] private TileBase _iceSaltHole3Tile;
    [SerializeField] private IceRefreeze _refreezeManager;

    [Header("Ice Hole Rules")]
    [SerializeField] private bool _preventAdjacentIceHoles = true;

    [Header("Crosshair Visuals (Stays on Mouse)")]
    [SerializeField] private Image _crosshairImage;
    [SerializeField] private Sprite _defaultSprite;           // Not over valid target
    [SerializeField] private Sprite _outOfRangeSprite;        // Over valid target, but too far
    [SerializeField] private Sprite _inRangeSprite;           // Valid target & in range
    [SerializeField] private Sprite _iceBreakMinigameSprite; // Axe sprite for ice break minigame

    [Header("Tile Overlay Visuals (Appears on Solid Ice in World)")]
    [SerializeField] private SpriteRenderer _tileHighlightRenderer; // World-space SpriteRenderer
    [SerializeField] private Sprite _tileOverlaySprite;             // Hover overlay sprite

    [Header("Scaling & Alignment")]
    [SerializeField] private float _crosshairScale = 1.0f;

    [Header("Minigames")]
    [SerializeField] private MinigameManager _minigameManager;

    private Canvas _rootCanvas;
    private Camera _mainCamera;
    private Vector2 _spritePivotOffset;

    private Vector3Int _currentHoveredCell;
    private bool _hoveredTileIsSalt;
    private CrosshairState _currentState;

    private void Awake()
    {
        _mainCamera = Camera.main;
        _rootCanvas = GetComponentInParent<Canvas>();
        Cursor.visible = false;

        _crosshairImage = GetComponent<Image>();
        if (_rootCanvas != null)
        {
            _canvasRectTransform = _rootCanvas.GetComponent<RectTransform>();
        }

        if (_fishingManager == null)
        {
            _fishingManager = FindFirstObjectByType<FishingManager>();
        }

        _minigameManager = MinigameManager.Instance != null
            ? MinigameManager.Instance
            : FindFirstObjectByType<MinigameManager>();

        if (_tileHighlightRenderer != null)
        {
            _tileHighlightRenderer.sprite = _tileOverlaySprite;
        }
    }

    private void Update()
    {
        UpdateCrosshairState();
        UpdateCrosshairPosition();
        HandleInputActions();
    }

    private void UpdateCrosshairPosition()
    {
        if (Mouse.current == null || _rootCanvas == null) return;
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        if (_rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ||
           (_rootCanvas.renderMode == RenderMode.ScreenSpaceCamera && _rootCanvas.worldCamera == null))
        {
            transform.position = mouseScreenPos + _spritePivotOffset;
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRectTransform, mouseScreenPos, _rootCanvas.worldCamera, out Vector2 localPoint
            );
            transform.localPosition = localPoint + _spritePivotOffset;
        }
    }

    private void UpdateCrosshairState()
    {
        if (_tileHighlightRenderer != null) _tileHighlightRenderer.gameObject.SetActive(false);

        if (IsPointerOverUIElement())
        {
            bool isIceMinigameInteractive = _minigameManager != null &&
                                            _minigameManager.IsMinigameInteractive(typeof(IceBreakMinigame));

            if (isIceMinigameInteractive)
            {
                SetCrosshairVisuals(_iceBreakMinigameSprite);
                SetCrosshairColor(Color.white);
                _currentState = CrosshairState.Default;
                return;
            }
            else
            {
                SetCrosshairVisuals(_defaultSprite);
                SetCrosshairColor(Color.red);
                _currentState = CrosshairState.Default;
                return;
            }
        }

        if (_fishingManager == null || _playerMovement == null || _tilemap == null || _mainCamera == null)
        {
            SetCrosshairVisuals(_defaultSprite);
            SetCrosshairColor(Color.white);
            _currentState = CrosshairState.Default;
            return;
        }

        SetCrosshairColor(Color.white);

        Vector2 mouseScreenPos = Mouse.current != null
            ? (Vector2)Mouse.current.position.ReadValue()
            : (Vector2)Input.mousePosition;
        Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(
            new Vector3(mouseScreenPos.x, mouseScreenPos.y, -_mainCamera.transform.position.z)
        );
        mouseWorldPos.z = 0f;

        Vector2 originPos = _playerMovement.transform.position;
        float distance = Vector2.Distance(originPos, mouseWorldPos);
        bool isInRange = distance <= _fishingManager.MaxCastRange;

        Vector3Int cellPos = _tilemap.WorldToCell(mouseWorldPos);
        TileBase tile = _tilemap.GetTile(cellPos);

        if (tile != null)
        {
            _currentHoveredCell = cellPos;

            bool isFreshSolid = tile == _solidFreshIceTile;
            bool isSaltSolid = tile == _solidSaltIceTile;

            if (isFreshSolid || isSaltSolid)
            {
                _hoveredTileIsSalt = isSaltSolid;
                bool hasAdjacentHole = _preventAdjacentIceHoles && HasAdjacentIceHole(cellPos);

                if (!isInRange || hasAdjacentHole)
                {
                    SetCrosshairVisuals(_outOfRangeSprite);
                    _currentState = CrosshairState.OutOfRange;
                }
                else
                {
                    if (_tileHighlightRenderer != null)
                    {
                        _tileHighlightRenderer.gameObject.SetActive(true);
                        _tileHighlightRenderer.transform.position = _tilemap.GetCellCenterWorld(cellPos);
                    }

                    SetCrosshairVisuals(_inRangeSprite);
                    _currentState = CrosshairState.HoverSolidIce;
                }
                return;
            }
            else
            {
                WaterType? detectedWater = GetWaterAtPosition(mouseWorldPos);
                bool isOverWater = detectedWater.HasValue;

                if (!isOverWater)
                {
                    SetCrosshairVisuals(_defaultSprite);
                    _currentState = CrosshairState.Default;
                    return;
                }
                else
                {
                    if (!isInRange)
                    {
                        SetCrosshairVisuals(_outOfRangeSprite);
                        _currentState = CrosshairState.OutOfRange;
                        return;
                    }
                    else
                    {
                        SetCrosshairVisuals(_inRangeSprite);
                        _currentState = CrosshairState.InRange;
                        return;
                    }
                }
            }
        }

        SetCrosshairVisuals(_defaultSprite);
        _currentState = CrosshairState.Default;
    }

    private bool IsPointerOverUIElement()
    {
        if (Mouse.current == null || EventSystem.current == null) return false;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = mousePos
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        return results.Count > 0;
    }

    private WaterType? GetWaterAtPosition(Vector2 position)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(position);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out WaterZone waterZone))
            {
                return waterZone.WaterType;
            }
        }
        return null;
    }

    private bool IsIceHoleTile(TileBase tile)
    {
        if (tile == null) return false;

        return tile == _iceFreshHoleTile ||
               tile == _iceFreshHole2Tile ||
               tile == _iceFreshHole3Tile ||
               tile == _iceSaltHoleTile ||
               tile == _iceSaltHole2Tile ||
               tile == _iceSaltHole3Tile;
    }

    private bool HasAdjacentIceHole(Vector3Int centerCell)
    {
        Vector3Int[] directions = new Vector3Int[]
        {
            Vector3Int.up,
            Vector3Int.down,
            Vector3Int.left,
            Vector3Int.right
        };

        foreach (var dir in directions)
        {
            TileBase neighborTile = _tilemap.GetTile(centerCell + dir);
            if (IsIceHoleTile(neighborTile))
            {
                return true;
            }
        }
        return false;
    }

    private void HandleInputActions()
    {
        if (_minigameManager != null && _minigameManager.IsMinigameActiveBool)
        {
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (_currentState == CrosshairState.HoverSolidIce &&
                _tilemap != null &&
                PlayerInputs.Instance != null &&
                PlayerInputs.Instance.CanFish)
            {
                if (_preventAdjacentIceHoles && HasAdjacentIceHole(_currentHoveredCell))
                {
                    Debug.LogWarning($"Cannot place an ice hole adjacent to another ice hole at cell {_currentHoveredCell}");
                    return;
                }

                TileBase targetHoleTile = _hoveredTileIsSalt ? _iceSaltHoleTile : _iceFreshHoleTile;

                if (_minigameManager != null)
                {
                    _minigameManager.OpenMinigame(typeof(IceBreakMinigame), minigame =>
                    {
                        IceBreakMinigame iceBreak = (IceBreakMinigame)minigame;
                        iceBreak.transform.SetSiblingIndex(0);
                        iceBreak.Init(_tilemap, _refreezeManager, _currentHoveredCell, targetHoleTile, _hoveredTileIsSalt);
                    });
                }
            }
        }
    }

    private void SetCrosshairVisuals(Sprite targetSprite)
    {
        if (targetSprite != null)
        {
            _crosshairImage.sprite = targetSprite;

            RectTransform rectTransform = _crosshairImage.rectTransform;
            Vector2 spriteSize = targetSprite.rect.size;
            rectTransform.sizeDelta = spriteSize * _crosshairScale;

            Vector2 normalizedPivot = new Vector2(
                targetSprite.pivot.x / spriteSize.x,
                targetSprite.pivot.y / spriteSize.y
            );

            _spritePivotOffset = new Vector2(
                (0.5f - normalizedPivot.x) * rectTransform.sizeDelta.x,
                (0.5f - normalizedPivot.y) * rectTransform.sizeDelta.y
            );
        }
        else
        {
            _spritePivotOffset = Vector2.zero;
        }
    }

    private void SetCrosshairColor(Color color)
    {
        _crosshairImage.color = color;
    }
}