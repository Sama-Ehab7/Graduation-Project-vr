
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class CrowdDistraction : MonoBehaviour
{
    [Header("Crowd Characters")]
    [SerializeField] private Transform[] characters;

    [Header("Movement")]
    [SerializeField] private float walkingSpeed = 0.5f;

    [Header("Crowd Audio")]
    [SerializeField] private AudioClip crowdClip;
    [SerializeField] private float crowdVolume = 0.5f;

    private AudioSource audioSource;
    private bool isActive = false;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        // Automatically collect direct child characters
        if (characters == null || characters.Length == 0)
        {
            characters = new Transform[transform.childCount];

            for (int i = 0; i < transform.childCount; i++)
            {
                characters[i] = transform.GetChild(i);
            }
        }

        audioSource.clip = crowdClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = crowdVolume;
        audioSource.spatialBlend = 0f;
    }

    private void Update()
    {
        if (!isActive)
            return;

        foreach (Transform character in characters)
        {
            if (character == null)
                continue;

            // Move forward according to each character's facing direction
            Vector3 direction = Vector3.ProjectOnPlane(
                character.forward, Vector3.up
            ).normalized;

            character.position += direction * walkingSpeed * Time.deltaTime;
        }
    }

    public void StartCrowd()
    {
        isActive = true;

        if (audioSource != null && crowdClip != null)
        {
            audioSource.Play();
        }

        Debug.Log("DP3: Crowd distraction started.");
    }

    public void StopCrowd()
    {
        isActive = false;

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        Debug.Log("DP3: Crowd distraction stopped.");
    }
}
