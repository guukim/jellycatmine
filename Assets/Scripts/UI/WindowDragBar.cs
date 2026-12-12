using JellyMine.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JellyMine.UI
{
    public class WindowDragBar : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private WindowController windowController;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            WindowController controller = windowController != null
                ? windowController
                : WindowController.Instance;

            if (controller != null)
            {
                controller.BeginWindowDrag();
            }
        }
    }
}
