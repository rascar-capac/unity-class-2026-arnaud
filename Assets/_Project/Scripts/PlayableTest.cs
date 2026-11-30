using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[RequireComponent(typeof(Animator))]
public class PlayableTest : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController _animatorController;
    [SerializeField] private AnimationClip _animationClip;
    // [SerializeField] private AnimationClip _anotherAnimationClip;
    [SerializeField][Range(0f, 10f)] private float _tickRate = 1f;
    [SerializeField][Range(0f, 1f)] private float _mixerInputWeight = 1f;

    private PlayableGraph _graph;
    private Animator _animator;
    private AnimationMixerPlayable _animPlayableMixer;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        _graph = PlayableGraph.Create("PlayableTest");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var outputPlayable = AnimationPlayableOutput.Create(_graph, "AnimationPlayableOutput", _animator);
        var testAnimationPlayable1 = AnimationClipPlayable.Create(_graph, _animationClip);
        // var testAnimationPlayable2 = AnimationClipPlayable.Create(_graph, _anotherAnimationClip);

        var animatorControllerPlayable = AnimatorControllerPlayable.Create(_graph, _animatorController);
        _animPlayableMixer = AnimationMixerPlayable.Create(_graph, inputCount: 2);
        _animPlayableMixer.ConnectInput(0, animatorControllerPlayable, sourceOutputIndex: 0);
        _animPlayableMixer.ConnectInput(1, testAnimationPlayable1, sourceOutputIndex: 0);
        // _animPlayableMixer.ConnectInput(1, testAnimationPlayable2, sourceOutputIndex: 0);

        outputPlayable.SetSourcePlayable(_animPlayableMixer);
        _animPlayableMixer.SetInputWeight(0, weight: 1);
        _animPlayableMixer.SetInputWeight(1, weight: 0);
        _graph.Play();
    }

    private void Update()
    {
        _graph.Evaluate(Time.deltaTime * _tickRate);
        _animPlayableMixer.SetInputWeight(0, _mixerInputWeight);
        _animPlayableMixer.SetInputWeight(1, 1 - _mixerInputWeight);
    }

    private void OnDestroy()
    {
        _graph.Destroy();
    }
}
