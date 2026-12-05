using UnityEngine;

public class TeacherInstructionVoice : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource teacherAudio;

    [Header("Instructions UI")]
    public GameObject instructionsPanel;

    private bool instructionsWereVisible = true;
    private bool voicePlayed = false;

    void Update()
    {
        if (instructionsPanel == null || teacherAudio == null)
            return;

        if (instructionsWereVisible &&
            !instructionsPanel.activeInHierarchy &&
            !voicePlayed)
        {
            teacherAudio.Play();
            voicePlayed = true;
        }

        if (instructionsPanel.activeInHierarchy)
        {
            instructionsWereVisible = true;
        }
    }
}