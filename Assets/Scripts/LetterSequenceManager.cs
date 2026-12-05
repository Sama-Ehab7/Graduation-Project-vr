
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;
using TMPro;
using UnityEngine.XR;
using UnityEngine.Events;

public class LetterSequenceManager : MonoBehaviour
{
    [Header("Letter Display")]
    public TextMeshProUGUI letterText;

    [Header("Teacher Instructions Voice")]
    public AudioSource teacherInstructionAudio;
    public float delayAfterVoice = 2f;
    public float audioStartTimeout = 10f;

    [Header("Display Timing (seconds)")]
    public float stimulusDuration = 0.7f;

    [Header("DP1 - Clock")]
    public UnityEvent onDistractorStart;
    public UnityEvent onDistractorStop;

    [Header("Other Distractor Events")]
    public UnityEvent onDistractorRepeat;

    [Header("DP2 - Student3")]
    public UnityEvent onSecondDistractorStart;
    public UnityEvent onSecondDistractorStop;

    [Header("DP3")]
    public UnityEvent onDP3Start;
    public UnityEvent onDP3Stop;

    [Header("DP4")]
    public UnityEvent onDP4Start;
    public UnityEvent onDP4Stop;

    [Header("Game Events")]
    public UnityEvent onGameStart;
    public UnityEvent onGameStop;

    [Header("Distractor Settings")]
    public float researchDistractorInterval = 30f;
    public float shortTestDistractorInterval = 8f;

    private string csvPath;
    private int trialNumber;
    private int blockNumber;
    private int pairsCompleted;
    private int pairsPerBlock;
    private bool shortTestMode;

    private string currentPhase = "NotStarted";
    private bool experimentRunning;
    private bool trialActive;
    private bool responded;
    private bool currentIsTarget;
    private bool isDistractorPhase;

    // Counts DP occurrences across all blocks.
    private int distractorOccurrenceCount = 0;
    private int activeDistractorOccurrence = 0;

    private float secondLetterStartTime;
    private float reactionTime = -1f;
    private float nextDistractorTime;

    private Coroutine sequenceCoroutine;
    private List<LetterPair> pairs = new List<LetterPair>();

    // Controller input tracking
    private bool previousPrimaryButtonState;

    public bool IsPhaseComplete =>
        !experimentRunning && pairsCompleted >= pairsPerBlock;

    private class LetterPair
    {
        public string first;
        public string second;
        public bool target;
        public bool pseudoTarget;

        public LetterPair(
            string first,
            string second,
            bool target,
            bool pseudoTarget)
        {
            this.first = first;
            this.second = second;
            this.target = target;
            this.pseudoTarget = pseudoTarget;
        }
    }

    private void Start()
    {
        distractorOccurrenceCount = 0;
        activeDistractorOccurrence = 0;

        csvPath = Path.Combine(
            Application.persistentDataPath,
            "CPT_Results.csv"
        );

        try
        {
            using (StreamWriter writer = new StreamWriter(
                csvPath, false, Encoding.UTF8))
            {
                writer.WriteLine(
                    "TrialNumber,Phase,BlockNumber,FirstLetter," +
                    "SecondLetter,IsTarget,IsPseudoTarget," +
                    "Response,ReactionTimeSeconds,ErrorType"
                );
            }

            Debug.Log("CPT CSV created: " + csvPath);
        }
        catch (IOException ex)
        {
            Debug.LogError("Could not create CSV: " + ex.Message);
        }
    }

    public void ConfigureMode(bool useShortTestMode)
    {
        shortTestMode = useShortTestMode;
        pairsPerBlock = shortTestMode ? 40 : 450;

        Debug.Log(
            shortTestMode
                ? "SHORT TEST MODE: 40 pairs per block."
                : "RESEARCH MODE: 450 pairs per block."
        );
    }

    private void Update()
    {
        // Read the Right Controller's A button.
        InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool currentButtonState = false;

        if (rightController.isValid)
        {
            rightController.TryGetFeatureValue(
                CommonUsages.primaryButton,
                out currentButtonState
            );
        }

        // Detect a new press of the controller A button.
        bool controllerButtonDown =
            currentButtonState && !previousPrimaryButtonState;

        previousPrimaryButtonState = currentButtonState;

        // Laptop testing: Space performs the same response as controller A.
        bool spaceDown =
            UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame;

        bool buttonDown = controllerButtonDown || spaceDown;

        if (!experimentRunning || !trialActive || responded)
            return;

        if (buttonDown)
        {
            responded = true;

            if (currentIsTarget)
            {
                reactionTime = Time.time - secondLetterStartTime;

                Debug.Log(
                    "Target response | RT: " +
                    reactionTime.ToString("F3") + " seconds"
                );
            }
            else
            {
                Debug.Log("Commission response.");
            }
        }
    }

    public void BeginPhase(string newPhase, int newBlockNumber)
    {
        EndPhase();

        // A new experiment starts when block numbering returns to 1.
        if (newBlockNumber <= 1)
        {
            distractorOccurrenceCount = 0;
            activeDistractorOccurrence = 0;

            Debug.Log("Distraction sequence reset for a new experiment.");
        }

        currentPhase = newPhase;
        blockNumber = newBlockNumber;
        pairsCompleted = 0;

        if (pairsPerBlock <= 0)
            pairsPerBlock = shortTestMode ? 40 : 450;

        pairs = GeneratePairs(pairsPerBlock);

        // Keep the CPT stopped until the teacher finishes speaking.
        experimentRunning = false;

        // Wait for the instruction audio, then start the CPT block.
        sequenceCoroutine = StartCoroutine(WaitForInstructionsThenRunBlock());

        Debug.Log(
            "CPT is waiting for teacher instructions | Block " + blockNumber +
            " | Pairs: " + pairsPerBlock
        );
    }

    public void EndPhase()
    {
        experimentRunning = false;

        // Stop the clock movement and background sound.
        onGameStop?.Invoke();

        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }

        trialActive = false;

        if (isDistractorPhase)
        {
            StopSpecificDistractor();
            isDistractorPhase = false;
        }

        if (letterText != null)
            letterText.text = "";
    }

    private IEnumerator WaitForInstructionsThenRunBlock()
    {
        if (teacherInstructionAudio == null)
        {
            Debug.LogError(
                "Teacher Instruction Audio is not assigned in LetterSequenceManager. " +
                "Assign the Teacher AudioSource in the Inspector. CPT will not start."
            );
            sequenceCoroutine = null;
            yield break;
        }

        if (teacherInstructionAudio.clip == null)
        {
            Debug.LogError(
                "Teacher Instruction AudioSource has no AudioClip assigned. " +
                "CPT will not start."
            );
            sequenceCoroutine = null;
            yield break;
        }

        // Wait for TeacherInstructionVoice to start playing the instructions.
        float timeoutAt = Time.realtimeSinceStartup + audioStartTimeout;

        while (!teacherInstructionAudio.isPlaying &&
               Time.realtimeSinceStartup < timeoutAt)
        {
            yield return null;
        }

        // Do not start the letters if the instruction audio never started.
        if (!teacherInstructionAudio.isPlaying)
        {
            Debug.LogError(
                "Teacher instruction audio did not start within " +
                audioStartTimeout + " seconds. Check TeacherInstructionVoice " +
                "and the Instructions Panel reference. CPT was not started."
            );
            sequenceCoroutine = null;
            yield break;
        }

        Debug.Log("Teacher instructions started.");

        // Wait until the complete instruction audio has finished.
        while (teacherInstructionAudio.isPlaying)
        {
            yield return null;
        }

        Debug.Log(
            "Teacher instructions finished. Waiting " +
            delayAfterVoice + " seconds before CPT starts."
        );

        // Use realtime so the requested 2-second pause is not affected by timeScale.
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, delayAfterVoice)
        );

        // Start the CPT only after the voice and the extra delay.
        experimentRunning = true;

        // Start the clock movement and normal background sound.
        onGameStart?.Invoke();

        Debug.Log(
            "CPT started | Block " + blockNumber +
            " | Pairs: " + pairsPerBlock
        );

        // Run the existing letter sequence without changing its timing or logic.
        yield return RunBlock();

        sequenceCoroutine = null;
    }

    private IEnumerator RunBlock()
    {
        float distractorInterval = shortTestMode
            ? shortTestDistractorInterval
            : researchDistractorInterval;

        const int phaseCount = 6;
        int activePhase = -1;

        for (int i = 0; i < pairs.Count; i++)
        {
            if (!experimentRunning)
                yield break;

            // Divide the block into six alternating phases.
            int phaseIndex = Mathf.Min(
                phaseCount - 1,
                i * phaseCount / pairs.Count
            );

            bool newDistractorPhase = phaseIndex % 2 == 1;

            if (phaseIndex != activePhase)
            {
                activePhase = phaseIndex;

                // Stop the previous DP before entering the next phase.
                if (isDistractorPhase)
                {
                    StopSpecificDistractor();
                }

                isDistractorPhase = newDistractorPhase;

                if (isDistractorPhase)
                {
                    nextDistractorTime =
                        Time.time + distractorInterval;

                    // Count this DP across all blocks.
                    distractorOccurrenceCount++;

                    // Start only the distraction assigned to this DP.
                    StartSpecificDistractor(
                        distractorOccurrenceCount
                    );

                    Debug.Log(
                        "DP occurrence " +
                        distractorOccurrenceCount +
                        " started."
                    );
                }
                else
                {
                    Debug.Log("Non-distractor phase started.");
                }
            }

            if (isDistractorPhase &&
                Time.time >= nextDistractorTime)
            {
                onDistractorRepeat?.Invoke();

                nextDistractorTime =
                    Time.time + distractorInterval;
            }

            LetterPair pair = pairs[i];

            currentIsTarget = pair.target;
            responded = false;
            reactionTime = -1f;
            trialActive = false;

            // Show the first letter.
            if (letterText != null)
                letterText.text = pair.first;

            yield return new WaitForSeconds(stimulusDuration);

            if (!experimentRunning)
                yield break;

            // Replace it directly with the second letter.
            // No blank screen between the two letters.
            if (letterText != null)
                letterText.text = pair.second;

            secondLetterStartTime = Time.time;
            trialActive = true;

            // Response window.
            yield return new WaitForSeconds(stimulusDuration);

            if (!experimentRunning)
                yield break;

            trialActive = false;

            SavePair(pair);
            pairsCompleted++;

            if (pairsCompleted % 10 == 0)
            {
                Debug.Log(
                    "Block " + blockNumber + ": " +
                    pairsCompleted + "/" +
                    pairsPerBlock + " pairs."
                );
            }
        }

        trialActive = false;
        experimentRunning = false;
        sequenceCoroutine = null;

        // Stop the active distraction at natural block completion.
        if (isDistractorPhase)
        {
            StopSpecificDistractor();
            isDistractorPhase = false;
        }

        // Stop the clock when the CPT block finishes.
        onGameStop?.Invoke();

        if (letterText != null)
            letterText.text = "";

        Debug.Log(
            "Block " + blockNumber + " completed: " +
            pairsCompleted + "/" + pairsPerBlock + " pairs."
        );
    }

    private void StartSpecificDistractor(int occurrence)
    {
        activeDistractorOccurrence = occurrence;

        switch (occurrence)
        {
            case 1:
                // First DP: Clock only.
                onDistractorStart?.Invoke();
                Debug.Log("DP1: Clock distraction started.");
                break;

            case 2:
                // Second DP: Student3 only.
                onSecondDistractorStart?.Invoke();
                Debug.Log("DP2: Student3 talking started.");
                break;

            case 3:
                // Third DP: Reserved for a future distraction.
                onDP3Start?.Invoke();
                Debug.Log("DP3 started.");
                break;

            case 4:
                // Fourth DP: Reserved for a future distraction.
                onDP4Start?.Invoke();
                Debug.Log("DP4 started.");
                break;

            default:
                Debug.Log(
                    "DP" + occurrence +
                    " has no distraction assigned yet."
                );
                break;
        }
    }

    private void StopSpecificDistractor()
    {
        switch (activeDistractorOccurrence)
        {
            case 1:
                onDistractorStop?.Invoke();
                Debug.Log("DP1: Clock distraction stopped.");
                break;

            case 2:
                onSecondDistractorStop?.Invoke();
                Debug.Log("DP2: Student3 returned to Idle.");
                break;

            case 3:
                onDP3Stop?.Invoke();
                Debug.Log("DP3 stopped.");
                break;

            case 4:
                onDP4Stop?.Invoke();
                Debug.Log("DP4 stopped.");
                break;
        }

        activeDistractorOccurrence = 0;
    }

    private List<LetterPair> GeneratePairs(int count)
    {
        List<LetterPair> result = new List<LetterPair>();

        int targetCount = Mathf.RoundToInt(count * 0.30f);
        int nonTargetCount = count - targetCount;
        int pseudoCount = Mathf.RoundToInt(nonTargetCount * 0.5f);
        int ordinaryCount = nonTargetCount - pseudoCount;

        // Targets: A followed by K.
        for (int i = 0; i < targetCount; i++)
        {
            result.Add(
                new LetterPair("A", "K", true, false)
            );
        }

        // Pseudo-targets.
        for (int i = 0; i < pseudoCount; i++)
        {
            if (i % 2 == 0)
            {
                result.Add(
                    new LetterPair(
                        "A", RandomNonK(), false, true
                    )
                );
            }
            else
            {
                result.Add(
                    new LetterPair(
                        RandomNonA(), "K", false, true
                    )
                );
            }
        }

        // Ordinary non-targets.
        for (int i = 0; i < ordinaryCount; i++)
        {
            result.Add(
                new LetterPair(
                    RandomNonA(),
                    RandomNonK(),
                    false,
                    false
                )
            );
        }

        // Shuffle the pairs.
        for (int i = result.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            LetterPair temp = result[i];
            result[i] = result[j];
            result[j] = temp;
        }

        return result;
    }

    private string RandomNonA()
    {
        string[] options =
        {
            "B", "C", "D", "E", "F",
            "G", "H", "I", "J"
        };

        return options[
            UnityEngine.Random.Range(0, options.Length)
        ];
    }

    private string RandomNonK()
    {
        string[] options =
        {
            "A", "B", "C", "D", "E",
            "F", "G", "H", "I", "J"
        };

        return options[
            UnityEngine.Random.Range(0, options.Length)
        ];
    }

    private void SavePair(LetterPair pair)
    {
        trialNumber++;

        string response = responded ? "Yes" : "No";
        string errorType;

        if (pair.target && responded)
            errorType = "Correct";
        else if (pair.target && !responded)
            errorType = "Omission";
        else if (!pair.target && responded)
            errorType = "Commission";
        else
            errorType = "CorrectRejection";

        string rtValue = reactionTime >= 0f
            ? reactionTime.ToString(
                "F3", CultureInfo.InvariantCulture)
            : "";

        string row =
            trialNumber + "," +
            (isDistractorPhase ? "DP" : "NDP") + "," +
            blockNumber + "," +
            pair.first + "," +
            pair.second + "," +
            pair.target + "," +
            pair.pseudoTarget + "," +
            response + "," +
            rtValue + "," +
            errorType + "\n";

        try
        {
            using (StreamWriter writer = new StreamWriter(
                csvPath, true, Encoding.UTF8))
            {
                writer.Write(row);
            }
        }
        catch (IOException ex)
        {
            Debug.LogError("Could not save CSV row: " + ex.Message);
        }
    }
}
