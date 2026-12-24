using UnityEngine;
using UnityEngine.EventSystems;

namespace FirstDay.Mobile
{
    public sealed class TouchCameraLook : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private ThirdPersonPlayer player;
        private Vector2 lastPosition;
        public void Bind(ThirdPersonPlayer target) => player = target;
        public void OnPointerDown(PointerEventData eventData) => lastPosition = eventData.position;
        public void OnDrag(PointerEventData eventData)
        {
            if (player == null) return;
            Vector2 delta = eventData.position - lastPosition;
            lastPosition = eventData.position;
            player.RotateCamera(delta);
        }
    }
}
