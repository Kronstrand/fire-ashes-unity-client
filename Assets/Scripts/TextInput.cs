using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class TextInput : MonoBehaviour
{
    GameController gameController;

    public TMP_InputField inputField;
    private bool isFullscreenForced = false;
    private bool touchInput;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int InstallCommandField(string receiver);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void PositionCommandField(float x, float y, float width, float height);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void RemoveCommandField();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void SetCommandDraft(string value);

    private readonly Vector3[] corners = new Vector3[4];
    private Rect lastBounds;
    private bool previousCapture;
    private IPadCommandKeyboard ipadKeyboard;

    [UnityEngine.Scripting.Preserve]
    public void EnableIPadKeyboard()
    {
        if (ipadKeyboard == null)
            ipadKeyboard = new IPadCommandKeyboard(this);
        ipadKeyboard.Enable();
    }

    [UnityEngine.Scripting.Preserve]
    public void DisableIPadKeyboard() => ipadKeyboard?.Disable();

    private void LateUpdate()
    {
        if (!touchInput || Screen.width == 0 || Screen.height == 0)
            return;

        // The command field is on a screen-space overlay canvas.
        ((RectTransform)inputField.transform).GetWorldCorners(corners);
        var bounds = Rect.MinMaxRect(corners[0].x / Screen.width, 1 - corners[2].y / Screen.height,
            corners[2].x / Screen.width, 1 - corners[0].y / Screen.height);
        if (bounds == lastBounds)
            return;
        lastBounds = bounds;
        ipadKeyboard?.RefreshDraftAlignment();
        PositionCommandField(bounds.x, bounds.y, bounds.width, bounds.height);
    }

    [UnityEngine.Scripting.Preserve]
    public void SaveBrowserDraft(string command) => inputField.text = command;

    [UnityEngine.Scripting.Preserve]
    public void SubmitBrowserCommand() => AcceptStringInput("");

    private void OnDestroy()
    {
        if (!touchInput)
            return;
        ipadKeyboard?.Dispose();
        RemoveCommandField();
        if (inputField != null)
            inputField.onValueChanged.RemoveListener(SetCommandDraft);
        WebGLInput.captureAllKeyboardInput = previousCapture;
    }
#endif


    void Awake()
    {
        gameController = GetComponent<GameController>();
    }

    void Start()
    {
        // The canvas receives clicks only when a child hasn't handled them.
        inputField.GetComponentInParent<Canvas>().gameObject.AddComponent<ClickToSkip>().input = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        touchInput = InstallCommandField(gameObject.name) != 0;
        if (touchInput)
        {
            previousCapture = WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput = false;
            inputField.onValueChanged.AddListener(SetCommandDraft);
            return;
        }
#elif (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        touchInput = true;
        inputField.onSubmit.AddListener(_ => AcceptStringInput(""));
#endif
        if (!touchInput)
            inputField.ActivateInputField();
    }

    public void SkipText()
    {
        gameController.FastFarward = true;
    }

    void Update()
    {
        if (touchInput)
            return;
        if (!isFullscreenForced && Input.GetMouseButtonDown(0))
            ForceFullscreenIfMaximized();
        if (Input.anyKeyDown)
        {
            if (!isFullscreenForced)
                ForceFullscreenIfMaximized();

            if (!inputField.isFocused)
                inputField.ActivateInputField();
        }
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            SkipText();
        }
        if (Input.GetKeyDown(KeyCode.Return))
        {
            AcceptStringInput("");
        }
    }

    public async void AcceptStringInput(string userInput)
    {
        string userInputEcho = userInput;

        if (userInput == "")
        {
            userInput = inputField.text;

            if (userInput.Length >= 3)
            {
                string command = userInput.Substring(0, 2).ToLowerInvariant();
                if (command == "s " || command == "e ")
                {
                    userInputEcho = command.Substring(0, 1);
                }
            }
        }

        if (userInput == "")
        {
            SkipText();
            return;
        }

        if (!gameController.AwaitingInput)
        {
            return;
        }
        gameController.GrayActiveMove(Color.gray);
        ResetInputField();
        gameController.AwaitingInput = false;
        if (string.IsNullOrEmpty(userInput))
            userInput = "l";

        if (userInputEcho == "")
            userInputEcho = userInput;

        LoggedAction loggedAction = new LoggedAction("\n" + userInputEcho + $" - ", LogType.Text);
        loggedAction.AwaitingMoreText = true;
        loggedAction.Text = GameController.FastText(loggedAction.Text);
        gameController.IncommingActions.Enqueue(loggedAction);

        await gameController.client.SendAsync(userInput);
    }

    void ResetInputField()
    {
        inputField.text = null;
        if (!touchInput)
            inputField.ActivateInputField();
    }

    private void ForceFullscreenIfMaximized()
    {
        // Check if the game is in windowed mode but maximized
        if (Screen.fullScreenMode == FullScreenMode.Windowed && IsGameMaximized())
        {
            Debug.Log("Game is maximized but not in fullscreen. Forcing fullscreen mode...");
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;  // Forces fullscreen
            isFullscreenForced = true;  // Prevents this from being triggered multiple times
        }
    }

    private bool IsGameMaximized()
    {
        // On Windows, Unity usually reports the window as maximized if it's using the whole screen area
        return Screen.width == Display.main.systemWidth && Screen.height == Display.main.systemHeight;
    }
}
