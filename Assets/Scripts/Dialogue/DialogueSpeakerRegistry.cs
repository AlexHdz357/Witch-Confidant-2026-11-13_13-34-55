
using System.Collections.Generic;
using UnityEngine;

public class DialogueSpeakerRegistry : MonoBehaviour
{
    [Header("Registered Speakers")]
    [SerializeField] private DialogueBubble[] speakers;

    private Dictionary<string, DialogueBubble> speakerDictionary =
        new Dictionary<string, DialogueBubble>();

    private void Awake()
    {
        speakerDictionary.Clear();

        foreach (DialogueBubble speaker in speakers)
        {
            if (speaker == null)
                continue;

            if (string.IsNullOrWhiteSpace(speaker.SpeakerID))
            {
                Debug.LogWarning(
                    "A DialogueBubble has an empty Speaker ID.",
                    speaker
                );

                continue;
            }

            if (speakerDictionary.ContainsKey(speaker.SpeakerID))
            {
                Debug.LogWarning(
                    "Duplicate speaker ID: " + speaker.SpeakerID
                );

                continue;
            }

            speakerDictionary.Add(
                speaker.SpeakerID,
                speaker
            );
        }
    }

    public DialogueBubble GetBubble(string speakerID)
    {
        if (string.IsNullOrWhiteSpace(speakerID))
            return null;

        if (speakerDictionary.TryGetValue(
            speakerID,
            out DialogueBubble bubble))
        {
            return bubble;
        }

        Debug.LogWarning(
            "No DialogueBubble registered for speaker: " +
            speakerID
        );

        return null;
    }
}
