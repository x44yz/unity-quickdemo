using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace QuickDemo.Engine
{
    /// <summary>Owns the selected language; translations and fonts live in Localization tables.</summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public class LocalizationManager : MonoBehaviour
    {
        public const string EnglishLocaleCode = "en";
        public const string ChineseLocaleCode = "zh-Hans";
        public const string LanguagePreferenceKey = "QuickDemo.Language";

        public static LocalizationManager Instance { get; private set; }

        public event Action<Locale> LanguageChanged;

        bool m_Initialized;

        public bool IsReady => m_Initialized
            && LocalizationSettings.InitializationOperation.IsDone
            && LocalizationSettings.InitializationOperation.Status == AsyncOperationStatus.Succeeded;

        public Locale CurrentLocale => m_Initialized ? LocalizationSettings.SelectedLocale : null;
        public string CurrentLanguageCode => CurrentLocale != null ? CurrentLocale.Identifier.Code : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        IEnumerator Start()
        {
            if (Instance != this)
                yield break;

            if (!LocalizationSettings.HasSettings)
            {
                Debug.LogError("Localization Settings are missing. Run Tools/Quick Demo/Localization/Setup.", this);
                yield break;
            }

            var initialization = LocalizationSettings.InitializationOperation;
            yield return initialization;
            if (initialization.Status != AsyncOperationStatus.Succeeded || LocalizationSettings.SelectedLocale == null)
            {
                Debug.LogError($"Localization initialization failed: {initialization.OperationException}", this);
                yield break;
            }

            m_Initialized = true;
            OnSelectedLocaleChanged(LocalizationSettings.SelectedLocale);
        }

        /// <summary>Returns false while loading, or when the locale is unsupported.</summary>
        public bool SetLanguage(string localeCode)
        {
            if (!IsReady || string.IsNullOrWhiteSpace(localeCode))
                return false;

            var locale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);
            if (locale == null)
            {
                Debug.LogWarning($"Unsupported locale: {localeCode}", this);
                return false;
            }

            LocalizationSettings.SelectedLocale = locale;
            return true;
        }

        public void ToggleLanguage()
        {
            SetLanguage(CurrentLanguageCode == ChineseLocaleCode ? EnglishLocaleCode : ChineseLocaleCode);
        }

        void OnSelectedLocaleChanged(Locale locale)
        {
            if (locale == null)
                return;

            PlayerPrefs.SetString(LanguagePreferenceKey, locale.Identifier.Code);
            PlayerPrefs.Save();
            if (m_Initialized)
                LanguageChanged?.Invoke(locale);
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;

            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            Instance = null;
        }
    }
}
