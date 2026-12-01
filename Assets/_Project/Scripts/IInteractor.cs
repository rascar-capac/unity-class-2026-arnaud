using UnityEngine;

public interface IInteractor
{
    public void InjectInteractionAnimation(AnimationClip clip, float? transitionTime = null);
}
