
using UnityEngine;

public class TeacherInstructionVoice : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource teacherAudio;

    [Header("Animator")]
    public Animator teacherAnimator;

    [Header("Instructions UI")]
    public GameObject instructionsPanel;

    private bool instructionsWereVisible = true;
    private bool voicePlayed = false;
    private bool voiceStarted = false;

    void Update()
    {
        if (instructionsPanel == null ||
            teacherAudio == null ||
            teacherAnimator == null)
            return;

        // Start voice when instructions disappear
        if (instructionsWereVisible &&
            !instructionsPanel.activeInHierarchy &&
            !voicePlayed)
        {
            teacherAudio.Play();

            // Start Talking Animation
            teacherAnimator.SetBool("IsTalking", true);

            voicePlayed = true;
            voiceStarted = true;
        }

        // Return to Idle when voice finishes
        if (voiceStarted && !teacherAudio.isPlaying)
        {
            teacherAnimator.SetBool("IsTalking", false);

            voiceStarted = false;
        }

        if (instructionsPanel.activeInHierarchy)
        {
            instructionsWereVisible = true;
        }
    }
}
