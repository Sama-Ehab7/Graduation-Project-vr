
using UnityEngine;

public class ClockDistraction : MonoBehaviour
{
    [Header("Clock Hands")]
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;

    [Header("Continuous Clock Movement")]
    [SerializeField] private float hourHandSpeed = 0.5f;
    [SerializeField] private float minuteHandSpeed = 6f;

    [Header("Clock Audio")]
    [SerializeField] private AudioSource clockAudio;

    [Range(0f, 1f)]
    [SerializeField] private float normalVolume = 0.12f;

    [Range(0f, 1f)]
    [SerializeField] private float distractionVolume = 0.7f;

    [SerializeField] private float volumeFadeSpeed = 1.5f;

    private bool gameRunning;
    private bool distractionActive;
    private bool firstDistractionUsed;

    private void Awake()
    {
        if (clockAudio == null)
            clockAudio = GetComponent<AudioSource>();

        if (clockAudio != null)
        {
            clockAudio.playOnAwake = false;
            clockAudio.loop = true;
            clockAudio.volume = 0f;
        }
        else
        {
            Debug.LogError("ClockDistraction: Audio Source is missing!");
        }

        if (hourHand == null)
            Debug.LogError("ClockDistraction: Akrep is not assigned!");

        if (minuteHand == null)
            Debug.LogError("ClockDistraction: Yelkovan is not assigned!");
    }

    private void Update()
    {
        // Clock hands keep moving throughout the game.
        if (gameRunning)
        {
            RotateClockHands();
        }

        UpdateClockAudio();
    }

    private void RotateClockHands()
    {
        if (hourHand != null)
        {
            hourHand.Rotate(
                0f, 0f,
                -hourHandSpeed * Time.deltaTime,
                Space.Self
            );
        }

        if (minuteHand != null)
        {
            minuteHand.Rotate(
                0f, 0f,
                -minuteHandSpeed * Time.deltaTime,
                Space.Self
            );
        }
    }

    // Called when the CPT game starts.
    public void StartGameClock()
    {
        gameRunning = true;
        distractionActive = false;
        firstDistractionUsed = false;

        if (clockAudio != null && !clockAudio.isPlaying)
        {
            clockAudio.volume = 0f;
            clockAudio.Play();
        }

        Debug.Log("Clock started: Normal volume.");
    }

    // Called when the CPT game ends.
    public void StopGameClock()
    {
        gameRunning = false;
        distractionActive = false;

        Debug.Log("Clock stopped.");
    }

    // Called when a Distraction Phase starts.
    // Only the FIRST Distraction Phase increases the volume.
    public void StartDistraction()
    {
        if (!gameRunning)
            return;

        if (firstDistractionUsed)
            return;

        firstDistractionUsed = true;
        distractionActive = true;

        Debug.Log("First Distraction: Clock volume increased.");
    }

    // Called when a Distraction Phase ends.
    public void StopDistraction()
    {
        distractionActive = false;

        Debug.Log("Clock distraction: Normal volume restored.");
    }

    private void UpdateClockAudio()
    {
        if (clockAudio == null)
            return;

        float targetVolume = 0f;

        if (gameRunning)
        {
            targetVolume = distractionActive
                ? distractionVolume
                : normalVolume;
        }

        clockAudio.volume = Mathf.MoveTowards(
            clockAudio.volume,
            targetVolume,
            volumeFadeSpeed * Time.deltaTime
        );

        if (!gameRunning &&
            clockAudio.isPlaying &&
            clockAudio.volume <= 0.001f)
        {
            clockAudio.Stop();
        }
    }

    private void OnDisable()
    {
        gameRunning = false;
        distractionActive = false;

        if (clockAudio != null)
        {
            clockAudio.Stop();
            clockAudio.volume = 0f;
        }
    }
}
