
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
    [SerializeField] private float whisperVolume = 1.5f;
    [SerializeField] private float speechVolume = 1f;
    [SerializeField] private float pauseBetweenWhispers = 0.15f;
    [SerializeField] private float pauseBeforeSpeech = 0.2f;

    private static readonly int IsTalkingHash =
        Animator.StringToHash("IsTalking");

    private Coroutine audioCoroutine;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (whisperClip != null && whisperClip.loadState == AudioDataLoadState.Unloaded)
            whisperClip.LoadAudioData();

        if (speechClip != null && speechClip.loadState == AudioDataLoadState.Unloaded)
            speechClip.LoadAudioData();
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
            audioSource.PlayOneShot(whisperClip, whisperVolume);
            yield return new WaitForSeconds(whisperClip.length + pauseBetweenWhispers);

            // Second Psst
            audioSource.PlayOneShot(whisperClip, whisperVolume);
            yield return new WaitForSeconds(whisperClip.length + pauseBeforeSpeech);
        }

        if (speechClip != null)
        {
            if (speechClip.loadState == AudioDataLoadState.Unloaded)
                speechClip.LoadAudioData();

            while (speechClip.loadState == AudioDataLoadState.Loading)
                yield return null;

            // Main dialogue
            audioSource.PlayOneShot(speechClip, speechVolume);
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
    }
}
