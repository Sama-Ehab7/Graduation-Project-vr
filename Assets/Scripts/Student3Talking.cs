
using UnityEngine;
using System.Collections;

public class Student3Talking : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("Talking Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip whisperClip;
    [SerializeField] private AudioClip speechClip;
    [Range(0f, 1f)]
    [SerializeField] private float whisperVolume = 1f;
    [Range(0f, 1f)]
    [SerializeField] private float speechVolume = 0.85f;
    [SerializeField] private float pauseBetweenWhispers = 0.15f;
    [SerializeField] private float pauseBeforeSpeech = 0.15f;

    private static readonly int IsTalkingHash =
        Animator.StringToHash("IsTalking");

    private Coroutine audioCoroutine;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }

        if (whisperClip != null && whisperClip.loadState == AudioDataLoadState.Unloaded)
            whisperClip.LoadAudioData();

        if (speechClip != null && speechClip.loadState == AudioDataLoadState.Unloaded)
            speechClip.LoadAudioData();

        if (animator != null)
            animator.SetBool(IsTalkingHash, false);
    }

    private void OnEnable()
    {
        if (animator != null)
            animator.SetBool(IsTalkingHash, false);
    }

    public void StartTalking()
    {
        if (animator == null)
        {
            Debug.LogError("Student3: Animator is missing!");
            return;
        }

        animator.SetBool(IsTalkingHash, true);

        if (audioSource != null)
        {
            audioSource.spatialBlend = 0f;

            if (audioCoroutine != null)
                StopCoroutine(audioCoroutine);

            audioCoroutine = StartCoroutine(PlayTalkingAudio());
        }
    }

    private IEnumerator PlayTalkingAudio()
    {
        audioSource.Stop();

        if (whisperClip != null)
        {
            if (whisperClip.loadState == AudioDataLoadState.Unloaded)
                whisperClip.LoadAudioData();

            while (whisperClip.loadState == AudioDataLoadState.Loading)
                yield return null;

            // First Psst
            Debug.Log("Student3: Playing 1st whisper (psst).");
            audioSource.clip = whisperClip;
            audioSource.volume = whisperVolume;
            audioSource.time = 0f;
            audioSource.Play();
            yield return null;
            while (audioSource != null && audioSource.isPlaying)
                yield return null;

            if (pauseBetweenWhispers > 0f)
                yield return new WaitForSeconds(pauseBetweenWhispers);

            // Second Psst
            Debug.Log("Student3: Playing 2nd whisper (psst).");
            audioSource.clip = whisperClip;
            audioSource.volume = whisperVolume;
            audioSource.time = 0f;
            audioSource.Play();
            yield return null;
            while (audioSource != null && audioSource.isPlaying)
                yield return null;

            if (pauseBeforeSpeech > 0f)
                yield return new WaitForSeconds(pauseBeforeSpeech);
        }

        if (speechClip != null)
        {
            if (speechClip.loadState == AudioDataLoadState.Unloaded)
                speechClip.LoadAudioData();

            while (speechClip.loadState == AudioDataLoadState.Loading)
                yield return null;

            // Main dialogue
            Debug.Log("Student3: Playing talking audio.");
            audioSource.clip = speechClip;
            audioSource.volume = speechVolume;
            audioSource.time = 0f;
            audioSource.Play();
            yield return null;
            while (audioSource != null && audioSource.isPlaying)
                yield return null;
        }

        audioCoroutine = null;
    }

    public void StopTalking()
    {
        if (audioCoroutine != null)
        {
            StopCoroutine(audioCoroutine);
            audioCoroutine = null;
        }

        if (audioSource != null)
            audioSource.Stop();

        if (animator != null)
            animator.SetBool(IsTalkingHash, false);

        Debug.Log("Student3: Stopped talking and returned to Idle.");
    }

    private void OnDisable()
    {
        StopTalking();
    }
}
