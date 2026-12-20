using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GameBrightness
{
    private const string PreferenceKey = "GameBrightness";
    public const float Minimum = 0.6f;
    public const float Maximum = 1.5f;

    private static ColorAdjustments adjustment;

    public static float Value => Mathf.Clamp(PlayerPrefs.GetFloat(PreferenceKey, 1f), Minimum, Maximum);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        var root = new GameObject("Game Brightness");
        Object.DontDestroyOnLoad(root);
        var volume = root.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10000f;
        volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        adjustment = volume.sharedProfile.Add<ColorAdjustments>(false);
        Apply(Value);
    }

    public static void Set(float value)
    {
        value = Mathf.Clamp(value, Minimum, Maximum);
        PlayerPrefs.SetFloat(PreferenceKey, value);
        Apply(value);
    }

    private static void Apply(float value)
    {
        if (adjustment == null)
            return;

        adjustment.postExposure.overrideState = !Mathf.Approximately(value, 1f);
        adjustment.postExposure.value = Mathf.Log(value, 2f);
    }
}
