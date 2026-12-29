using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Scroller : MonoBehaviour
{
 
    Scrollbar scrollBar;
    ScrollRect scrollRect;
    public int LockToBottom { get; set; }
    private const int LockCounter  = 2;

    void Awake()
    {
        scrollBar = GetComponent<Scrollbar>();
        scrollRect = GameObject.Find("Scroll View").GetComponent<ScrollRect>();    
    }

    void Start()
    {
        LockToBottom = 10;
    }

    void Update()
    {
        if (LockToBottom > 0)
        {
            scrollRect.normalizedPosition = new Vector2(0, 0);
            LockToBottom--;
        }
    }

    public void LockScrollBarToBottom()
    {
        if (scrollBar.value < 0.01f)
        {
            LockToBottom = LockCounter;
        }
    }
}
