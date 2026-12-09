using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class DispatcherForwardMotion : MonoBehaviour
{
    [SerializeField, Min(0f)] private float speed = 3.6f;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        Advance(Time.deltaTime);
    }

    public void Advance(float deltaTime)
    {
        if (!animator)
            animator = GetComponent<Animator>();
        animator.SetFloat(Speed, speed);
        transform.position += transform.forward * (speed * deltaTime);
    }
}
