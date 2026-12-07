using UnityEngine;
using UnityEngine.Tilemaps;
public class CameraFollow : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform _target;
    [SerializeField] private Tilemap _boundsTilemap;
    [SerializeField] private Camera _cam;

    [Header("Follow Settings")]
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private bool callCompressBoundsOnStart = true;

    private Vector3 _velocity;
    private Vector3 _minWorldBounds;
    private Vector3 _maxWorldBounds;
    private bool _hasBounds;
    private float zPosition = -10f;

    private void Awake()
    {

    }

    private void Start()
    {
        RecalculateBounds();
    }

    public void RecalculateBounds()
    {
        if (_boundsTilemap == null)
        {
            _hasBounds = false;
            return;
        }

        if (callCompressBoundsOnStart)
        {
            // Trims empty outer cells so erased tiles do not mess with the bounds
            _boundsTilemap.CompressBounds();
        }

        Bounds local = _boundsTilemap.localBounds;
        Vector3 worldMin = _boundsTilemap.LocalToWorld(local.min);
        Vector3 worldMax = _boundsTilemap.LocalToWorld(local.max);

        _minWorldBounds = Vector3.Min(worldMin, worldMax);
        _maxWorldBounds = Vector3.Max(worldMin, worldMax);
        _hasBounds = true;
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            return;
        }

        Vector3 desiredPosition = new Vector3(_target.position.x, _target.position.y, zPosition);

        if (_hasBounds && _cam != null && _cam.orthographic)
        {
            desiredPosition = ClampToTilemapBounds(desiredPosition);
        }

        desiredPosition.z = zPosition;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _velocity, smoothTime);
    }

    private Vector3 ClampToTilemapBounds(Vector3 candidatePos)
    {
        float halfHeight = _cam.orthographicSize;
        float halfWidth = halfHeight * _cam.aspect;

        float minX = _minWorldBounds.x + halfWidth;
        float maxX = _maxWorldBounds.x - halfWidth;
        float minY = _minWorldBounds.y + halfHeight;
        float maxY = _maxWorldBounds.y - halfHeight;

        // If the camera view is wider/taller than the tilemap, center along that axis
        if (minX > maxX)
        {
            candidatePos.x = (_minWorldBounds.x + _maxWorldBounds.x) * 0.5f;
        }
        else
        {
            candidatePos.x = Mathf.Clamp(candidatePos.x, minX, maxX);
        }

        if (minY > maxY)
        {
            candidatePos.y = (_minWorldBounds.y + _maxWorldBounds.y) * 0.5f;
        }
        else
        {
            candidatePos.y = Mathf.Clamp(candidatePos.y, minY, maxY);
        }

        return candidatePos;
    }

    private void OnDrawGizmosSelected()
    {
        if (_boundsTilemap == null)
        {
            return;
        }

        Bounds local = _boundsTilemap.localBounds;
        Vector3 worldMin = _boundsTilemap.LocalToWorld(local.min);
        Vector3 worldMax = _boundsTilemap.LocalToWorld(local.max);
        Vector3 min = Vector3.Min(worldMin, worldMax);
        Vector3 max = Vector3.Max(worldMin, worldMax);
        Vector3 center = (min + max) * 0.5f;
        Vector3 size = max - min;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, size);
    }
}