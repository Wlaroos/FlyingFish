using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class BaseMinigame : MonoBehaviour
{
    private CanvasGroup _canvasGroup;

    protected CanvasGroup CanvasGroup
    {
        get
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
            }
            return _canvasGroup;
        }
    }

    protected virtual void Awake()
    {
        CacheCanvasGroup();
    }

    protected void CacheCanvasGroup()
    {
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }
    }

    public virtual void SetVisible(bool visible)
    {
        CacheCanvasGroup();
        if (_canvasGroup == null) return;

        _canvasGroup.alpha = visible ? 1f : 0f;
        _canvasGroup.interactable = visible;
        _canvasGroup.blocksRaycasts = visible;
    }

    public virtual void OnOpened()
    {
    }

    public virtual void OnClosed()
    {
    }

    protected virtual void FailMinigame()
    {
    }

    protected virtual void CompleteMinigame()
    {
    }

    public virtual void ResetMinigame()
    {
    }
}