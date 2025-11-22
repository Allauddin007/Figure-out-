using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LetterSlot : MonoBehaviour
{
    public TMP_Text letterText;
    public bool isLocked = false;

    [Header("Sprites")]
    public Sprite filledSprite;
    public Sprite missingSprite;

    [Header("Highlight Settings")]
    public Color normalColor = Color.white;
    public Color highlightColor = Color.green;

    [Header("Slot Sizes")]
    public Vector2 filledSize = new Vector2(120, 120);
    public Vector2 missingSize = new Vector2(90, 90);

    private Image bg;
    private RectTransform rect;

    private void Awake()
    {
        bg = GetComponent<Image>();
        rect = GetComponent<RectTransform>();
    }

    public void SetLetter(char letter, bool locked)
    {
        isLocked = locked;

        if (locked)
        {
            letterText.text = letter.ToString();
            bg.sprite = filledSprite;
            rect.sizeDelta = filledSize;
        }
        else
        {
            letterText.text = "";
            bg.sprite = missingSprite;
            rect.sizeDelta = missingSize;
        }

        bg.color = normalColor;
    }

    public void FillLetter(char letter)
    {
        if (isLocked) return;

        letterText.text = letter.ToString();
        bg.sprite = filledSprite;
        rect.sizeDelta = missingSize;
    }

    public bool IsFilled()
    {
        return !string.IsNullOrEmpty(letterText.text);
    }

    public char GetLetter()
    {
        return IsFilled() ? letterText.text[0] : ' ';
    }

    public void Highlight(bool state)
    {
        bg.color = state ? highlightColor : normalColor;
    }
}
