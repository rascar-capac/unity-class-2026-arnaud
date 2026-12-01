using UnityEngine;

public class AnimationInjection : MonoBehaviour
{
    [SerializeField] private AnimationClip _clip;

    private void Start()
    {
        Invoke(nameof(Inject), 2f);
    }

    private void Inject()
    {
        FindAnyObjectByType<RandomIdle>().InjectInteractionAnimation(_clip);
    }
}
