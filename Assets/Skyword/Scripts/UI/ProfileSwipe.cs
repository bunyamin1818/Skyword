using UnityEngine;
using UnityEngine.EventSystems;
namespace Skyword.UI
{
    public sealed class ProfileSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public System.Action<int> turn;
        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
        }
        public void OnDrag(PointerEventData e)
        {
        }
        public void OnEndDrag(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.pressPosition, e.pressEventCamera, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var b);
            if (Mathf.Abs(b.x - a.x) > 38 && Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y))
                turn?.Invoke(b.x < a.x ? 1 : -1);
        }
    }
}
