using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class IceRefreeze : MonoBehaviour
{
    [SerializeField] private Tilemap _tilemap;
    [SerializeField] private Tile[] _freezeFreshPhaseTiles; // Assign your stage tiles here, ending with Solid Fresh Ice
    [SerializeField] private Tile[] _freezeSaltPhaseTiles;  // Assign your stage tiles here, ending with Solid Salt Ice
    [SerializeField] private float _refreezeTime = 45f;

    private void Awake()
    {
        if (_tilemap == null)
        {
            _tilemap = GetComponent<Tilemap>();
        }
    }

    public void StartRefreezingTile(Vector3Int cellPosition, bool isSalt = false)
    {
        StartCoroutine(RefreezeRoutine(cellPosition, isSalt));
    }

    private IEnumerator RefreezeRoutine(Vector3Int cellPosition, bool isSalt)
    {
        float timeCount = 0f;
        Tile[] phaseTiles = isSalt ? _freezeSaltPhaseTiles : _freezeFreshPhaseTiles;
        int totalPhases = phaseTiles != null ? phaseTiles.Length : 0;

        if (totalPhases == 0 || _tilemap == null) yield break;

        while (timeCount < _refreezeTime)
        {
            yield return null;
            timeCount += Time.deltaTime;

            float progress = Mathf.Clamp01(timeCount / _refreezeTime);
            int phaseIndex = Mathf.Clamp(Mathf.FloorToInt(progress * totalPhases), 0, totalPhases - 1);

            _tilemap.SetTile(cellPosition, phaseTiles[phaseIndex]);
        }

        _tilemap.SetTile(cellPosition, phaseTiles[totalPhases - 1]);
    }
}