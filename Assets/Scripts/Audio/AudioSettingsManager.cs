using UnityEngine;
using UnityEngine.InputSystem;

public class AudioSettingsManager : MonoBehaviour
{
    private static AudioSettingsManager instance;

    public static AudioSettingsManager GetInstance()
    {
        return instance;
    }

    [Header("Audio Settings")]
    [SerializeField] private bool startMuted = true;

    private bool isMuted;

    private void Awake()
    {
        // Prevent duplicate managers when loading new scenes
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // Keep this object alive between scenes
        DontDestroyOnLoad(gameObject);

        isMuted = startMuted;
        ApplyAudioSettings();
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.mKey.wasPressedThisFrame)
        {
            ToggleMute();
        }
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        ApplyAudioSettings();

        Debug.Log("Game Audio: " + (isMuted ? "MUTED" : "ON"));
    }

    private void ApplyAudioSettings()
    {
        AudioListener.volume = isMuted ? 0f : 1f;
    }

    public bool IsMuted()
    {
        return isMuted;
    }
}