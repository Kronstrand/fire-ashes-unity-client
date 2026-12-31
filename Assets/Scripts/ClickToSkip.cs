using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ClickToSkip : MonoBehaviour, IPointerClickHandler
{
    [System.NonSerialized] public TextInput input;

    public void OnPointerClick(PointerEventData pointer)
    {
        if (pointer.button != PointerEventData.InputButton.Left || pointer.dragging)
            return;

        // Some controls, such as scrollbars, handle presses but not clicks.
        var target = pointer.pointerPressRaycast.gameObject;
        if (target != null && target.GetComponentInParent<Selectable>() == null)
            input.SkipText();
    }
}
