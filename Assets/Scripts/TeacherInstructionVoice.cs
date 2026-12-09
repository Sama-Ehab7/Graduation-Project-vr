
using System.Collections;
using UnityEngine;

public class TeacherInstructionVoice : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource teacherAudio;

    [Header("Animator")]
    public Animator teacherAnimator;

    [Header("Instructions UI (optional)")]
    public GameObject instructionsPanel;

    [Header("Animation Settings")]
    public string talkingParameter = "IsTalking";

    private bool speechStarted;
    private bool hasTalkingParameter;

    private void Awake()
    {
        if (teacherAnimator == null)
            teacherAnimator = GetComponent<Animator>();

        if (teacherAnimator == null)
        {
            Debug.LogError(
                "TeacherInstructionVoice: Animator is not assigned."
            );
            return;
        }

        hasTalkingParameter = false;

        foreach (AnimatorControllerParameter parameter
                 in teacherAnimator.parameters)
        {
            if (parameter.name == talkingParameter &&
                parameter.type == AnimatorControllerParameterType.Bool)
            {
                hasTalkingParameter = true;
                break;
            }
        }

        if (!hasTalkingParameter)
        {
            Debug.LogError(
                "Missing Bool parameter: " + talkingParameter
            );
            return;
        }

        // Start with Idle animation.
        teacherAnimator.SetBool(talkingParameter, false);

        Debug.Log("Teacher Animator initialized successfully.");
    }

    public IEnumerator PlaySpeechAndWait()
    {
        if (speechStarted)
        {
            Debug.LogWarning("Teacher speech already started.");
            yield break;
        }

        if (teacherAudio == null || teacherAudio.clip == null)
        {
            Debug.LogError("Teacher AudioSource or AudioClip is missing.");
            yield break;
        }

        if (teacherAnimator == null || !hasTalkingParameter)
        {
            Debug.LogError("Teacher Animator is not configured correctly.");
            yield break;
        }

        speechStarted = true;

        // Hide instructions.
        if (instructionsPanel != null)
            instructionsPanel.SetActive(false);

        // Start talking animations.
        teacherAnimator.SetBool(talkingParameter, true);

        // Start voice from the beginning.
        teacherAudio.Stop();
        teacherAudio.time = 0f;
        teacherAudio.Play();

        Debug.Log("Teacher speech started.");

        // Wait until audio finishes.
        while (teacherAudio != null && teacherAudio.isPlaying)
        {
            yield return null;
        }

        // Return to Idle.
        teacherAnimator.SetBool(talkingParameter, false);

        Debug.Log("Teacher speech finished. Returning to Idle.");
    }

    private void OnDisable()
    {
        if (teacherAnimator != null && hasTalkingParameter)
        {
            teacherAnimator.SetBool(talkingParameter, false);
        }

        if (teacherAudio != null && teacherAudio.isPlaying)
        {
            teacherAudio.Stop();
        }
    }
}
