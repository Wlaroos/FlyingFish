using System;
using System.Collections.Generic;
using UnityEngine;

public class FishingJournal : MonoBehaviour
{
    public static FishingJournal Instance { get; private set; }

    [Serializable]
    public struct FishCatchRecord
    {
        public int catchCount;
        public float largestWeight;

        public bool IsCaught => catchCount > 0;
    }

    [Header("Fish Sources")]
    [SerializeField] private List<FishingDatabase> _databasesToTrack = new List<FishingDatabase>();
    [SerializeField] private List<FishData> _extraFish = new List<FishData>();

    public event Action OnJournalUpdated;

    private readonly List<FishData> _allFish = new List<FishData>();
    private readonly Dictionary<FishData, FishCatchRecord> _records = new Dictionary<FishData, FishCatchRecord>();

    public IReadOnlyList<FishData> AllFish => _allFish;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        PopulateFishCatalog();
    }

    private void PopulateFishCatalog()
    {
        _allFish.Clear();
        _records.Clear();

        HashSet<FishData> seen = new HashSet<FishData>();

        foreach (FishingDatabase db in _databasesToTrack)
        {
            if (db == null || db.FishList == null) continue;

            foreach (FishData fish in db.FishList)
            {
                AddFishToCatalog(fish, seen);
            }
        }

        foreach (FishData fish in _extraFish)
        {
            AddFishToCatalog(fish, seen);
        }
    }

    private void AddFishToCatalog(FishData fish, HashSet<FishData> seen)
    {
        if (fish == null || seen.Contains(fish)) return;

        seen.Add(fish);
        _allFish.Add(fish);
        _records[fish] = new FishCatchRecord
        {
            catchCount = 0,
            largestWeight = 0f
        };
    }

    public void RecordCatch(FishData fish, float weight)
    {
        if (fish == null) return;

        if (!_records.TryGetValue(fish, out FishCatchRecord record))
        {
            _allFish.Add(fish);
            record = new FishCatchRecord();
        }

        record.catchCount += 1;
        if (weight > record.largestWeight)
        {
            record.largestWeight = weight;
        }

        _records[fish] = record;
        OnJournalUpdated?.Invoke();
    }

    public bool TryGetRecord(FishData fish, out FishCatchRecord record)
    {
        if (fish != null && _records.TryGetValue(fish, out record))
        {
            return true;
        }

        record = default;
        return false;
    }

    public int GetCatchCount(FishData fish)
    {
        return TryGetRecord(fish, out FishCatchRecord record) ? record.catchCount : 0;
    }

    public float GetLargestWeight(FishData fish)
    {
        return TryGetRecord(fish, out FishCatchRecord record) ? record.largestWeight : 0f;
    }

    public bool IsCaught(FishData fish)
    {
        return GetCatchCount(fish) > 0;
    }
}