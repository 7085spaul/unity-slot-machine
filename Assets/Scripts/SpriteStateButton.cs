using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Swaps button sprites for normal, highlighted, pressed, and disabled states.
/// The supplied button sheets contain four vertical frames, so this keeps the
/// original cabinet art without requiring separate button prefabs.
/// </summary>
[RequireComponent(typeof(Image))]
[RequireComponent(typeof(Button))]
public sealed class SpriteStateButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    private Image image;
    private Button button;
    private Sprite normalSprite;
    private Sprite highlightedSprite;
    private Sprite pressedSprite;
    private Sprite disabledSprite;
    private bool pointerInside;
    private bool pointerPressed;

    private void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();
    }

    public void Configure(
        Sprite normal,
        Sprite highlighted,
        Sprite pressed,
        Sprite disabled)
    {
        normalSprite = normal;
        highlightedSprite = highlighted;
        pressedSprite = pressed;
        disabledSprite = disabled;
        RefreshSprite();
    }

    public void SetInteractable(bool value)
    {
        if (button != null)
        {
            button.interactable = value;
        }
        RefreshSprite();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        RefreshSprite();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        RefreshSprite();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerPressed = true;
        RefreshSprite();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pointerPressed = false;
        RefreshSprite();
    }

    private void OnDisable()
    {
        pointerInside = false;
        pointerPressed = false;
        RefreshSprite();
    }

    private void RefreshSprite()
    {
        if (image == null)
        {
            return;
        }

        if (button != null && !button.interactable)
        {
            image.sprite = disabledSprite != null ? disabledSprite : normalSprite;
            return;
        }

        if (pointerPressed && pointerInside)
        {
            image.sprite = pressedSprite != null ? pressedSprite : highlightedSprite;
        }
        else
        {
            image.sprite = pointerInside ? highlightedSprite : normalSprite;
        }
    }
}
