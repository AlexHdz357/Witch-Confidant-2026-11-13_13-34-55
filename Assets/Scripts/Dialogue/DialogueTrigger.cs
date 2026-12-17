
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
        NarrativeEventManager narrativeManager =
            NarrativeEventManager.GetInstance();

        DialogueManager dialogueManager =
            DialogueManager.GetInstance();

        if (dialogueManager == null)
            return;

        // Check whether this object/NPC has an available narrative.
        bool hasAvailableNarrative = true;

        if (checkNarrativeAvailability)
        {
            hasAvailableNarrative =
                narrativeManager != null &&
                narrativeManager.HasAvailableInteractionNarrative(transform);
        }

        bool canInteract =
            playerInRange &&
            !dialogueManager.dialogueIsPlaying &&
            hasAvailableNarrative;

        if (visualCue != null)
        {
            visualCue.SetActive(canInteract);
        }

        if (!canInteract ||
            !InputManager.GetInstance().GetInteractPressed())
        {
            return;
        }

        // =================================================
        // NPC NARRATIVE
        // =================================================

        if (interactionMode == InteractionMode.NPCNarrative)
        {
            if (narrativeManager != null)
            {
                narrativeManager.InteractWithNPC(
                    transform,
                    inkJSON
                );
            }
        }

        // =================================================
        // OBJECT DIALOGUE
        // =================================================

        else if (interactionMode == InteractionMode.ObjectDialogue)
        {
            // When availability checking is enabled,
            // use NarrativeEventManager to track completion.
            if (checkNarrativeAvailability)
            {
                if (narrativeManager != null)
                {
                    narrativeManager.InteractWithNPC(
                        transform,
                        inkJSON
                    );
                }
            }
            else
            {
                // Original behavior: unrestricted object dialogue.
                if (inkJSON != null)
                {
                    dialogueManager.EnterDialogueMode(inkJSON);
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

                NarrativeEventManager narrativeManager =
                    NarrativeEventManager.GetInstance();

                if (narrativeManager != null)
                {
                    narrativeManager.QueueNarrative(automaticEventID);
                }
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
