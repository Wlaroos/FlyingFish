using UnityEngine;
using UnityEngine.UI;

public class TwoFrameAnim : MonoBehaviour
{
    [SerializeField] private Sprite _frame1;
    [SerializeField] private Sprite _frame2;
    [SerializeField] private float _frameDuration = 0.2f;

    private SpriteRenderer _sr;
    private Image _image;
    private float _timer;
    private bool _isFrame1Active = true;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _image = GetComponent<Image>();

        if (_sr == null && _image == null)
        {
            Debug.LogWarning($"{nameof(TwoFrameAnim)} on {name} requires a SpriteRenderer or Image component.", this);
            enabled = false;
            return;
        }

        SetSprite(_frame1);
    }

    private void Update()
    {
        if (_frameDuration <= 0f)
        {
            return;
        }

        _timer += Time.deltaTime;

        while (_timer >= _frameDuration)
        {
            _timer -= _frameDuration;
            ToggleFrame();
        }
    }

    private void ToggleFrame()
    {
        _isFrame1Active = !_isFrame1Active;
        SetSprite(_isFrame1Active ? _frame1 : _frame2);
    }

    private void SetSprite(Sprite targetSprite)
    {
        if (_sr != null)
        {
            _sr.sprite = targetSprite;
        }

        if (_image != null)
        {
            _image.sprite = targetSprite;
        }
    }
}