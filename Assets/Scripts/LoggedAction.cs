using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LoggedAction
{
    public string Text;
    public LogType Type;
    public bool IsShownInUI;
    public string Buffer;
    public TMP_Text UIText;
    public Transform BeforeMenu;
    public bool AwaitingMoreText;

    public LoggedAction(string text, LogType type)
    {
        Text = text;
        Type = type;
    }
}

public enum LogType
{
    Text,
    Moves,
    Image
}