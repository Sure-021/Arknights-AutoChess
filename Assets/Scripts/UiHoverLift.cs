using UnityEngine;
using UnityEngine.EventSystems;

namespace ArknightsAutoChess
{
    /// <summary>Smooth hover "lift" (slight scale-up) for UI buttons and shop cards.</summary>
    public class UiHoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public float HoverScale = 1.04f;
        public float Speed = 14f;
        public event System.Action OnHoverEnter;
        public event System.Action OnHoverExit;
        private bool _hover;

        private void OnEnable()
        {
            _hover = false;
            transform.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            if (_hover)
            {
                _hover = false;
                OnHoverExit?.Invoke();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            OnHoverEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            OnHoverExit?.Invoke();
        }

        private void Update()
        {
            float t = _hover ? HoverScale : 1f;
            var target = new Vector3(t, t, 1f);
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * Speed));
        }
    }
}
