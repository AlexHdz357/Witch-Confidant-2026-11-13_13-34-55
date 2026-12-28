
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class NarrativeEventManager : MonoBehaviour
{
    private static NarrativeEventManager instance;

    public static NarrativeEventManager GetInstance()
    {
        return instance;
    }

    // =====================================================
    // PHYSICAL EVENTS
    // =====================================================

    [Serializable]
    public class NarrativeEvent
    {
        public int eventID;
        public Transform npc;
        public Transform destination;
        public float moveSpeed = 2f;

        [Tooltip("Blocks player movement and jumping while this event runs.")]
        public bool blockPlayerMovement = false;
    }

    public List<NarrativeEvent> events = new List<NarrativeEvent>();

    // =====================================================
    // OBJECT VISIBILITY EVENTS
    // =====================================================

    [Serializable]
    public class ObjectVisibilityEvent
    {
        public int eventID;
        public GameObject targetObject;
    }

    [Header("Object Visibility Events")]
    public List<ObjectVisibilityEvent> objectVisibilityEvents =
        new List<ObjectVisibilityEvent>();

    public void SetObjectVisibility(int eventID, bool visible)
    {
        ObjectVisibilityEvent selectedEvent =
            objectVisibilityEvents.Find(e => e.eventID == eventID);

        if (selectedEvent == null)
        {
            Debug.LogWarning(
                "Object visibility event not found: " + eventID
            );
            return;
        }

        if (selectedEvent.targetObject == null)
        {
            Debug.LogWarning(
                "Target object is missing for visibility event: " + eventID
            );
            return;
        }

        selectedEvent.targetObject.SetActive(visible);

        Debug.Log(
            "Object visibility event " + eventID +
            ": " + (visible ? "Shown" : "Hidden")
        );
    }

    // =====================================================
    // DIALOGUE NARRATIVES
    // =====================================================

    public enum TriggerType
    {
        Interaction,
        Automatic,
        Both
    }

    [Serializable]
    public class DialogueNarrative
    {
        [Header("Identity")]
        public int eventID;
        public Transform npc;
        public TextAsset inkJSON;

        [Header("Trigger")]
        public TriggerType triggerType;
        public int priority = 0;

        [Header("Progression")]
        public bool playOnce = true;
        public List<int> requiredEvents = new List<int>();
    }

    [Header("Dialogue Narratives")]
    public List<DialogueNarrative> narratives =
        new List<DialogueNarrative>();

    // =====================================================
    // NARRATIVE STATE
    // =====================================================

    private HashSet<int> completedNarratives =
        new HashSet<int>();

    private Queue<int> automaticQueue =
        new Queue<int>();

    private HashSet<int> queuedNarratives =
        new HashSet<int>();

    private bool narrativeIsPlaying = false;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning(
                "Found more than one NarrativeEventManager!"
            );

            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Update()
    {
        ProcessAutomaticQueue();
    }

    // =====================================================
    // PHYSICAL EVENT EXECUTION
    // =====================================================

    public void PlayEvent(int eventID, Action onComplete)
    {
        NarrativeEvent selectedEvent =
            events.Find(e => e.eventID == eventID);

        if (selectedEvent == null)
        {
            Debug.LogWarning("Event not found: " + eventID);
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(MoveNPC(selectedEvent, onComplete));
    }

    public void PlayEvents(int[] eventIDs, Action onComplete)
    {
        if (eventIDs == null || eventIDs.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(MoveMultipleNPCs(eventIDs, onComplete));
    }

    private IEnumerator MoveMultipleNPCs(
        int[] eventIDs,
        Action onComplete
    )
    {
        List<NarrativeEvent> selectedEvents =
            new List<NarrativeEvent>();

        foreach (int eventID in eventIDs)
        {
            NarrativeEvent selectedEvent =
                events.Find(e => e.eventID == eventID);

            if (selectedEvent == null)
            {
                Debug.LogWarning(
                    "Event not found: " + eventID
                );
                continue;
            }

            if (selectedEvent.npc == null ||
                selectedEvent.destination == null)
            {
                Debug.LogWarning(
                    "Missing NPC or destination: " + eventID
                );
                continue;
            }

            selectedEvents.Add(selectedEvent);
        }

        if (selectedEvents.Count == 0)
        {
            onComplete?.Invoke();
            yield break;
        }

        bool shouldBlockPlayer = selectedEvents.Exists(
             e => e.blockPlayerMovement
);

        if (shouldBlockPlayer)
            SetPlayerMovementBlocked(true);

        bool allArrived = false;

        while (!allArrived)
        {
            allArrived = true;

            foreach (NarrativeEvent e in selectedEvents)
            {
                float targetX = e.destination.position.x;

                if (Mathf.Abs(e.npc.position.x - targetX) > 0.05f)
                {
                    allArrived = false;

                    Vector3 targetPosition = new Vector3(
                        targetX,
                        e.npc.position.y,
                        e.npc.position.z
                    );

                    e.npc.position = Vector3.MoveTowards(
                        e.npc.position,
                        targetPosition,
                        e.moveSpeed * Time.deltaTime
                    );
                }
                else
                {
                    e.npc.position = new Vector3(
                        targetX,
                        e.npc.position.y,
                        e.npc.position.z
                    );
                }
            }

            yield return null;
        }
        if (shouldBlockPlayer)
            SetPlayerMovementBlocked(false);
        onComplete?.Invoke();
    }
    private void SetPlayerMovementBlocked(bool blocked)
    {
        InputManager inputManager = InputManager.GetInstance();

        if (inputManager != null)
        {
            inputManager.SetMovementInputBlocked(blocked);
        }
    }

    private IEnumerator MoveNPC(NarrativeEvent e, Action onComplete)
    {
        if (e.npc == null || e.destination == null)
        {
            Debug.LogWarning(
                "Missing NPC or destination: " + e.eventID
            );

            onComplete?.Invoke();
            yield break;
        }

        if (e.blockPlayerMovement)
            SetPlayerMovementBlocked(true);

        float targetX = e.destination.position.x;

        while (Mathf.Abs(e.npc.position.x - targetX) > 0.05f)
        {
            Vector3 targetPosition = new Vector3(
                targetX,
                e.npc.position.y,
                e.npc.position.z
            );

            e.npc.position = Vector3.MoveTowards(
                e.npc.position,
                targetPosition,
                e.moveSpeed * Time.deltaTime
            );

            yield return null;
        }

        e.npc.position = new Vector3(
            targetX,
            e.npc.position.y,
            e.npc.position.z
        );

        if (e.blockPlayerMovement)
            SetPlayerMovementBlocked(false);

        onComplete?.Invoke();
    }

    // =====================================================
    // NARRATIVE PROGRESSION
    // =====================================================

    public bool HasNarrativeCompleted(int eventID)
    {
        return completedNarratives.Contains(eventID);
    }

    private bool IsNarrativeEligible(DialogueNarrative narrative)
    {
        if (narrative == null || narrative.inkJSON == null)
            return false;

        if (narrative.playOnce &&
            completedNarratives.Contains(narrative.eventID))
            return false;

        foreach (int requiredID in narrative.requiredEvents)
        {
            if (!completedNarratives.Contains(requiredID))
                return false;
        }

        return true;
    }

    private DialogueNarrative GetNextNarrative(
        Transform npc,
        TriggerType requestedTrigger
    )
    {
        DialogueNarrative selected = null;

        foreach (DialogueNarrative narrative in narratives)
        {
            if (narrative.npc != npc)
                continue;

            bool triggerMatches =
                narrative.triggerType == requestedTrigger ||
                narrative.triggerType == TriggerType.Both;

            if (!triggerMatches)
                continue;

            if (!IsNarrativeEligible(narrative))
                continue;

            if (selected == null ||
                narrative.priority > selected.priority)
            {
                selected = narrative;
            }
        }

        return selected;
    }

    // =====================================================
    // PLAYER INTERACTION
    // =====================================================

    public bool HasAvailableInteractionNarrative(Transform npc)
    {
        return GetNextNarrative(npc, TriggerType.Interaction) != null;
    }

    public void InteractWithNPC(
        Transform npc,
        TextAsset defaultInkJSON
    )
    {
        if (DialogueManager.GetInstance() == null)
            return;

        if (DialogueManager.GetInstance().dialogueIsPlaying)
            return;

        if (automaticQueue.Count > 0)
        {
            ProcessAutomaticQueue();
            return;
        }

        DialogueNarrative selected =
            GetNextNarrative(npc, TriggerType.Interaction);

        if (selected != null)
        {
            StartNarrative(selected);
        }
    }

    // =====================================================
    // AUTOMATIC NARRATIVE QUEUE
    // =====================================================

    public void QueueNarrative(int eventID)
    {
        DialogueNarrative narrative =
            narratives.Find(n => n.eventID == eventID);

        if (narrative == null)
        {
            Debug.LogWarning(
                "Narrative not found: " + eventID
            );
            return;
        }

        if (narrative.triggerType != TriggerType.Automatic &&
            narrative.triggerType != TriggerType.Both)
        {
            Debug.LogWarning(
                "Narrative is not configured for automatic triggering: "
                + eventID
            );
            return;
        }

        if (!IsNarrativeEligible(narrative))
            return;

        if (queuedNarratives.Contains(eventID))
            return;

        automaticQueue.Enqueue(eventID);
        queuedNarratives.Add(eventID);

        Debug.Log("Narrative queued: " + eventID);
    }

    private void ProcessAutomaticQueue()
    {
        if (narrativeIsPlaying)
            return;

        if (DialogueManager.GetInstance() == null)
            return;

        if (DialogueManager.GetInstance().dialogueIsPlaying)
            return;

        if (automaticQueue.Count == 0)
            return;

        int eventID = automaticQueue.Dequeue();
        queuedNarratives.Remove(eventID);

        DialogueNarrative narrative =
            narratives.Find(n => n.eventID == eventID);

        if (narrative == null)
            return;

        if (!IsNarrativeEligible(narrative))
            return;

        StartNarrative(narrative);
    }

    // =====================================================
    // START AND COMPLETE NARRATIVES
    // =====================================================

    private void StartNarrative(DialogueNarrative narrative)
    {
        if (narrativeIsPlaying)
            return;

        if (DialogueManager.GetInstance() == null)
            return;

        narrativeIsPlaying = true;

        DialogueManager.GetInstance().EnterDialogueMode(
            narrative.inkJSON,
            () => OnNarrativeCompleted(narrative.eventID)
        );
    }
    private void QueueEligibleAutomaticNarratives()
    {
        foreach (DialogueNarrative narrative in narratives)
        {
            if (narrative.triggerType != TriggerType.Automatic &&
                narrative.triggerType != TriggerType.Both)
                continue;

            if (!IsNarrativeEligible(narrative))
                continue;

            if (queuedNarratives.Contains(narrative.eventID))
                continue;

            QueueNarrative(narrative.eventID);
        }
    }

    private void OnNarrativeCompleted(int eventID)
    {
        DialogueNarrative narrative =
            narratives.Find(n => n.eventID == eventID);

        if (narrative != null && narrative.playOnce)
        {
            completedNarratives.Add(eventID);
        }

        narrativeIsPlaying = false;

        Debug.Log("Narrative completed: " + eventID);
        QueueEligibleAutomaticNarratives();
        ProcessAutomaticQueue();
    }

    // =====================================================
    // CHARACTER TRANSFORMATION EVENTS
    // =====================================================

    [Serializable]
    public class CharacterTransformation
    {
        public int eventID;
        public GameObject character;
    }

    [Header("Character Transformations")]
    [SerializeField] private SpriteRenderer originalPlayerSprite;

    [SerializeField]
    private List<CharacterTransformation>
        characterTransformations =
        new List<CharacterTransformation>();

    public bool TransformCharacter(int eventID)
    {
        if (originalPlayerSprite == null)
        {
            Debug.LogWarning(
                "Original Player SpriteRenderer is not assigned!"
            );
            return false;
        }

        // ID -1 restores the original player.
        if (eventID == -1)
        {
            foreach (CharacterTransformation transformation in characterTransformations)
            {
                if (transformation.character != null)
                    transformation.character.SetActive(false);
            }

            originalPlayerSprite.enabled = true;

            Debug.Log("Restored original player appearance.");

            return true;
        }

        CharacterTransformation selectedTransformation =
            characterTransformations.Find(e => e.eventID == eventID);

        if (selectedTransformation == null ||
            selectedTransformation.character == null)
        {
            Debug.LogWarning(
                "Character transformation not found: " + eventID
            );
            return false;
        }

        // Hide the original player sprite.
        originalPlayerSprite.enabled = false;

        // Hide other transformed characters.
        foreach (CharacterTransformation transformation in characterTransformations)
        {
            if (transformation.character != null)
                transformation.character.SetActive(false);
        }

        // Activate selected character.
        selectedTransformation.character.SetActive(true);

        Debug.Log("Transformed into character: " + eventID);

        return true;
    }
}

