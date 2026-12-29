using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UpdateImageHeight : MonoBehaviour
{
    void Start()
    {
        LayoutElement layoutElement = GetComponent<LayoutElement>();
        Image imageComponent = GetComponent<Image>();
        RectTransform rectTransform = GetComponent<RectTransform>();
        Sprite sourceSprite = imageComponent.sprite;

        float originalHeight = sourceSprite.rect.height;
        float originalWidth = sourceSprite.rect.width;

        float newHeight = (rectTransform.rect.width * originalHeight) / originalWidth;

        // Set the height
        layoutElement.preferredHeight = newHeight;
    }
}
