// Adapted from Key.cs and DeleteKey.cs in On Screen Keyboard (see KeyboardLicense.txt).
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class KeyboardDeleteKey : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private TMP_InputField field;
    public void SetTarget(TMP_InputField target) => field = target;

    public void OnPointerDown(PointerEventData pointer)
    {
        if (pointer.button != PointerEventData.InputButton.Left) return;
        StopAllCoroutines();
        StartCoroutine(RepeatPress());
    }

    public void OnPointerUp(PointerEventData pointer) => StopAllCoroutines();
    public void OnPointerExit(PointerEventData pointer) => StopAllCoroutines();

    private IEnumerator RepeatPress()
    {
        float delay = .5f;
        while (!string.IsNullOrEmpty(field.text))
        {
            string value = field.text;
            int end = value.Length - 1;
            if (end > 0 && char.IsSurrogatePair(value, end - 1)) end--;
            field.text = value.Substring(0, end);
            yield return new WaitForSecondsRealtime(delay);
            delay = Mathf.Max(.05f, delay - .1f);
        }
    }
}
