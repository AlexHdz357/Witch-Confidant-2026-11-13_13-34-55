
using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{

    public enum InteractionMode
    {
        NPCNarrative,
        ObjectDialogue
    }

    [Header("Interaction Mode")]
    [SerializeField]
    private InteractionMode interactionMode =
    InteractionMode.NPCNarrative;

    [Header("Visual Cue")]
    [SerializeField] private GameObject visualCue;

    [Header("Interaction Settings")]
    [SerializeField] private bool checkNarrativeAvailability = true;

    [Header("Default Ink JSON")]
    [SerializeField] private TextAsset inkJSON;

    [Header("Automatic Narrative")]
    [SerializeField] private bool triggerAutomatically = false;
    [SerializeField] private int automaticEventID;

    private bool playerInRange;
    private bool automaticNarrativeTriggered;

    private void Awake()
    {
        playerInRange = false;
        automaticNarrativeTriggered = false;

        if (visualCue != null)
        {
            visualCue.SetActive(false);
        }
    }

    private void Update()
    {
        bool hasAvailableNarrative = true;

        if (interactionMode == InteractionMode.NPCNarrative)
        {
            hasAvailableNarrative =
                NarrativeEventManager.GetInstance()
                    .HasAvailableInteractionNarrative(transform);
        }

        bool canInteract =
            playerInRange &&
            !DialogueManager.GetInstance().dialogueIsPlaying &&
            hasAvailableNarrative;

        if (visualCue != null)
        {
            visualCue.SetActive(canInteract);
        }

        if (canInteract &&
            InputManager.GetInstance().GetInteractPressed())
        {
            if (interactionMode == InteractionMode.NPCNarrative)
            {
                NarrativeEventManager.GetInstance()
                    .InteractWithNPC(transform, inkJSON);
            }
            else
            {
                if (inkJSON != null)
                {
                    DialogueManager.GetInstance()
                        .EnterDialogueMode(inkJSON);
                }
            }
        }
    }


    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (collider.CompareTag("Player"))
        {
            playerInRange = true;

            if (triggerAutomatically && !automaticNarrativeTriggered)
            {
                automaticNarrativeTriggered = true;

                NarrativeEventManager.GetInstance()
                    .QueueNarrative(automaticEventID);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collider)
    {
        if (collider.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
}
