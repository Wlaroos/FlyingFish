using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct WaterGearRequirement
{
    public WaterType waterType;
    public RodData requiredRod;
    public BaitData requiredBait;
    public LureData requiredLure;
    [Tooltip("Leave blank to use a default message.")]
    public string customWarningMessage;

    public bool IsSatisfiedBy(TackleBoxManager tackleBox, out string missingSummary)
    {
        List<string> missing = new List<string>();

        if (tackleBox == null)
        {
            missingSummary = "You need to swap your gear before fishing here.";
            return false;
        }

        if (requiredRod != null && tackleBox.EquippedRod != requiredRod)
            missing.Add(requiredRod.gearName);

        if (requiredBait != null && tackleBox.EquippedBait != requiredBait)
            missing.Add(requiredBait.gearName);

        if (requiredLure != null && tackleBox.EquippedLure != requiredLure)
            missing.Add(requiredLure.gearName);

        if (missing.Count > 0)
        {
            missingSummary = !string.IsNullOrWhiteSpace(customWarningMessage)
                ? customWarningMessage
                : $"You need to swap your gear to fish here! Required: {string.Join(", ", missing)}.";
            return false;
        }

        missingSummary = string.Empty;
        return true;
    }
}

[RequireComponent(typeof(LineRenderer))]
public class FishingManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement _playerMovement;
    [SerializeField] private Transform _rodTipTransform;
    [SerializeField] private FishingBobber _bobberPrefab;
    [SerializeField] private CaughtFishPopup _fishPopup;
    [SerializeField] private GearWarningPopup _gearWarningPopup;

    [Header("Cast Settings")]
    [SerializeField] private float _maxCastRange = 5f;
    public float MaxCastRange => _maxCastRange;
    [SerializeField] private float _castDuration = 0.6f;

    [Header("Range Visualization")]
    [SerializeField] private bool _showRangeIndicator = true;
    [SerializeField] private int _rangeSegments = 50;
    [SerializeField] private Color _rangeColor = new Color(0f, 1f, 1f, 0.4f);

    [Header("Timing & Mechanics")]
    [SerializeField] private float _baseWaitTime = 2.5f;

    [Header("All Water Databases")]
    [SerializeField] private List<FishingDatabase> _waterDatabases = new List<FishingDatabase>();

    [Header("Water Gear Requirements")]
    [SerializeField] private List<WaterGearRequirement> _waterGearRequirements = new List<WaterGearRequirement>();

    private Dictionary<WaterType, FishingDatabase> _databaseLookup;
    private Dictionary<WaterType, WaterGearRequirement> _gearRequirementLookup;
    private FishingBobber _activeBobber;
    private bool _isFishing = false;
    private LineRenderer _rangeLineRenderer;

    private void Awake()
    {
        InitializePlayerReference();
        BuildDatabaseLookup();
        BuildGearRequirementLookup();
        SetupRangeIndicator();
    }

    private void Update()
    {
        if (_showRangeIndicator && _rangeLineRenderer != null && _playerMovement != null)
        {
            transform.position = _playerMovement.transform.position;
            UpdateRangeIndicator();
        }
    }

    private void InitializePlayerReference()
    {
        if (_playerMovement == null)
            _playerMovement = FindFirstObjectByType<PlayerMovement>();

        if (_playerMovement == null)
            Debug.LogWarning("FishingManager: No PlayerMovement found in scene.");
    }

    private void BuildDatabaseLookup()
    {
        _databaseLookup = new Dictionary<WaterType, FishingDatabase>();
        foreach (var db in _waterDatabases)
        {
            if (db != null && !_databaseLookup.ContainsKey(db.WaterType))
            {
                _databaseLookup.Add(db.WaterType, db);
            }
        }
    }

    private void BuildGearRequirementLookup()
    {
        _gearRequirementLookup = new Dictionary<WaterType, WaterGearRequirement>();
        foreach (var req in _waterGearRequirements)
        {
            if (!_gearRequirementLookup.ContainsKey(req.waterType))
            {
                _gearRequirementLookup.Add(req.waterType, req);
            }
        }
    }

    private void SetupRangeIndicator()
    {
        if (!_showRangeIndicator) return;

        _rangeLineRenderer = GetComponent<LineRenderer>();
        _rangeLineRenderer.positionCount = _rangeSegments + 1;
        _rangeLineRenderer.useWorldSpace = false;
        _rangeLineRenderer.startWidth = 0.05f;
        _rangeLineRenderer.endWidth = 0.05f;

        if (_rangeLineRenderer.sharedMaterial == null)
        {
            _rangeLineRenderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        }
        _rangeLineRenderer.startColor = _rangeColor;
        _rangeLineRenderer.endColor = _rangeColor;

        UpdateRangeIndicator();
    }

    private void UpdateRangeIndicator()
    {
        if (!_showRangeIndicator || _rangeLineRenderer == null) return;

        float angleStep = 360f / _rangeSegments;
        for (int i = 0; i <= _rangeSegments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * _maxCastRange;
            float y = Mathf.Sin(angle) * _maxCastRange;
            _rangeLineRenderer.SetPosition(i, new Vector3(x, y, 0f));
        }
    }

    private void OnEnable() => PlayerInputs.OnInteractPressed += OnInteractPerformed;
    private void OnDisable() => PlayerInputs.OnInteractPressed -= OnInteractPerformed;

    private void OnInteractPerformed()
    {
        if (_playerMovement == null || _isFishing || PlayerInputs.Instance == null || !PlayerInputs.Instance.CanFish) return;

        Vector3 originPos = _playerMovement.transform.position;

        if (TryGetTargetCastPosition(originPos, out Vector3 targetPos, out WaterType? targetWater))
        {
            if (targetWater.HasValue)
            {
                if (!HasRequiredGearForWater(targetWater.Value, out string warningMessage))
                {
                    if (_gearWarningPopup != null)
                    {
                        _gearWarningPopup.Show(warningMessage);
                    }
                    else
                    {
                        Debug.LogWarning(warningMessage);
                    }
                    return;
                }

                StartCoroutine(FishRoutine(targetWater.Value, targetPos));
                PlayerInputs.Instance.DisableInputs();
            }
        }
    }

    public bool HasRequiredGearForWater(WaterType waterType, out string warningMessage)
    {
        warningMessage = string.Empty;

        if (_gearRequirementLookup == null)
        {
            BuildGearRequirementLookup();
        }

        if (_gearRequirementLookup.TryGetValue(waterType, out WaterGearRequirement requirement))
        {
            return requirement.IsSatisfiedBy(TackleBoxManager.Instance, out warningMessage);
        }

        return true;
    }

    private bool TryGetTargetCastPosition(Vector3 originPoint, out Vector3 targetPos, out WaterType? detectedWater)
    {
        targetPos = Vector3.zero;
        detectedWater = null;

        Vector3 mouseScreenPos = Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Input.mousePosition;
        mouseScreenPos.z = -Camera.main.transform.position.z;
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector3 direction = mouseWorldPos - originPoint;
        float distance = direction.magnitude;

        if (distance > _maxCastRange)
        {
            return false;
        }

        targetPos = mouseWorldPos;

        Collider2D[] hits = Physics2D.OverlapPointAll(targetPos);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out WaterZone waterZone))
            {
                detectedWater = waterZone.WaterType;
                break;
            }
        }

        return true;
    }

    private IEnumerator FishRoutine(WaterType waterZoneType, Vector3 targetPos)
    {
        _isFishing = true;
        _playerMovement.SetCanMove(false);

        Transform rodTransform = _rodTipTransform != null ? _rodTipTransform : _playerMovement.transform;

        _activeBobber = Instantiate(_bobberPrefab, rodTransform.position, Quaternion.identity);
        _activeBobber.InitializeLine(rodTransform);

        yield return StartCoroutine(_activeBobber.CastToPosition(targetPos, _castDuration));

        FishingHotspot activeHotspot = GetHotspotAtPosition(targetPos);

        float waitTime = _baseWaitTime;
        if (activeHotspot != null)
            waitTime *= activeHotspot.WaitTimeMultiplier;

        yield return new WaitForSeconds(waitTime);

        yield return StartCoroutine(_activeBobber.TriggerBiteAnimation());

        bool caughtInMinigame = false;
        bool minigameCompleted = false;
        bool opened = false;

        if (MinigameManager.Instance != null)
        {
            if (waterZoneType == WaterType.Lake)
            {
                opened = MinigameManager.Instance.OpenMinigame(typeof(LakeFishingMinigame), minigame =>
                {
                    LakeFishingMinigame lakeFishing = (LakeFishingMinigame)minigame;
                    lakeFishing.Init(
                        onSuccess: () =>
                        {
                            caughtInMinigame = true;
                            minigameCompleted = true;
                        },
                        onFail: () =>
                        {
                            caughtInMinigame = false;
                            minigameCompleted = true;
                        }
                    );
                });
            }

            if (!opened)
            {
                opened = MinigameManager.Instance.OpenMinigame(typeof(IceFishingMinigame), minigame =>
                {
                    IceFishingMinigame iceFishing = (IceFishingMinigame)minigame;
                    iceFishing.Init(
                        onSuccess: () =>
                        {
                            caughtInMinigame = true;
                            minigameCompleted = true;
                        },
                        onFail: () =>
                        {
                            caughtInMinigame = false;
                            minigameCompleted = true;
                        }
                    );
                });
            }
        }

        if (opened)
        {
            while (!minigameCompleted)
            {
                yield return null;
            }
        }
        else
        {
            // Fallback if no matching fishing minigame is registered in MinigameManager
            caughtInMinigame = true;
        }

        if (caughtInMinigame)
        {
            ProcessCatch(waterZoneType, activeHotspot);
        }

        if (_activeBobber != null)
        {
            Destroy(_activeBobber.gameObject);
        }

        if (PlayerInputs.Instance != null)
        {
            PlayerInputs.Instance.EnableInputs();
        }

        _playerMovement.SetCanMove(true);
        _isFishing = false;
    }

    private FishingHotspot GetHotspotAtPosition(Vector2 position)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(position);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out FishingHotspot hotspot))
            {
                return hotspot;
            }
        }
        return null;
    }

    private void ProcessCatch(WaterType zoneType, FishingHotspot hotspot)
    {
        if (!_databaseLookup.TryGetValue(zoneType, out FishingDatabase activeDb))
        {
            Debug.LogWarning($"No FishingDatabase assigned for water type: {zoneType}");
            return;
        }

        FishData caughtFish = FishingDropCalculator.GetRandomCatch(activeDb, hotspot);
        if (caughtFish != null)
        {
            if (hotspot != null)
            {
                Destroy(hotspot.gameObject);
            }

            float caughtWeight = _fishPopup.InitCatch(
                caughtFish.fishName,
                caughtFish.fishImage,
                caughtFish.rarity,
                caughtFish.minMaxWeight
            );

            if (FishingJournal.Instance != null)
            {
                FishingJournal.Instance.RecordCatch(caughtFish, caughtWeight);
            }
        }
        else
        {
            Debug.Log("No fish caught.");
        }
    }

    public FishingDatabase GetDatabaseForWaterType(WaterType waterType)
    {
        if (_databaseLookup == null)
        {
            BuildDatabaseLookup();
        }

        if (_databaseLookup.TryGetValue(waterType, out FishingDatabase db))
        {
            return db;
        }

        Debug.LogWarning(waterType + " was not found in the water databases list!");
        return null;
    }
}