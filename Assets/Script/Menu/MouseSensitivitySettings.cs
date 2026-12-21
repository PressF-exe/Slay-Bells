using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class MouseSensitivitySettings : MonoBehaviour
{
    public const string PreferenceKey = "MouseSensitivity";
    public const float DefaultSensitivity = 2f;

    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(PreferenceKey, DefaultSensitivity));
        slider.onValueChanged.AddListener(SaveSensitivity);
    }

    private void OnDestroy()
    {
        slider.onValueChanged.RemoveListener(SaveSensitivity);
    }

    private void SaveSensitivity(float value)
    {
        PlayerPrefs.SetFloat(PreferenceKey, value);
        PlayerPrefs.Save();
    }
}
