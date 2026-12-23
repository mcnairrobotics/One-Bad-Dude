using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Text;

public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;

    private TMP_Text text;
    private string sourceText;
    private float originalFontSize = 0;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
        sourceText = text.text;
        originalFontSize = text.fontSize;
    }

    void Start()
    {
        if(localizationKey != "")
            UpdateText();
    }
    private void OnEnable()
    {
        UpdateText();
    }

    public void UpdateText()
    {
        if (LocalizationManager.Instance == null || string.IsNullOrEmpty(localizationKey))
            return;

        text.text =
            LocalizationManager.Instance.GetText(localizationKey, sourceText);
        text.fontSize = LocalizationManager.Instance.currentLanguage == LocalizationManager.Language.English
            ? originalFontSize
            : originalFontSize / 1.3f;
    }
    public void updateKey(string newKey)
    {
        localizationKey = newKey;
        UpdateText();
    }
    public void clearText()
    {
        text.text = "";
    }
}
