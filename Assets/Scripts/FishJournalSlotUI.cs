using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FishJournalSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _fishImage;
    [SerializeField] private TextMeshProUGUI _waterZoneText;
    [SerializeField] private TextMeshProUGUI _caughtCountText;
    [SerializeField] private TextMeshProUGUI _largestWeightText;

    [Header("Uncaught Styling")]
    [SerializeField] private string _unknownName = "???";
    [SerializeField] private Color _uncaughtImageColor = Color.black;
    [SerializeField] private Color _caughtImageColor = Color.white;

    public void SetFishData(FishData fish, int catchCount, float largestWeight)
    {
        if (fish == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        bool isCaught = catchCount > 0;

        if (_nameText != null)
        {
            _nameText.text = isCaught ? fish.fishName : _unknownName;
        }

        if (_fishImage != null)
        {
            _fishImage.sprite = fish.fishImage;
            _fishImage.preserveAspect = true;
            _fishImage.color = isCaught ? _caughtImageColor : _uncaughtImageColor;
        }

        if (_waterZoneText != null)
        {
            _waterZoneText.text = $"Zone: {fish.requiredWaterType}";
        }

        if (_caughtCountText != null)
        {
            _caughtCountText.text = $"Caught: {catchCount}";
        }

        if (_largestWeightText != null)
        {
            _largestWeightText.text = isCaught
                ? $"Largest: {largestWeight:0.##} lbs"
                : "Largest: ---";
        }
    }
}