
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
        speechStarted = false;

        if (teacherAnimator == null)
            teacherAnimator = GetComponent<Animator>();

        if (teacherAudio == null)
            teacherAudio = GetComponent<AudioSource>();

        RefreshAnimatorState();

        if (hasTalkingParameter)
        {
            // Start with Idle animation.
            teacherAnimator.SetBool(talkingParameter, false);
            Debug.Log("Teacher Animator initialized successfully.");
        }
    }

    private void OnEnable()
    {
        speechStarted = false;
    }

    private bool RefreshAnimatorState()
    {
        hasTalkingParameter = false;

        if (teacherAnimator == null)
            teacherAnimator = GetComponent<Animator>();

        if (teacherAnimator == null)
        {
            Debug.LogError("TeacherInstructionVoice: Animator is not assigned.");
            return false;
        }

        if (!teacherAnimator.isInitialized || teacherAnimator.parameterCount == 0)
        {
            teacherAnimator.Rebind();
            teacherAnimator.Update(0f);
        }

        foreach (AnimatorControllerParameter parameter in teacherAnimator.parameters)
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
            Debug.LogError("Missing Bool parameter: " + talkingParameter);
        }

        return hasTalkingParameter;
    }

    public IEnumerator PlaySpeechAndWait()
    {
        if (speechStarted)
        {
            Debug.LogWarning("Teacher speech already started.");
            yield break;
        }

        if (teacherAudio == null)
            teacherAudio = GetComponent<AudioSource>();

        if (teacherAudio == null || (teacherAudio.clip == null && teacherAudio.resource == null))
        {
            Debug.LogError("Teacher AudioSource or AudioClip is missing.");
            yield break;
        }

        if (!hasTalkingParameter)
            RefreshAnimatorState();

        speechStarted = true;

        // Hide instructions.
        if (instructionsPanel != null)
            instructionsPanel.SetActive(false);

        // Start talking animations.
        if (teacherAnimator != null && hasTalkingParameter)
            teacherAnimator.SetBool(talkingParameter, true);

        // Start voice from the beginning.
        teacherAudio.Stop();
        teacherAudio.time = 0f;
        teacherAudio.Play();

        Debug.Log("Teacher speech started.");

        // Wait one frame to ensure AudioSource playback has started.
        yield return null;

        // Wait until audio finishes.
        while (teacherAudio != null && teacherAudio.isPlaying)
        {
            yield return null;
        }

        // Return to Idle.
        if (teacherAnimator != null && hasTalkingParameter)
            teacherAnimator.SetBool(talkingParameter, false);

        Debug.Log("Teacher speech finished. Returning to Idle.");
    }

    private void OnDisable()
    {
        speechStarted = false;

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
