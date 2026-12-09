
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Explicit XR aliases to avoid InputDevice namespace conflicts.
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDevices = UnityEngine.XR.InputDevices;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRNode = UnityEngine.XR.XRNode;

public class ExperimentManager : MonoBehaviour
{
    [Header("References")]
    public LetterSequenceManager letterManager;
    public TextMeshProUGUI statusText;
    public GameObject instructionBackground;
    public TeacherInstructionVoice teacherInstructionVoice;

    [Header("Mode")]
    public bool shortTestMode = true;

    [Header("Participant Instructions")]
    [TextArea(5, 8)]
    public string readyMessage =
        "LETTER TASK\n\n" +
        "Watch the letters carefully.\n\n" +
        "Press the A button on the right controller or SPACE on the keyboard only when K appears immediately after A.\n\n" +
        "Press A or SPACE when you are ready to begin.";

    private bool waitingForStart;
    private bool experimentFinished;

    private void Start()
    {
        Debug.Log("ExperimentManager: Start called.");

        if (letterManager == null)
        {
            Debug.LogError("LetterSequenceManager is not assigned!");
            enabled = false;
            return;
        }

        letterManager.ConfigureMode(shortTestMode);
        letterManager.EndPhase();

        if (instructionBackground != null)
            instructionBackground.SetActive(true);

        if (statusText != null)
            statusText.text = readyMessage;

        StartCoroutine(RunExperiment());
    }

    private IEnumerator RunExperiment()
    {
        waitingForStart = true;

        Debug.Log("Waiting for SPACE or VR A button...");

        bool previousButtonState = false;

        while (waitingForStart)
        {
            // Read right VR controller A button.
            XRInputDevice rightController =
                XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand);

            bool currentButtonState = false;

            bool buttonAvailable =
                rightController.isValid &&
                rightController.TryGetFeatureValue(
                    XRCommonUsages.primaryButton,
                    out currentButtonState
                );

            bool controllerButtonDown =
                buttonAvailable &&
                currentButtonState &&
                !previousButtonState;

            previousButtonState =
                buttonAvailable && currentButtonState;

            // Read keyboard SPACE.
            bool spaceDown =
                Keyboard.current != null &&
                Keyboard.current.spaceKey.wasPressedThisFrame;

            if (controllerButtonDown || spaceDown)
            {
                waitingForStart = false;

                Debug.Log(controllerButtonDown
                    ? "START: VR A BUTTON PRESSED"
                    : "START: SPACE PRESSED");
            }

            yield return null;
        }

        // Hide instructions.
        if (statusText != null)
            statusText.text = "";

        if (instructionBackground != null)
            instructionBackground.SetActive(false);

        Debug.Log("Instructions hidden.");

        // Start teacher voice and animations.
        if (teacherInstructionVoice != null)
        {
            Debug.Log("Starting teacher speech and animations...");

            yield return StartCoroutine(
                teacherInstructionVoice.PlaySpeechAndWait()
            );

            Debug.Log("Teacher speech coroutine completed.");
        }
        else
        {
            Debug.LogError(
                "TeacherInstructionVoice is NOT assigned!"
            );
        }

        // Start experiment immediately after speech.
        Debug.Log("Starting experiment blocks...");

        for (int block = 1; block <= 3; block++)
        {
            yield return StartCoroutine(StartBlock(block));
        }

        letterManager.EndPhase();

        experimentFinished = true;

        if (statusText != null)
            statusText.text = "";

        Debug.Log("EXPERIMENT COMPLETED SUCCESSFULLY.");
    }

    private IEnumerator StartBlock(int blockNumber)
    {
        Debug.Log("Starting block " + blockNumber);

        letterManager.BeginPhase(
            "Block " + blockNumber,
            blockNumber
        );

        while (!letterManager.IsPhaseComplete)
            yield return null;

        Debug.Log("Block " + blockNumber + " completed.");
    }

    public bool IsExperimentFinished()
    {
        return experimentFinished;
    }
}
