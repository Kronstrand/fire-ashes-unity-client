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


    void Awake()
    {
        gameController = GetComponent<GameController>();
    }

    void Start()
    {
        // The canvas receives clicks only when a child hasn't handled them.
        inputField.GetComponentInParent<Canvas>().gameObject.AddComponent<ClickToSkip>().input = this;
        inputField.ActivateInputField();
    }

    public void SkipText()
    {
        gameController.FastFarward = true;
    }

    void Update()
    {
        if (!isFullscreenForced && Input.GetMouseButtonDown(0))
        {
            ForceFullscreenIfMaximized();
        }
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
