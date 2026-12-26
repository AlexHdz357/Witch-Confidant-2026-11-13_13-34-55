
using UnityEngine;
using TMPro;

public class DialogueBubble : MonoBehaviour
{
    [Header("Speaker Identity")]
    [SerializeField] private string speakerID;

    [Header("Bubble References")]
    [SerializeField] private GameObject bubbleRoot;
    [SerializeField] private TextMeshProUGUI dialogueText;

    public string SpeakerID => speakerID;
    public TextMeshProUGUI DialogueText => dialogueText;

    private void Awake()
    {
        Hide();
    }

    public void Show()
    {
        if (bubbleRoot != null)
            bubbleRoot.SetActive(true);
    }

    public void Hide()
    {
        if (bubbleRoot != null)
            bubbleRoot.SetActive(false);
    }

    public void PrepareLine(string line)
    {
        if (dialogueText == null)
            return;

        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
    }

    public void SetVisibleCharacters(int amount)
    {
        if (dialogueText != null)
        {
            dialogueText.maxVisibleCharacters = amount;
        }
    }

    public void FinishLine()
    {
        if (dialogueText != null)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }
    }
}
