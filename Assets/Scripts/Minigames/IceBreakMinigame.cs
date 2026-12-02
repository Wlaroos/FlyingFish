using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class IceBreakMinigame : BaseMinigame
{
    private Tilemap _tilemap;
    private IceRefreeze _refreezeManager;
    private Vector3Int _currentHoveredCell;
    private TileBase _iceHoleTile;

    [SerializeField] private Sprite[] _iceBreakSprites;
    private List<Image> _iceBreakImages = new List<Image>();
    private List<Image> _clickedImages = new List<Image>();

    // This might be changed to an event or an action instead of setting it up like this
    public void Init(Tilemap tm, IceRefreeze rm, Vector3Int chc, TileBase iht)
    {
        PlayerInputs.Instance.DisableInputs();
        
        _tilemap = tm;
        _refreezeManager = rm;
        _currentHoveredCell = chc;
        _iceHoleTile = iht;

        _clickedImages.Clear();

        foreach (Transform child in transform.GetChild(0))
        {
            Image img = child.GetComponent<Image>();
            Button button = img.GetComponent<Button>();
            _iceBreakImages.Add(img);

            if (button == null)
            {
                button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
            }

            Image capturedImage = img;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnIceImageClicked(capturedImage));
        }
    }

    private void OnIceImageClicked(Image clickedImage)
    {
        if (_iceBreakSprites != null && _iceBreakSprites.Length > 0)
        {
            int randomIndex = Random.Range(0, _iceBreakSprites.Length);
            clickedImage.sprite = _iceBreakSprites[randomIndex];
        }

        _clickedImages.Add(clickedImage);
        Destroy(clickedImage.GetComponent<Button>());

        if (_iceBreakImages.Count > 0 && _clickedImages.Count >= _iceBreakImages.Count)
        {
            CompleteMinigame();
        }
    }

    protected override void FailMinigame()
    {
        base.FailMinigame();
    }

    protected override void CompleteMinigame()
    {
        base.CompleteMinigame();

        _tilemap.SetTile(_currentHoveredCell, _iceHoleTile);
        _refreezeManager.StartRefreezingTile(_currentHoveredCell);

        PlayerInputs.Instance.EnableInputs();

        Destroy(gameObject);
    }
}