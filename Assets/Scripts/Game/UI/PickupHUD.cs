using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace QuickDemo.Game
{
    [DisallowMultipleComponent]
    public class PickupHUD : MonoBehaviour
    {
        public Image Crosshair;
        public GameObject PickupPrompt;
        public Color AvailableColor = new Color(0.25f, 1f, 0.65f, 1f);
        [Min(1f)] public float AvailableScale = 1.7f;
        [Min(0f)] public float TransitionDuration = 0.12f;

        Color m_NormalColor;
        Vector3 m_NormalScale;
        Sequence m_Transition;
        bool m_Available;

        void Awake()
        {
            if (Crosshair != null)
            {
                m_NormalColor = Crosshair.color;
                m_NormalScale = Crosshair.rectTransform.localScale;
                Crosshair.raycastTarget = false;
            }
            if (PickupPrompt != null) PickupPrompt.SetActive(false);
        }

        public void SetPickupAvailable(bool available)
        {
            if (m_Available == available)
                return;
            m_Available = available;
            if (PickupPrompt != null) PickupPrompt.SetActive(available);
            m_Transition?.Kill();
            if (Crosshair == null) return;
            m_Transition = DOTween.Sequence()
                .Join(Crosshair.DOColor(available ? AvailableColor : m_NormalColor, TransitionDuration))
                .Join(Crosshair.rectTransform.DOScale(m_NormalScale * (available ? AvailableScale : 1f), TransitionDuration))
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDestroy);
        }

        void OnDisable()
        {
            m_Transition?.Kill();
            m_Transition = null;
            m_Available = false;
            if (Crosshair != null)
            {
                Crosshair.color = m_NormalColor;
                Crosshair.rectTransform.localScale = m_NormalScale;
            }
            if (PickupPrompt != null) PickupPrompt.SetActive(false);
        }
    }
}
