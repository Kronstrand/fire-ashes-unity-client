using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UIElements;
using UnityEngine.Windows;


public class GameController : MonoBehaviour
{
    Scroller scroller;
    public TMP_Text DisplayText;
    public Client client;
    private GameObject content;
    public UnityEngine.UI.Image hpBox;
    public UnityEngine.UI.Image targetHpBox;
    [SerializeField] private GameObject targetHpPanel;
    [SerializeField] private TMP_Text playerHpLabel;
    [SerializeField] private TMP_Text targetHpLabel;

    public Queue<LoggedAction> IncommingActions = new Queue<LoggedAction>();
    List<LoggedAction> actionLog = new List<LoggedAction>();
    List<GameObject> ShownMoves = new List<GameObject>();
    int lastActionsListIndex = 0;
    public bool AwaitingInput;
    public GameObject TextPrefab;
    public GameObject MovePrefab;

    bool awaiting = false;
    DateTime lastRun;
    public bool FastFarward;

    static string imageIdentifier = "$[img]";
    static string imageIdentifierEnd = "$[imgend]";
    static string possibleMovesIdentifier = "$[pm]";
    static string possibleMovesIdentifierEnd = "$[pmend]";
    static string fastIdentifier = "$[fast]";
    static string fastIdentifierEnd = "$[fastend]";
    const string hpIdentifier = "$[hp]";
    const string targetHpIdentifier = "$[targethp]";
    const string playerNameIdentifier = "$[setPlayerName]";
    const string targetNameIdentifier = "$[setTargetName]";
    const string targetPanelEnable = "$[targetpanelenable]";
    const string targetPanelDisable = "$[targetpaneldisable]";
    private static readonly Regex playerHpRegex = CreateHpRegex(hpIdentifier, "$[hpend]");
    private static readonly Regex targetHpRegex = CreateHpRegex(targetHpIdentifier, "$[targethpend]");
    private static readonly Regex playerNameRegex = CreateHpRegex(playerNameIdentifier, "$[setPlayerNameEnd]");
    private static readonly Regex targetNameRegex = CreateHpRegex(targetNameIdentifier, "$[setTargetNameEnd]");
    private static readonly Regex targetPanelRegex = new Regex(
        Regex.Escape(targetPanelEnable) + "|" + Regex.Escape(targetPanelDisable));
    static string quitIdentifier = "$[quit]";


    async void Awake()
    {
        scroller = GameObject.Find("Scrollbar Vertical").GetComponent<Scroller>();
        content = GameObject.Find("Content");

        client = new Client();
        string localServerIp = "127.0.0.1"; // localhost
        //string serverIp = "192.168.1.184"; // raspberry
        //string serverIp = "77.33.27.6"; //public ip
        string liveServerIp = "fireandashes.duckdns.org";
        int serverPort = 4123; // Ensure this matches the port your server is listening on
        bool isUnityEditor = false;

        bool forceLocal = false; //true to always connect to local
        bool forceLive = false;  //true to always connect to live

#if UNITY_EDITOR
        isUnityEditor = true;
#endif

        if (forceLocal || (!forceLive && isUnityEditor))
            await client.StartClient(localServerIp, serverPort, false, this);
        else
            await client.StartClient(liveServerIp, serverPort, true, this);

    }

    void Update()
    {
        client.ProcessNextRawMessage();
        client.DispatchMessageQueue();   
    }

    // Update is called once per frame
    /*async void Update()
    {
        if (!awaiting)
        {
            awaiting = true;
            await client.ReceiveAsync();
            awaiting = false;
        }
    }*/

    void OnApplicationQuit()
    {
        client.Dispose();
    }


    public void QueueString(string stringToAdd)
    {
        int possibleMoveIndex = stringToAdd.IndexOf(possibleMovesIdentifier);


        stringToAdd = stringToAdd.Replace(possibleMovesIdentifierEnd, "");
        if (possibleMoveIndex != -1)
        {
            if (possibleMoveIndex == 0)
            {
                AddMoves(stringToAdd.Substring(possibleMoveIndex + possibleMovesIdentifier.Length));
            }
            else
            {
                AddDescriptionToActionLog(stringToAdd.Substring(0, possibleMoveIndex));
                AddMoves(stringToAdd.Substring(possibleMoveIndex + possibleMovesIdentifier.Length));
            }
            lastActionsListIndex = actionLog.Count - 1;
        }
        else
        {
            AddDescriptionToActionLog(stringToAdd);
        }
    }

    public void AddDescriptionToActionLog(string description)
    {
        int imageIndex = description.IndexOf(imageIdentifier);
        int imageEndIndex = description.IndexOf(imageIdentifierEnd);

        while (imageIndex != -1)
        {
            if (imageIndex != 0)
                QueueLoggedTextAction(
                    description.Substring(0, imageIndex)); //add before image
            int length = imageEndIndex - imageIndex;
            AddImageToActionLog(description.Substring(imageIndex, length));

            description = description.Substring(imageEndIndex + imageIdentifierEnd.Length); //remove added string

            if (description == "")
                return;

            imageIndex = description.IndexOf(imageIdentifier);
            imageEndIndex = description.IndexOf(imageIdentifierEnd);
        }
        QueueLoggedTextAction(description);
    }

    private void QueueLoggedTextAction(string text)
    {
        if (IncommingActions.Count > 0)
        {
            LoggedAction lastLoggedAction = IncommingActions.Last();
            if (lastLoggedAction.AwaitingMoreText)
            {
                // A UI update isn't the written reply to the player's choice.
                if (ConsumeLeadingUiCommands(ref text))
                    return;

                lastLoggedAction.Text += text;
                lastLoggedAction.AwaitingMoreText = false;
                return;
            }
        }
        IncommingActions.Enqueue(new LoggedAction(text, LogType.Text));
    }

    private void AddMoves(string stringToAdd)
    {
        IncommingActions.Enqueue(
            new LoggedAction(
                stringToAdd,
                LogType.Moves));
    }

    private void AddImageToActionLog(string image)
    {
        GameObject prefab;
        if (image.Contains(imageIdentifier))
        {
            string prefabName = image.Substring(imageIdentifier.Length);
            prefab = Resources.Load<GameObject>(prefabName);
            if (prefab == null)
                return;

            IncommingActions.Enqueue(
                new LoggedAction(prefabName, LogType.Image));
        }
    }

    private void AddContent(LoggedAction loggedAction)
    {
        loggedAction.IsShownInUI = true;

        GameObject prefab;
        if (loggedAction.Type == LogType.Image)
        {
            prefab = Resources.Load<GameObject>(loggedAction.Text);
            if (prefab == null)
                return;

            prefab = Instantiate(prefab);
        }
        else if (loggedAction.Type == LogType.Moves)
        {
            prefab = Instantiate(MovePrefab);
            TMP_Text[] columns = new TMP_Text[3];
            columns[0] = prefab.transform.Find("Column1").GetComponent<TMP_Text>();
            columns[1] = prefab.transform.Find("Column2").GetComponent<TMP_Text>();
            columns[2] = prefab.transform.Find("Column3").GetComponent<TMP_Text>();

            string[] lines = loggedAction.Text.Split('\n');

            addIndents(lines, columns[0]);

            if (lines.Length <= 15)
            {
                AddFewMovesToColumns(lines, columns);
            }
            else
            {
                AddMovesToThreeColumns(lines, columns);
            }
            AwaitingInput = true;
            ShownMoves.Add(prefab);
        }
        else
        {
            prefab = Instantiate(TextPrefab);
            loggedAction.UIText = prefab.GetComponent<TMP_Text>();
            loggedAction.Buffer = loggedAction.Text;

        }
        prefab.transform.SetParent(
                content.transform,
                false);

        if (AwaitingInput && loggedAction.Type != LogType.Moves)
        {
            int secondToLastIndex = content.transform.childCount - 2;

            if (secondToLastIndex >= 0)
            {
                prefab.transform.SetSiblingIndex(secondToLastIndex);
            }
        }
    }

    private void addIndents(string[] lines, TMP_Text textField)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            string processedString = "";
            string bufferString = lines[i];
            while (bufferString.Length > 0)
            {
                if (WouldExceedWidth(processedString, bufferString, textField))
                {
                    if (bufferString.StartsWith(" "))
                        bufferString = bufferString.Substring(1);
                    processedString += $"\n<alpha=#00>{i + 1}) <alpha=#FF>";
                }
                processedString += bufferString.Substring(0, 1);
                bufferString = bufferString.Substring(1, bufferString.Length - 1);
            }
            lines[i] = processedString;
        }
    }

    public void NegateActiveMove()
    {
        for (int i = 0; i < ShownMoves.Count(); i++)
        {
            if (i == ShownMoves.Count() - 1) //last
            {
                if (ShownMoves[i].transform.Find("Column1").GetComponent<TMP_Text>().color == Color.gray)
                    return;
                ShownMoves[i].transform.Find("Column1").GetComponent<TMP_Text>().fontStyle = FontStyles.Strikethrough;
                ShownMoves[i].transform.Find("Column2").GetComponent<TMP_Text>().fontStyle = FontStyles.Strikethrough;
                ShownMoves[i].transform.Find("Column3").GetComponent<TMP_Text>().fontStyle = FontStyles.Strikethrough;
            }
        }
        int count = ShownMoves.Count;
        ShownMoves = new List<GameObject> { ShownMoves[count - 1] };
    }

    public void GrayActiveMove(Color color)
    {
        for (int i = 0; i < ShownMoves.Count(); i++)
        {
            if (i == ShownMoves.Count() - 1) //last
            {
                ShownMoves[i].transform.Find("Column1").GetComponent<TMP_Text>().color = color;
                ShownMoves[i].transform.Find("Column2").GetComponent<TMP_Text>().color = color;
                ShownMoves[i].transform.Find("Column3").GetComponent<TMP_Text>().color = color;
            }
        }
        int count = ShownMoves.Count;
        ShownMoves = new List<GameObject> { ShownMoves[count - 1] };
    }

    private void AddFewMovesToColumns(string[] lines, TMP_Text[] columns)
    {
        string betweenChoiceLineHight = "<line-height=110%>";
        string choiceLineHight = "<line-height=90%>";
        string newActionLine = betweenChoiceLineHight + "\n";

        for (int i = 0; i < lines.Length; i++)
        {
            if (i < 5)
                columns[0].text += choiceLineHight + lines[i] + newActionLine;
            else if (i >= 5 && i < 10)
                columns[1].text += choiceLineHight + lines[i] + newActionLine;
            else
                columns[2].text += choiceLineHight + lines[i] + newActionLine;
        }
    }

    private void AddMovesToThreeColumns(string[] lines, TMP_Text[] columns)
    {
        int abc = lines.Length;
        double d1 = (double)abc / 3;
        int r1 = Round(d1, 2 / 3);

        int bc = lines.Length - r1;
        double d2 = (double)bc / 2;
        int r2 = Round(d2, 1 / 2) + r1;

        for (int i = 0; i < lines.Length; i++)
        {
            int c = i + 1;
            if (c <= r1)
                columns[0].text += lines[i] + "\n";
            else if (c > r1 && c <= r2)
                columns[1].text += lines[i] + "\n";
            else
                columns[2].text += lines[i] + "\n";
        }
    }

    static int Round(double number, double threshold)
    {
        double n = (double)number % 3;
        double t = threshold * 10;
        
        if (n >= t)
            return (int)Math.Ceiling(number);
        
        return (int)Math.Floor(n);
    }


    public static bool WouldExceedWidth(string currentString, string remainingString, TMP_Text uiText)
    {
        if (!currentString.EndsWith(" "))
            return false;

        if (string.IsNullOrEmpty(remainingString))
            return false;    

        string nextWord = Regex.Match(remainingString, @"\S+").Value;

        // Create a temporary copy of the TextMeshProUGUI component
        TMP_Text tempText = Instantiate(uiText);
        tempText.text = currentString + nextWord;

        // Force the TextMeshPro to generate the text
        tempText.ForceMeshUpdate();

        // Check if the width exceeds the preferred width
        bool exceedsWidth = tempText.preferredWidth > uiText.rectTransform.rect.width;

        // Destroy the temporary object after use
        Destroy(tempText.gameObject);

        return exceedsWidth;
    }

    private bool ConsumeLeadingUiCommands(ref string text)
    {
        while (TryConsumeUiCommand(ref text))
        {
            if (text.Length == 0)
                return true;
        }
        return false;
    }

    private bool TryConsumeUiCommand(ref string text)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '$')
            return false;

        if (text.StartsWith(hpIdentifier, StringComparison.Ordinal))
        {
            ChangeHp(ref text);
        }
        else if (text.StartsWith(targetHpIdentifier, StringComparison.Ordinal))
        {
            ChangeTargetHp(ref text);
        }
        else if (text.StartsWith(playerNameIdentifier, StringComparison.Ordinal))
        {
            ApplyHpCommand(ref text, playerNameRegex, SetPlayerName);
        }
        else if (text.StartsWith(targetNameIdentifier, StringComparison.Ordinal))
        {
            ApplyHpCommand(ref text, targetNameRegex, SetTargetName);
        }
        else if (text.StartsWith(targetPanelEnable, StringComparison.Ordinal) ||
                 text.StartsWith(targetPanelDisable, StringComparison.Ordinal))
        {
            ChangeTargetPanel(ref text);
        }
        else
            return false;

        return true;
    }

    public void DisplayNextText()
    {
        LoggedAction bufferedAction = actionLog.Where(l => !string.IsNullOrEmpty(l.Buffer)).FirstOrDefault();
        if (bufferedAction != null)
        {
            if (!FastFarward)
            {
                if ((DateTime.Now - lastRun).TotalMilliseconds <= 40)
                    return;

                //fast text
                if (bufferedAction.Buffer.Length >= fastIdentifier.Length && bufferedAction.Buffer.Substring(0, fastIdentifier.Length) == fastIdentifier)
                {
                    int indexOfFastIdentifierEnd = bufferedAction.Buffer.IndexOf(fastIdentifierEnd);
                    bufferedAction.UIText.text += SubstringByIndex(bufferedAction.Buffer, fastIdentifier.Length, indexOfFastIdentifierEnd);
                    bufferedAction.Buffer = bufferedAction.Buffer.Substring(indexOfFastIdentifierEnd + fastIdentifierEnd.Length);
                }
                else if (TryConsumeUiCommand(ref bufferedAction.Buffer))
                {
                    lastRun = DateTime.Now;
                    return;
                }
                //quit
                else if (bufferedAction.Buffer.Length >= quitIdentifier.Length && bufferedAction.Buffer.Substring(0, quitIdentifier.Length) == quitIdentifier)
                {
                    Application.Quit();
                }
                else
                {
                    //predict if next word should be on next line
                    if (WouldExceedWidth(bufferedAction.UIText.text, bufferedAction.Buffer, bufferedAction.UIText))
                    {
                        bufferedAction.UIText.text += "\n";
                        if (bufferedAction.Buffer.StartsWith(" "))
                            bufferedAction.Buffer = bufferedAction.Buffer.Substring(1);
                    }
                    bufferedAction.UIText.text += bufferedAction.Buffer.Substring(0, 1);
                    bufferedAction.Buffer = bufferedAction.Buffer.Substring(1);
                }

                scroller.LockScrollBarToBottom();
                lastRun = DateTime.Now;
                return;
            }
            else
            {
                ChangeHp(ref bufferedAction.Buffer);
                ChangeTargetHp(ref bufferedAction.Buffer);
                if (bufferedAction.Buffer.Contains(playerNameIdentifier))
                    ApplyHpCommand(ref bufferedAction.Buffer, playerNameRegex, SetPlayerName);
                if (bufferedAction.Buffer.Contains(targetNameIdentifier))
                    ApplyHpCommand(ref bufferedAction.Buffer, targetNameRegex, SetTargetName);
                ChangeTargetPanel(ref bufferedAction.Buffer);

                bufferedAction.UIText.text += bufferedAction.Buffer.Replace(fastIdentifier, "").Replace(fastIdentifierEnd,"");
                bufferedAction.Buffer = "";
                scroller.LockScrollBarToBottom();
            }
        }

        if (IncommingActions.Count > 0)
        {
            if (IncommingActions.Peek().AwaitingMoreText == true && IncommingActions.Count == 1)
                return;

            LoggedAction loggedAction = IncommingActions.Dequeue();

            // Apply leading UI updates in queue order before allocating a text row.
            if (loggedAction.Type == LogType.Text && ConsumeLeadingUiCommands(ref loggedAction.Text))
                return;

            if (AwaitingInput)
                actionLog.Insert(
                    Math.Max(0, actionLog.Count - 2), 
                    loggedAction);
            else
                actionLog.Add(loggedAction);
               
            AddContent(loggedAction);

            if (loggedAction.Type == LogType.Moves)
                lastActionsListIndex = actionLog.Count - 1;

            scroller.LockScrollBarToBottom();
            
            return;
        }
        FastFarward = false;
    }

    private static Regex CreateHpRegex(string start, string end)
    {
        // Consume an unmatched opening tag too, so playback can't stall on it.
        return new Regex(Regex.Escape(start) + @"(?:([^$\r\n]*)" + Regex.Escape(end) + ")?");
    }

    private void ChangeHp(ref string text)
    {
        if (text.Contains(hpIdentifier))
            ApplyHpCommand(ref text, playerHpRegex, SetPlayerHP);
    }

    private void ChangeTargetHp(ref string text)
    {
        if (text.Contains(targetHpIdentifier))
            ApplyHpCommand(ref text, targetHpRegex, SetTargetHP);
    }

    public void SetPlayerName(string playerName) => playerHpLabel.text = playerName;

    public void SetTargetName(string targetName) => targetHpLabel.text = targetName;

    private void ChangeTargetPanel(ref string text)
    {
        text = targetPanelRegex.Replace(text, match =>
        {
            targetHpPanel.SetActive(match.Value == targetPanelEnable);
            return string.Empty;
        }, FastFarward ? -1 : 1);
    }

    private void ApplyHpCommand(ref string text, Regex pattern, Action<string> apply)
    {
        text = pattern.Replace(text, match =>
        {
            if (match.Groups[1].Success)
                apply(match.Groups[1].Value);
            return string.Empty;
        }, FastFarward ? -1 : 1);
    }

    public static string SubstringByIndex(string input, int startIndex, int endIndex)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));
        if (startIndex < 0 || startIndex >= input.Length)
            throw new ArgumentOutOfRangeException(nameof(startIndex), "Start index must be within the bounds of the string.");
        if (endIndex < 0 || endIndex >= input.Length)
            throw new ArgumentOutOfRangeException(nameof(endIndex), "End index must be within the bounds of the string.");
        if (startIndex > endIndex)
            throw new ArgumentException("Start index cannot be greater than end index.");

        int length = endIndex - startIndex;
        return input.Substring(startIndex, length);
    }

    public static string FastText(string text)
    {
        return fastIdentifier + text + fastIdentifierEnd;
    }

    public void SetPlayerHP(string hpState) => SetHp(hpBox, hpState);

    public void SetTargetHP(string hpState) => SetHp(targetHpBox, hpState);

    private static void SetHp(UnityEngine.UI.Image bar, string hpState)
    {
        if (bar == null || string.IsNullOrEmpty(hpState))
            return;

        string[] parts = hpState.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int current) ||
            !int.TryParse(parts[1], out int maximum) || maximum <= 0)
            return;

        bar.fillAmount = Mathf.Clamp01((float)current / maximum);
    }
}
