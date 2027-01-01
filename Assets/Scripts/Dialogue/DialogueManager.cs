using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ink.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DialogueManager : MonoBehaviour
{
    [Header("Params")]
    [SerializeField] private float typingSpeed = 0.04f;

    [Header("Submit Cooldown")]
    [SerializeField] private float submitCooldownDuration = 1.5f;
    private float submitCooldownUntil = 0f;

    [Header("Auto Advance")]
    [SerializeField] private float autoAdvanceDelay = 2f;

    private bool autoAdvanceEnabled = false;
    private Coroutine autoAdvanceCoroutine;
    private bool preventAutoAdvanceForCurrentLine = false;

    private bool awaitingTransformation = false;

    private int pendingTransformationID = -1;

    [Header("Load Globals JSON")]
    [SerializeField] private TextAsset loadGlobalsJSON;

    [Header("Dialogue UI")]
    [SerializeField] private GameObject portraitFrame;
    [SerializeField] private GameObject speakerFrame;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject continueIcon;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI displayNameText;
    [SerializeField] private Animator portraitAnimator;

    [Header("Overhead Dialogue")]
    [SerializeField] private DialogueSpeakerRegistry speakerRegistry;

    private bool overheadDialogueMode = false;
    private string currentSpeakerID = "";
    private DialogueBubble activeBubble;

    private Animator layoutAnimator;
    private Action onDialogueComplete;

    [Header("Choices UI")]
    [SerializeField] private GameObject[] choices;
    private TextMeshProUGUI[] choicesText;

    [Header("Narrative Events")]
    [SerializeField] private NarrativeEventManager narrativeEventManager;

    [Header("Dialogue Audio")]
    [SerializeField] private DialogueAudioInfoSO defaultAudioInfo;
    [SerializeField] private DialogueAudioInfoSO[] audioInfos;
    [SerializeField] private bool makePredictable;

    private DialogueAudioInfoSO currentAudioInfo;
    private Dictionary<string, DialogueAudioInfoSO> audioInfoDictionary;
    private AudioSource audioSource;

    [Header("Interaction Sounds")]
    [SerializeField] private AudioSource interactionAudioSource;

    [System.Serializable]
    public class InteractionSound
    {
        public string id;
        public AudioClip clip;
    }

    [SerializeField] private InteractionSound[] interactionSounds;

    private Dictionary<string, AudioClip> interactionSoundDictionary;

    // =====================================================
    // BACKGROUND MUSIC
    // =====================================================

    [Header("Background Music")]
    [SerializeField] private AudioSource musicAudioSource;
    [SerializeField] private AudioClip[] musicTracks;
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 1f;

    private int currentMusicID = -1;
    private bool musicLoopEnabled = false;


    private Story currentStory;

    public bool dialogueIsPlaying { get; private set; }
    public bool ShouldLockPlayerMovement { get; private set; }

    private bool canContinueToNextLine = false;
    private bool isWaitingForEvent = false;

    // Disables character typing sounds during object narration.
    private bool suppressTypingSounds = false;

    // Stores position events until the player advances past their dialogue lines.
    private readonly Queue<int[]> pendingPositionEvents =
        new Queue<int[]>();

    private Coroutine displayLineCoroutine;

    private static DialogueManager instance;

    private const string SPEAKER_TAG = "speaker";
    private const string PORTRAIT_TAG = "portrait";
    private const string LAYOUT_TAG = "layout";
    private const string AUDIO_TAG = "audio";
    private const string PAUSE_TAG = "pause";
    private const string POSITION_TAG = "position";
    private const string SHOW_TAG = "show";
    private const string HIDE_TAG = "hide";
    private const string TRANSITION_TAG = "transition";
    private const string MODE_TAG = "mode";
    private const string TRANSFORM_TAG = "transform";

    // Music tags.
    private const string MUSIC_TAG = "music";
    private const string LOOP_TAG = "loop";
    private const string STOP_TAG = "stop";

    // Inline portrait syntax: <portrait:angry>
    private const string INLINE_PORTRAIT_START = "<portrait:";
    private const char INLINE_PORTRAIT_END = '>';

    // Stores a portrait change and the character position where it happens.
    private class PortraitChange
    {
        public int characterIndex;
        public string portraitName;

        public PortraitChange(int characterIndex, string portraitName)
        {
            this.characterIndex = characterIndex;
            this.portraitName = portraitName;
        }
    }

    private DialogueVariables dialogueVariables;
    private float dialoguePause = 0f;


    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning(
                "Found more than one Dialogue Manager in the scene"
            );

            Destroy(gameObject);
            return;
        }

        instance = this;

        dialogueVariables = new DialogueVariables(loadGlobalsJSON);

        // AudioSource for character typing sounds.
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // Separate AudioSource for object interaction sounds.
        if (interactionAudioSource == null)
        {
            interactionAudioSource = gameObject.AddComponent<AudioSource>();
        }

        interactionAudioSource.playOnAwake = false;
        interactionAudioSource.spatialBlend = 0f;

        // Dedicated AudioSource for background music.
        if (musicAudioSource == null)
        {
            musicAudioSource = gameObject.AddComponent<AudioSource>();
        }

        musicAudioSource.playOnAwake = false;
        musicAudioSource.loop = false;
        musicAudioSource.spatialBlend = 0f;
        musicAudioSource.volume = musicVolume;

        currentAudioInfo = defaultAudioInfo;
    }

    public static DialogueManager GetInstance()
    {
        return instance;
    }

    private void Start()
    {
        ShouldLockPlayerMovement = false;
        dialogueIsPlaying = false;
        dialoguePanel.SetActive(false);

        layoutAnimator = dialoguePanel.GetComponent<Animator>();

        choicesText = new TextMeshProUGUI[choices.Length];

        int index = 0;

        foreach (GameObject choice in choices)
        {
            choicesText[index] =
                choice.GetComponentInChildren<TextMeshProUGUI>();

            index++;
        }

        InitializeAudioInfoDictionary();
        InitializeInteractionSoundDictionary();
    }


    // =====================================================
    // AUDIO INITIALIZATION
    // =====================================================

    private void InitializeAudioInfoDictionary()
    {
        audioInfoDictionary =
            new Dictionary<string, DialogueAudioInfoSO>();

        if (defaultAudioInfo != null)
        {
            audioInfoDictionary[defaultAudioInfo.id] = defaultAudioInfo;
        }

        foreach (DialogueAudioInfoSO audioInfo in audioInfos)
        {
            if (audioInfo == null)
                continue;

            if (audioInfoDictionary.ContainsKey(audioInfo.id))
            {
                Debug.LogWarning(
                    "Duplicate dialogue audio ID: " + audioInfo.id
                );

                continue;
            }

            audioInfoDictionary.Add(audioInfo.id, audioInfo);
        }
    }

    private void InitializeInteractionSoundDictionary()
    {
        interactionSoundDictionary = new Dictionary<string, AudioClip>();

        foreach (InteractionSound sound in interactionSounds)
        {
            if (sound == null || sound.clip == null)
                continue;

            if (string.IsNullOrWhiteSpace(sound.id))
            {
                Debug.LogWarning("Interaction sound has an empty ID.");
                continue;
            }

            string soundID = sound.id.Trim();

            if (interactionSoundDictionary.ContainsKey(soundID))
            {
                Debug.LogWarning(
                    "Duplicate interaction sound ID: " + soundID
                );

                continue;
            }

            interactionSoundDictionary.Add(soundID, sound.clip);
        }
    }

    private void SetCurrentAudioInfo(string id)
    {
        DialogueAudioInfoSO audioInfo = null;

        audioInfoDictionary.TryGetValue(id, out audioInfo);

        if (audioInfo != null)
        {
            currentAudioInfo = audioInfo;
        }
        else
        {
            Debug.LogWarning(
                "Failed to find dialogue audio info for ID: " + id
            );
        }
    }

    private void PlayInteractionSound(string soundID)
    {
        if (interactionSoundDictionary == null)
        {
            Debug.LogWarning(
                "Interaction sound dictionary has not been initialized."
            );

            return;
        }

        if (interactionSoundDictionary.TryGetValue(
            soundID, out AudioClip clip))
        {
            if (clip != null)
            {
                interactionAudioSource.PlayOneShot(clip);
            }
        }
        else
        {
            Debug.LogWarning(
                "Interaction sound not found: " + soundID
            );
        }
    }


    // =====================================================
    // BACKGROUND MUSIC CONTROL
    // =====================================================

    private void PlayMusic(int musicID)
    {
        if (musicTracks == null ||
            musicID < 0 ||
            musicID >= musicTracks.Length)
        {
            Debug.LogWarning(
                "Invalid music ID: " + musicID
            );

            return;
        }

        AudioClip selectedMusic = musicTracks[musicID];

        if (selectedMusic == null)
        {
            Debug.LogWarning(
                "Music clip is missing for ID: " + musicID
            );

            return;
        }

        currentMusicID = musicID;

        musicAudioSource.Stop();

        musicAudioSource.clip = selectedMusic;
        musicAudioSource.loop = musicLoopEnabled;
        musicAudioSource.volume = musicVolume;

        musicAudioSource.Play();

        Debug.Log(
            "Playing music ID: " + musicID
        );
        Debug.Log("========== MUSIC DEBUG ==========");
        Debug.Log("Music ID: " + musicID);
        Debug.Log("Clip: " + musicAudioSource.clip);
        Debug.Log("Is Playing: " + musicAudioSource.isPlaying);
        Debug.Log("Music Volume: " + musicAudioSource.volume);
        Debug.Log("AudioListener Volume: " + AudioListener.volume);
        Debug.Log("AudioSource Muted: " + musicAudioSource.mute);
        Debug.Log("=================================");
    }

    private void SetMusicLoop(bool loop)
    {
        musicLoopEnabled = loop;

        musicAudioSource.loop = loop;

        Debug.Log(
            "Music loop: " + (loop ? "ON" : "OFF")
        );
    }

    private void StopMusic(int musicID)
    {
        if (currentMusicID != musicID)
            return;

        musicAudioSource.Stop();

        musicAudioSource.clip = null;

        currentMusicID = -1;

        Debug.Log(
            "Stopped music ID: " + musicID
        );
    }


    // =====================================================
    // DIALOGUE UI
    // =====================================================

    private void SetDialogueMode(bool overhead)
    {
        overheadDialogueMode = overhead;

        // Screen dialogue locks movement.
        // Overhead dialogue allows movement.
        ShouldLockPlayerMovement = !overhead;

        // Hide the previous character's bubble.
        if (activeBubble != null)
        {
            activeBubble.Hide();
            activeBubble = null;
        }

        if (overhead)
        {
            // Find the current speaker's bubble.
            if (speakerRegistry != null)
            {
                activeBubble = speakerRegistry.GetBubble(
                    currentSpeakerID
                );
            }

            // Hide the large dialogue interface.
            if (dialoguePanel != null)
                dialoguePanel.SetActive(false);
        }
        else
        {
            // Restore the large dialogue interface.
            if (dialoguePanel != null)
                dialoguePanel.SetActive(true);

            SetCharacterFramesVisible(true);
        }
    }

    private void SetCharacterFramesVisible(bool visible)
    {
        if (portraitFrame != null)
            portraitFrame.SetActive(visible);

        if (speakerFrame != null)
            speakerFrame.SetActive(visible);
    }

    // Returns true while the Submit cooldown is active.
    private bool IsSubmitOnCooldown()
    {
        return Time.unscaledTime < submitCooldownUntil;
    }

    private void TryStartAutoAdvance()
    {
        if (!autoAdvanceEnabled)
            return;

        if (!dialogueIsPlaying)
            return;

        if (!canContinueToNextLine)
            return;

        if (preventAutoAdvanceForCurrentLine)
            return;

        if (isWaitingForEvent)
            return;

        if (currentStory.currentChoices.Count > 0)
            return;

        // Prevent multiple countdowns.
        if (autoAdvanceCoroutine != null)
            return;

        autoAdvanceCoroutine = StartCoroutine(AutoAdvanceDialogue());
    }

    private IEnumerator AutoAdvanceDialogue()
    {
        yield return new WaitForSecondsRealtime(autoAdvanceDelay);

        autoAdvanceCoroutine = null;

        // Check everything again before advancing.
        if (!autoAdvanceEnabled)
            yield break;

        if (!dialogueIsPlaying)
            yield break;

        if (!canContinueToNextLine)
            yield break;

        if (preventAutoAdvanceForCurrentLine)
            yield break;

        if (isWaitingForEvent)
            yield break;

        if (currentStory.currentChoices.Count > 0)
            yield break;

        ContinueStory();
    }

    private void StopAutoAdvance()
    {
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }
    }

    private void Update()
    {
        // Toggle Auto-Advance with Left Ctrl.
        if (Keyboard.current != null &&
            Keyboard.current.leftCtrlKey.wasPressedThisFrame)
        {
            autoAdvanceEnabled = !autoAdvanceEnabled;

            Debug.Log(
                "Auto-Advance: " +
                (autoAdvanceEnabled ? "ON" : "OFF")
            );

            if (autoAdvanceEnabled)
            {
                TryStartAutoAdvance();
            }
            else
            {
                StopAutoAdvance();
            }
        }

        if (!dialogueIsPlaying)
            return;

        // Transform character with T.
        if (awaitingTransformation &&
            canContinueToNextLine &&
            Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            if (narrativeEventManager != null)
            {
                bool transformed =
                    narrativeEventManager.TransformCharacter(
                        pendingTransformationID
                    );

                if (transformed)
                {
                    awaitingTransformation = false;
                    pendingTransformationID = -1;

                    Debug.Log(
                        "Transformation completed. Dialogue can continue."
                    );
                }
            }
        }

        InputManager input = InputManager.GetInstance();

        if (input == null)
            return;

        // Ignore and discard Submit presses during the cooldown.
        if (IsSubmitOnCooldown())
        {
            input.ClearSubmitPressed();
            return;
        }

        if (canContinueToNextLine
            && !awaitingTransformation
            && currentStory.currentChoices.Count == 0
            && input.GetSubmitPressed())
        {
            ContinueStory();
        }
    }


    // =====================================================
    // ENTER AND EXIT DIALOGUE
    // =====================================================

    public void EnterDialogueMode(
        TextAsset inkJSON,
        Action onComplete = null
    )
    {
        if (dialogueIsPlaying)
        {
            Debug.LogWarning(
                "Cannot start dialogue: another dialogue is already playing."
            );

            return;
        }

        if (inkJSON == null)
        {
            Debug.LogWarning("Cannot start dialogue: Ink JSON is missing.");
            return;
        }

        onDialogueComplete = onComplete;

        currentStory = new Story(inkJSON.text);

        dialogueIsPlaying = true;

        currentSpeakerID = "";

        // Every new narrative starts in screen mode.
        SetDialogueMode(false);

        dialogueVariables.StartListening(currentStory);

        // Reset presentation for every new dialogue.
        SetCharacterFramesVisible(true);
        suppressTypingSounds = false;

        displayNameText.text = "???";
        portraitAnimator.Play("default");
        layoutAnimator.Play("right");

        pendingPositionEvents.Clear();
        isWaitingForEvent = false;
        canContinueToNextLine = false;
        dialoguePause = 0f;
        awaitingTransformation = false;
        pendingTransformationID = -1;
        preventAutoAdvanceForCurrentLine = false;

        // Reset the Submit cooldown for a new dialogue.
        submitCooldownUntil = 0f;

        if (InputManager.GetInstance() != null)
        {
            InputManager.GetInstance().ClearSubmitPressed();
        }

        ContinueStory();
    }

    private IEnumerator ExitDialogueMode()
    {
        yield return new WaitForSeconds(0.2f);

        dialogueVariables.StopListening(currentStory);

        dialogueIsPlaying = false;
        ShouldLockPlayerMovement = false;

        overheadDialogueMode = false;
        currentSpeakerID = "";

        if (activeBubble != null)
        {
            activeBubble.Hide();
            activeBubble = null;
        }

        dialoguePanel.SetActive(false);
        dialogueText.text = "";

        pendingPositionEvents.Clear();
        isWaitingForEvent = false;
        canContinueToNextLine = false;

        // Reset audio settings for the next conversation.
        if (defaultAudioInfo != null)
        {
            SetCurrentAudioInfo(defaultAudioInfo.id);
        }

        awaitingTransformation = false;
        pendingTransformationID = -1;
        preventAutoAdvanceForCurrentLine = false;

        suppressTypingSounds = false;
        SetCharacterFramesVisible(true);

        Action callback = onDialogueComplete;
        onDialogueComplete = null;

        callback?.Invoke();
    }


    // =====================================================
    // STORY PROGRESSION
    // =====================================================

    private void ContinueStory()
    {
        StopAutoAdvance();

        // Don't continue while an NPC is moving.
        if (isWaitingForEvent)
            return;

        // Execute queued movement commands after the player advances
        // past the line that contained the #position tag.
        if (pendingPositionEvents.Count > 0)
        {
            isWaitingForEvent = true;
            canContinueToNextLine = false;

            if (continueIcon != null)
                continueIcon.SetActive(false);

            HideChoices();

            int[] eventIDs = pendingPositionEvents.Dequeue();

            if (narrativeEventManager != null)
            {
                Debug.Log(
                    "Executing simultaneous position events: " +
                    string.Join(", ", eventIDs)
                );

                narrativeEventManager.PlayEvents(
                    eventIDs,
                    OnNarrativeEventComplete
                );
            }
            else
            {
                Debug.LogWarning(
                    "NarrativeEventManager is missing! " +
                    "Skipping position events."
                );

                OnNarrativeEventComplete();
            }

            return;
        }

        // Keep advancing through Ink instructions that contain only tags.
        while (currentStory.canContinue)
        {
            if (displayLineCoroutine != null)
            {
                StopCoroutine(displayLineCoroutine);
                displayLineCoroutine = null;
            }

            canContinueToNextLine = false;

            preventAutoAdvanceForCurrentLine = false;

            string nextLine = currentStory.Continue();

            HandleTags(currentStory.currentTags);

            // A standalone tag line has no dialogue text.
            // Its tags have already been handled.
            if (string.IsNullOrWhiteSpace(nextLine))
            {
                continue;
            }

            displayLineCoroutine = StartCoroutine(
                DisplayLineWithPause(nextLine)
            );

            return;
        }

        StartCoroutine(ExitDialogueMode());
    }

    private void OnNarrativeEventComplete()
    {
        isWaitingForEvent = false;

        ContinueStory();
    }

    private IEnumerator DisplayLineWithPause(string line)
    {
        if (dialoguePause > 0f)
        {
            yield return new WaitForSeconds(dialoguePause);
            dialoguePause = 0f;
        }

        yield return StartCoroutine(DisplayLine(line));
    }


    // =====================================================
    // INLINE PORTRAIT SYSTEM
    // =====================================================

    private string ParseInlinePortraits(
        string line,
        out List<PortraitChange> portraitChanges
    )
    {
        portraitChanges = new List<PortraitChange>();

        StringBuilder cleanLine = new StringBuilder();

        int visibleCharacterCount = 0;
        bool insideRichTextTag = false;

        int i = 0;

        while (i < line.Length)
        {
            if (line.IndexOf(INLINE_PORTRAIT_START, i) == i)
            {
                int valueStart = i + INLINE_PORTRAIT_START.Length;

                int endIndex = line.IndexOf(
                    INLINE_PORTRAIT_END,
                    valueStart
                );

                if (endIndex >= 0)
                {
                    string portraitName = line.Substring(
                        valueStart,
                        endIndex - valueStart
                    ).Trim();

                    if (!string.IsNullOrEmpty(portraitName))
                    {
                        portraitChanges.Add(
                            new PortraitChange(
                                visibleCharacterCount,
                                portraitName
                            )
                        );
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Inline portrait command has an empty name."
                        );
                    }

                    i = endIndex + 1;
                    continue;
                }
                else
                {
                    Debug.LogWarning(
                        "Inline portrait command is missing its closing '>' in: "
                        + line
                    );
                }
            }

            char currentCharacter = line[i];

            cleanLine.Append(currentCharacter);

            if (currentCharacter == '<')
            {
                insideRichTextTag = true;
            }
            else if (currentCharacter == '>')
            {
                insideRichTextTag = false;
            }
            else if (!insideRichTextTag)
            {
                visibleCharacterCount++;
            }

            i++;
        }

        return cleanLine.ToString();
    }

    private void ApplyPortraitChanges(
        List<PortraitChange> changes,
        ref int currentIndex,
        int visibleCharacters
    )
    {
        while (currentIndex < changes.Count)
        {
            PortraitChange change = changes[currentIndex];

            if (change.characterIndex > visibleCharacters)
                break;

            portraitAnimator.Play(change.portraitName);

            currentIndex++;
        }
    }


    // =====================================================
    // DIALOGUE DISPLAY
    // =====================================================

    private IEnumerator DisplayLine(string line)
    {
        InputManager input = InputManager.GetInstance();

        // Discard any old Submit press when a new line begins.
        if (input != null)
        {
            input.ClearSubmitPressed();
        }

        string cleanLine = ParseInlinePortraits(
            line,
            out List<PortraitChange> portraitChanges
        );

        // Resolve the text component for the current presentation mode.
        DialogueBubble lineBubble = null;

        if (overheadDialogueMode)
        {
            lineBubble = activeBubble;

            if (lineBubble == null ||
                lineBubble.DialogueText == null)
            {
                Debug.LogWarning(
                    "Missing overhead dialogue bubble for: " +
                    currentSpeakerID +
                    ". Falling back to screen dialogue."
                );

                SetDialogueMode(false);
            }
        }

        TextMeshProUGUI targetText = overheadDialogueMode
            ? lineBubble.DialogueText
            : dialogueText;

        // Prepare the selected text component.
        if (overheadDialogueMode)
        {
            lineBubble.Show();
            lineBubble.PrepareLine(cleanLine);
        }
        else
        {
            targetText.text = cleanLine;
            targetText.maxVisibleCharacters = 0;
        }

        if (continueIcon != null)
            continueIcon.SetActive(false);

        HideChoices();

        canContinueToNextLine = false;

        bool isAddingRichTextTag = false;

        int portraitIndex = 0;

        ApplyPortraitChanges(
            portraitChanges,
            ref portraitIndex,
            0
        );

        foreach (char letter in cleanLine.ToCharArray())
        {
            input = InputManager.GetInstance();

            // During the cooldown, discard Submit presses.
            if (input != null && IsSubmitOnCooldown())
            {
                input.ClearSubmitPressed();
            }
            // Fast-forward dialogue if Submit is pressed.
            else if (input != null && input.GetSubmitPressed())
            {
                targetText.maxVisibleCharacters = int.MaxValue;

                ApplyPortraitChanges(
                    portraitChanges,
                    ref portraitIndex,
                    int.MaxValue
                );

                submitCooldownUntil =
                    Time.unscaledTime + submitCooldownDuration;

                input.ClearSubmitPressed();

                break;
            }

            if (letter == '<' || isAddingRichTextTag)
            {
                isAddingRichTextTag = true;

                if (letter == '>')
                {
                    isAddingRichTextTag = false;
                }
            }
            else
            {
                PlayDialogueSound(
                    targetText.maxVisibleCharacters,
                    letter
                );

                targetText.maxVisibleCharacters++;

                ApplyPortraitChanges(
                    portraitChanges,
                    ref portraitIndex,
                    targetText.maxVisibleCharacters
                );

                yield return new WaitForSeconds(typingSpeed);
            }
        }

        ApplyPortraitChanges(
            portraitChanges,
            ref portraitIndex,
            int.MaxValue
        );

        // Choices require the screen interface.
        if (overheadDialogueMode &&
            currentStory.currentChoices.Count > 0)
        {
            SetDialogueMode(false);

            dialogueText.text = cleanLine;
            dialogueText.maxVisibleCharacters = int.MaxValue;

            targetText = dialogueText;
        }

        if (overheadDialogueMode)
        {
            lineBubble.FinishLine();

            if (continueIcon != null)
                continueIcon.SetActive(false);

            HideChoices();
        }
        else
        {
            if (continueIcon != null)
                continueIcon.SetActive(true);

            DisplayChoices();
        }

        canContinueToNextLine = true;
        TryStartAutoAdvance();
    }


    // =====================================================
    // CHARACTER TYPING SOUNDS
    // =====================================================

    private void PlayDialogueSound(
        int currentDisplayedCharacterCount,
        char currentCharacter
    )
    {
        if (suppressTypingSounds)
            return;

        if (currentAudioInfo == null)
            return;

        AudioClip[] dialogueTypingSoundClips =
            currentAudioInfo.dialogueTypingSoundClips;

        if (dialogueTypingSoundClips == null
            || dialogueTypingSoundClips.Length == 0)
            return;

        int frequencyLevel = currentAudioInfo.frequencyLevel;

        if (frequencyLevel <= 0)
            return;

        float minPitch = currentAudioInfo.minPitch;
        float maxPitch = currentAudioInfo.maxPitch;
        bool stopAudioSource = currentAudioInfo.stopAudioSource;

        if (currentDisplayedCharacterCount % frequencyLevel != 0)
            return;

        if (stopAudioSource)
        {
            audioSource.Stop();
        }

        AudioClip soundClip = null;

        if (makePredictable)
        {
            int hashCode = currentCharacter.GetHashCode();

            int predictableIndex =
                ((hashCode % dialogueTypingSoundClips.Length)
                + dialogueTypingSoundClips.Length)
                % dialogueTypingSoundClips.Length;

            soundClip = dialogueTypingSoundClips[predictableIndex];

            int minPitchInt = (int)(minPitch * 100);
            int maxPitchInt = (int)(maxPitch * 100);
            int pitchRangeInt = maxPitchInt - minPitchInt;

            if (pitchRangeInt != 0)
            {
                int predictablePitchInt =
                    ((hashCode % pitchRangeInt) + pitchRangeInt)
                    % pitchRangeInt + minPitchInt;

                audioSource.pitch = predictablePitchInt / 100f;
            }
            else
            {
                audioSource.pitch = minPitch;
            }
        }
        else
        {
            int randomIndex = UnityEngine.Random.Range(
                0,
                dialogueTypingSoundClips.Length
            );

            soundClip = dialogueTypingSoundClips[randomIndex];

            audioSource.pitch = UnityEngine.Random.Range(
                minPitch,
                maxPitch
            );
        }

        if (soundClip != null)
        {
            audioSource.PlayOneShot(soundClip);
        }
    }


    // =====================================================
    // CHOICES
    // =====================================================

    private void HideChoices()
    {
        foreach (GameObject choiceButton in choices)
        {
            choiceButton.SetActive(false);
        }
    }

    private void DisplayChoices()
    {
        List<Choice> currentChoices = currentStory.currentChoices;

        if (currentChoices.Count > choices.Length)
        {
            Debug.LogError(
                "More choices were given than the UI can support. "
                + "Number of choices given: "
                + currentChoices.Count
            );

            return;
        }

        int index = 0;

        foreach (Choice choice in currentChoices)
        {
            choices[index].gameObject.SetActive(true);
            choicesText[index].text = choice.text;
            index++;
        }

        for (int i = index; i < choices.Length; i++)
        {
            choices[i].gameObject.SetActive(false);
        }

        if (currentChoices.Count > 0)
        {
            StartCoroutine(SelectFirstChoice());
        }
    }

    private IEnumerator SelectFirstChoice()
    {
        EventSystem.current.SetSelectedGameObject(null);

        yield return new WaitForEndOfFrame();

        if (choices.Length > 0)
        {
            EventSystem.current.SetSelectedGameObject(
                choices[0].gameObject
            );
        }
    }

    public void MakeChoice(int choiceIndex)
    {
        if (canContinueToNextLine && !isWaitingForEvent)
        {
            currentStory.ChooseChoiceIndex(choiceIndex);

            if (InputManager.GetInstance() != null)
            {
                InputManager.GetInstance().RegisterSubmitPressed();
            }

            ContinueStory();
        }
    }


    // =====================================================
    // INK TAG HANDLING
    // =====================================================

    private void HandleTags(List<string> currentTags)
    {
        foreach (string tag in currentTags)
        {
            int separatorIndex = tag.IndexOf(':');

            if (separatorIndex < 0)
            {
                Debug.LogWarning("Tag is missing a value: " + tag);
                continue;
            }

            string tagKey = tag.Substring(0, separatorIndex).Trim();
            string tagValue = tag.Substring(separatorIndex + 1).Trim();

            switch (tagKey)
            {
                case SPEAKER_TAG:

                    currentSpeakerID = tagValue;

                    if (displayNameText != null)
                        displayNameText.text = tagValue;

                    if (!overheadDialogueMode)
                        SetCharacterFramesVisible(true);

                    suppressTypingSounds = false;

                    if (overheadDialogueMode)
                    {
                        if (activeBubble != null)
                            activeBubble.Hide();

                        activeBubble = speakerRegistry != null
                            ? speakerRegistry.GetBubble(currentSpeakerID)
                            : null;
                    }

                    break;


                case PORTRAIT_TAG:

                    portraitAnimator.Play(tagValue);

                    break;


                case LAYOUT_TAG:
                    {
                        string[] layoutParts = tagValue.Split(',');
                        string layoutName = layoutParts[0].Trim();

                        if (layoutName.Equals(
                            "empty",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            if (layoutAnimator != null)
                                layoutAnimator.Play("center", 0, 0f);

                            SetCharacterFramesVisible(false);

                            suppressTypingSounds = true;

                            if (layoutParts.Length > 1 &&
                                !string.IsNullOrWhiteSpace(layoutParts[1]))
                            {
                                PlayInteractionSound(layoutParts[1].Trim());
                            }
                        }
                        else
                        {
                            if (layoutAnimator != null)
                                layoutAnimator.Play(layoutName);

                            SetCharacterFramesVisible(true);
                            suppressTypingSounds = false;
                        }

                        break;
                    }


                case AUDIO_TAG:

                    SetCurrentAudioInfo(tagValue);

                    break;


                case PAUSE_TAG:

                    if (float.TryParse(
                        tagValue,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float pause))
                    {
                        dialoguePause = Mathf.Max(0f, pause);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid dialogue pause value: " + tagValue
                        );
                    }

                    break;


                case POSITION_TAG:

                    string[] positionValues = tagValue.Split(',');

                    List<int> positionIDs = new List<int>();

                    bool validPositionTag = true;

                    foreach (string value in positionValues)
                    {
                        if (int.TryParse(value.Trim(), out int parsedID))
                        {
                            positionIDs.Add(parsedID);
                        }
                        else
                        {
                            Debug.LogWarning(
                                "Invalid position event ID: " + value
                            );

                            validPositionTag = false;
                            break;
                        }
                    }

                    if (validPositionTag && positionIDs.Count > 0)
                    {
                        pendingPositionEvents.Enqueue(positionIDs.ToArray());

                        Debug.Log(
                            "Position events queued: " +
                            string.Join(", ", positionIDs)
                        );
                    }

                    break;


                case SHOW_TAG:

                    if (int.TryParse(tagValue, out int showID))
                    {
                        if (narrativeEventManager != null)
                        {
                            narrativeEventManager.SetObjectVisibility(
                                showID,
                                true
                            );
                        }
                        else
                        {
                            Debug.LogWarning(
                                "NarrativeEventManager is missing! " +
                                "Cannot show object: " + showID
                            );
                        }
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid show event ID: " + tagValue
                        );
                    }

                    break;


                case HIDE_TAG:

                    if (int.TryParse(tagValue, out int hideID))
                    {
                        if (narrativeEventManager != null)
                        {
                            narrativeEventManager.SetObjectVisibility(
                                hideID,
                                false
                            );
                        }
                        else
                        {
                            Debug.LogWarning(
                                "NarrativeEventManager is missing! " +
                                "Cannot hide object: " + hideID
                            );
                        }
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid hide event ID: " + tagValue
                        );
                    }

                    break;


                // =============================================
                // MUSIC TAGS
                // =============================================

                case MUSIC_TAG:

                    if (int.TryParse(tagValue, out int musicID))
                    {
                        PlayMusic(musicID);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid music ID: " + tagValue
                        );
                    }

                    break;


                case LOOP_TAG:

                    if (tagValue.Equals(
                        "yes",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        SetMusicLoop(true);
                    }
                    else if (tagValue.Equals(
                        "no",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        SetMusicLoop(false);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid loop value: " + tagValue
                        );
                    }

                    break;


                case STOP_TAG:

                    if (int.TryParse(tagValue, out int stopMusicID))
                    {
                        StopMusic(stopMusicID);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid stop music ID: " + tagValue
                        );
                    }

                    break;


                case TRANSITION_TAG:

                    if (ScreenTransitionManager.Instance != null)
                    {
                        ScreenTransitionManager.Instance.TransitionToScene(
                            tagValue
                        );
                    }
                    else
                    {
                        Debug.LogWarning(
                            "ScreenTransitionManager is missing! " +
                            "Cannot transition to scene: " + tagValue
                        );
                    }

                    break;


                case MODE_TAG:

                    if (tagValue.Equals(
                        "overhead",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        SetDialogueMode(true);
                    }
                    else if (tagValue.Equals(
                        "screen",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        SetDialogueMode(false);
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Unknown dialogue mode: " + tagValue
                        );
                    }

                    break;


                case TRANSFORM_TAG:

                    if (int.TryParse(tagValue, out int transformID))
                    {
                        pendingTransformationID = transformID;

                        awaitingTransformation = true;

                        preventAutoAdvanceForCurrentLine = true;

                        StopAutoAdvance();
                    }
                    else
                    {
                        Debug.LogWarning(
                            "Invalid character transformation ID: " + tagValue
                        );
                    }

                    break;


                default:

                    Debug.LogWarning(
                        "Tag came in but is not currently being handled: "
                        + tag
                    );

                    break;
            }
        }
    }


    // =====================================================
    // DIALOGUE VARIABLES
    // =====================================================

    public Ink.Runtime.Object GetVariableState(string variableName)
    {
        Ink.Runtime.Object variableValue = null;

        dialogueVariables.variables.TryGetValue(
            variableName,
            out variableValue
        );

        if (variableValue == null)
        {
            Debug.LogWarning(
                "Ink Variable was found to be null: " + variableName
            );
        }

        return variableValue;
    }

    public void OnApplicationQuit()
    {
        dialogueVariables.SaveVariables();
    }
}