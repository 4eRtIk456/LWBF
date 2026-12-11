
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LanternEnergyUI : MonoBehaviour
{
    [SerializeField] private LanternEnergy _energy;
    [SerializeField] private Slider _energySlider;
    [SerializeField] private TMP_Text _energyText;

    private void OnEnable()
    {
        if (_energy != null)
        {
            _energy.OnEnergyChanged += UpdateDisplay;
            RefreshDisplay();
        }
    }

    private void Start()
    {
        RefreshDisplay();
    }

    private void OnDisable()
    {
        if (_energy != null)
        {
            _energy.OnEnergyChanged -= UpdateDisplay;
        }
    }

    private void RefreshDisplay()
    {
        if (_energy == null)
        {
            return;
        }

        UpdateDisplay(
            _energy.CurrentEnergy,
            _energy.MaximumEnergy
        );
    }

    private void UpdateDisplay(float current, float maximum)
    {
        if (_energySlider != null)
        {
            _energySlider.minValue = 0f;
            _energySlider.maxValue = 1f;

            _energySlider.value = maximum > 0f
                ? current / maximum
                : 0f;
        }

        if (_energyText != null)
        {
            _energyText.text = "Lantern                                      " +
                Mathf.CeilToInt(current) +
                "/" +
                Mathf.CeilToInt(maximum);
        }
    }
}
