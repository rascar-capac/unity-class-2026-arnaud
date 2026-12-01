using UnityEngine;

public class AnimationInjection : MonoBehaviour
{
    [SerializeField] private AnimationClip _clip;

    private void OnTriggerEnter(Collider collider)
    {
        if (collider.TryGetComponent(out IInteractor interactor))
        {
            interactor.InjectInteractionAnimation(_clip);
        }
    }
}
