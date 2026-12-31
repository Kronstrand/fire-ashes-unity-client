using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class MoveChoiceColumn : MonoBehaviour, IPointerDownHandler, IPointerClickHandler,
    IPointerMoveHandler, IPointerExitHandler
{
    private TMP_Text column;
    private TextInput input;
    private string originalText;
    private string hoveredKey;
    private string pressedKey;

    public void Initialize(TMP_Text text, TextInput textInput)
    {
        column = text;
        input = textInput;
        originalText = text.text;
    }

    private string KeyAt(PointerEventData pointer)
    {
        int index = TMP_TextUtilities.FindIntersectingLink(column, pointer.position, pointer.enterEventCamera);
        return index < 0 ? null : column.textInfo.linkInfo[index].GetLinkID();
    }

    public void OnPointerDown(PointerEventData pointer)
    {
        if (pointer.button == PointerEventData.InputButton.Left)
            pressedKey = KeyAt(pointer);
    }

    public void OnPointerClick(PointerEventData pointer)
    {
        if (pointer.button != PointerEventData.InputButton.Left || pointer.dragging)
            return;

        // The log can scroll under the pointer between press and release.
        string key = pressedKey;
        pressedKey = null;
        if (key != KeyAt(pointer))
            return;

        if (key == null)
            input.SkipText();
        else
            input.AcceptStringInput(key);
    }

    public void OnPointerMove(PointerEventData pointer)
    {
        string key = KeyAt(pointer);
        if (key == hoveredKey)
            return;

        ClearHighlight();
        if (key == null)
            return;

        int start = originalText.IndexOf($"<link=\"{key}\">", StringComparison.Ordinal);
        if (start < 0)
            return;

        int end = originalText.IndexOf("</link>", start, StringComparison.Ordinal);
        if (end < 0)
            return;

        hoveredKey = key;
        column.text = originalText.Insert(end, "</color>").Insert(start, "<color=#F3CE8C>");
    }

    public void OnPointerExit(PointerEventData pointer) => ClearHighlight();

    private void OnDisable()
    {
        pressedKey = null;
        ClearHighlight();
    }

    private void ClearHighlight()
    {
        if (hoveredKey != null && column != null)
            column.text = originalText;
        hoveredKey = null;
    }
}
