// Adapted from Oğuzhan Yakupoğlu's On Screen Keyboard (see KeyboardLicense.txt).
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Build only when an iPad enters fullscreen. All positions are fractions of
// the canvas so the same keyboard can follow rotation and canvas scaling.
internal sealed class IPadCommandKeyboard
{
    private static readonly string[] Letters = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
    private static readonly string[] Symbols = { "@#$%&*-+()", "/:;!?=_'\"", "[]{}<>\\" };
    private static readonly Color Gold = new Color32(243, 206, 140, 255);
    private static readonly Color KeyColor = new Color32(49, 47, 45, 255);
    private readonly TextInput owner;
    private readonly TMP_InputField field;
    private readonly RectTransform opener, overlay, panel;
    private readonly TMP_Text preview, shift, toggle;
    private readonly TMP_Text[][] keys = new TMP_Text[3][];
    private bool uppercase, symbols;

    public IPadCommandKeyboard(TextInput owner)
    {
        this.owner = owner;
        field = owner.inputField;
        // A button above TMP consumes the tap without selecting a native text field.
        opener = Box(field.transform, "Open keyboard", 0, 0, 1, 1, Color.clear);
        Bind(opener, Open);
        overlay = Box(field.GetComponentInParent<Canvas>().rootCanvas.transform,
            "Command keyboard", 0, 0, 1, 1, new Color(0, 0, 0, .28f));
        Bind(overlay, Close);
        panel = Box(overlay, "Keys", 0, 0, 1, .42f, new Color32(19, 18, 17, 253));
        Bind(panel, null);
        preview = Label(Box(panel, "Draft", .01f, .885f, .80f, .105f, Color.black), "");
        preview.alignment = TextAlignmentOptions.MidlineLeft;
        preview.enableAutoSizing = false;
        preview.fontSize = field.textComponent.fontSize * 1.4f;
        preview.overflowMode = TextOverflowModes.Masking;
        Key("Close", .81f, 0, .18f, Close);

        for (int i = 0; i < 10; i++)
        {
            string digit = ((i + 1) % 10).ToString();
            Key(digit, i * .1f, 1, .1f, () => Append(digit));
        }
        for (int row = 0; row < Letters.Length; row++)
        {
            int count = Letters[row].Length;
            keys[row] = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                int r = row, column = i;
                keys[row][i] = Key("", (10 - count) * .05f + i * .1f, row + 2, .1f,
                    () => Append(keys[r][column].text));
            }
        }
        shift = Key("Shift", 0, 4, .15f, () => {
            if (symbols) Append("~");
            else { uppercase = !uppercase; Refresh(); }
        });
        var delete = Key("Delete", .85f, 4, .15f, null);
        delete.transform.parent.gameObject.AddComponent<KeyboardDeleteKey>().SetTarget(field);
        toggle = Key("#+=", 0, 5, .15f, () => { uppercase = false; symbols = !symbols; Refresh(); });
        Key(",", .15f, 5, .1f, () => Append(","));
        Key("Space", .25f, 5, .45f, () => Append(" "));
        Key(".", .70f, 5, .1f, () => Append("."));
        Key("Send", .80f, 5, .2f, Submit).color = Gold;
        Close();
    }

    public void Enable() => opener.gameObject.SetActive(true);
    public void Disable() { Close(); opener.gameObject.SetActive(false); }
    public void Dispose()
    {
        Close();
        if (opener) Object.Destroy(opener.gameObject);
        if (overlay) Object.Destroy(overlay.gameObject);
    }

    private void Open()
    {
        uppercase = symbols = false;
        Refresh();
        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        ShowDraft(field.text);
        field.onValueChanged.AddListener(ShowDraft);
    }

    private void ShowDraft(string text)
    {
        preview.text = text;
        RefreshDraftAlignment();
    }

    public void RefreshDraftAlignment()
    {
        if (!overlay.gameObject.activeInHierarchy) return;
        // The keyboard edits at the end. Pin that end only while the line overflows.
        preview.alignment = preview.preferredWidth > preview.rectTransform.rect.width
            ? TextAlignmentOptions.MidlineRight
            : TextAlignmentOptions.MidlineLeft;
    }
    private void Close()
    {
        if (field) field.onValueChanged.RemoveListener(ShowDraft);
        if (overlay) overlay.gameObject.SetActive(false);
    }

    private void Submit()
    {
        owner.AcceptStringInput("");
        // A command submitted before the server is ready stays editable.
        if (string.IsNullOrEmpty(field.text)) Close();
    }

    private void Append(string value)
    {
        field.text += value;
        if (uppercase) { uppercase = false; Refresh(); }
    }

    private void Refresh()
    {
        var rows = symbols ? Symbols : Letters;
        toggle.text = symbols ? "ABC" : "#+=";
        shift.text = symbols ? "~" : "Shift";
        shift.color = uppercase ? Gold : Color.white;
        for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < rows[r].Length; i++)
                keys[r][i].text = (uppercase ? char.ToUpperInvariant(rows[r][i]) : rows[r][i]).ToString();
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.color = color;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(x + w, y + h);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void Bind(RectTransform rect, UnityAction press)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.pressedColor = Gold;
        colors.fadeDuration = .04f;
        button.colors = colors;
        if (press != null) button.onClick.AddListener(press);
    }

    private TMP_Text Key(string text, float x, int row, float width, UnityAction press)
    {
        // The single-line command strip shares its height with Close.
        float bottom = row == 0 ? .885f : (5 - row) * .175f + .009f;
        float height = row == 0 ? .105f : .157f;
        var rect = Box(panel, "Key", x + .003f, bottom, width - .006f, height, KeyColor);
        Bind(rect, press);
        return Label(rect, text);
    }

    private TMP_Text Label(RectTransform parent, string text)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchorMin = new Vector2(.04f, .06f);
        label.rectTransform.anchorMax = new Vector2(.96f, .94f);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.raycastTarget = false;
        label.font = field.textComponent.font;
        label.richText = false;
        label.enableWordWrapping = false;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 4;
        label.fontSizeMax = label.fontSize = field.textComponent.fontSize * 2;
        label.text = text;
        return label;
    }
}
