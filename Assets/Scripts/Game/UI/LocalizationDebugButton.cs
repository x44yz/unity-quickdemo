using QuickDemo.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace QuickDemo.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class LocalizationDebugButton : MonoBehaviour
    {
        Button m_Button;

        void Awake()
        {
            m_Button = GetComponent<Button>();
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            gameObject.SetActive(false);
#endif
        }

        void OnEnable()
        {
            m_Button.onClick.AddListener(ToggleLanguage);
            m_Button.interactable = false;
        }

        void OnDisable()
        {
            m_Button.onClick.RemoveListener(ToggleLanguage);
        }

        void Update()
        {
            var manager = LocalizationManager.Instance;
            m_Button.interactable = manager != null && manager.IsReady;
            if (Input.GetKeyDown(KeyCode.F8))
                ToggleLanguage();

            // The FPS input handler only processes gameplay input while the cursor is locked.
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                bool unlock = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = unlock;
            }
        }

        void ToggleLanguage()
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.ToggleLanguage();
        }
    }
}
