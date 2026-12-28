using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace QuickDemo.Engine
{
    [Serializable]
    public class LocalizedTMPFont : LocalizedAsset<TMP_FontAsset> { }

    /// <summary>Binds a TMP label to a String Table entry and a localized font asset.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] LocalizedString m_StringReference = new LocalizedString();
        [SerializeField] LocalizedTMPFont m_FontReference = new LocalizedTMPFont
        {
            TableReference = "UI Fonts",
            TableEntryReference = "Default"
        };

        TMP_Text m_Text;

        public LocalizedString StringReference => m_StringReference;
        public LocalizedTMPFont FontReference => m_FontReference;

        void Awake()
        {
            m_Text = GetComponent<TMP_Text>();
        }

        void OnEnable()
        {
            m_StringReference.StringChanged += UpdateText;
            m_FontReference.AssetChanged += UpdateFont;
        }

        void OnDisable()
        {
            m_StringReference.StringChanged -= UpdateText;
            m_FontReference.AssetChanged -= UpdateFont;
        }

        void UpdateText(string value)
        {
            m_Text.text = value;
        }

        void UpdateFont(TMP_FontAsset font)
        {
            if (font != null)
                m_Text.font = font;
        }
    }
}
