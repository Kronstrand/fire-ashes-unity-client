using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ClickExample : MonoBehaviour
{

    TextInput textInput;

    void Start()
    {
         textInput = GameObject.Find("GameController").GetComponent<TextInput>();

        Button btn = GetComponent<Button>();
        btn.onClick.AddListener(TaskOnClick);
    }

    void TaskOnClick()
    {
        textInput.AcceptStringInput("x"); //x = exit command
    }
}
