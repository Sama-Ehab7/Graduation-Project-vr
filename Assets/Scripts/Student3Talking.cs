
using UnityEngine;

public class Student3Talking : MonoBehaviour
{
    [Header("Animator")]
    [SerializeField] private Animator animator;

    private static readonly int IsTalkingHash =
        Animator.StringToHash("IsTalking");

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    public void StartTalking()
    {
        if (animator == null)
        {
            Debug.LogError("Student3Talking: Animator is missing!");
            return;
        }

        animator.SetBool(IsTalkingHash, true);
        Debug.Log("Student3 started talking.");
    }

    public void StopTalking()
    {
        if (animator == null)
            return;

        animator.SetBool(IsTalkingHash, false);
        Debug.Log("Student3 stopped talking.");
    }
}
