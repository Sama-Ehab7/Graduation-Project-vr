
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

    private static readonly int IsTalkingHash =
        Animator.StringToHash("IsTalking");

    private Coroutine audioCoroutine;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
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
            // First Psst
            audioSource.PlayOneShot(whisperClip);
            yield return new WaitForSeconds(whisperClip.length);

            // Second Psst
            audioSource.PlayOneShot(whisperClip);
            yield return new WaitForSeconds(whisperClip.length);
        }

        if (speechClip != null)
        {
            // Main dialogue
            audioSource.PlayOneShot(speechClip);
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
