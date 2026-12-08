using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class GearWarningPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _openTackleBoxButton;

    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();

        if (_closeButton != null)
            _closeButton.onClick.AddListener(Hide);

        if (_openTackleBoxButton != null)
            _openTackleBoxButton.onClick.AddListener(OpenTackleBoxAndHide);

        Hide();
    }

    public void Show(string message)
    {
        if (_messageText != null)
        {
            _messageText.text = message;
        }

        _canvasGroup.alpha = 1f;
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
    }

    public void Hide()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
    }

    private void OpenTackleBoxAndHide()
    {
        TackleBoxUI tackleBoxUI = FindFirstObjectByType<TackleBoxUI>();
        if (tackleBoxUI != null)
        {
            tackleBoxUI.ToggleTackleBox();
        }
        Hide();
    }
}