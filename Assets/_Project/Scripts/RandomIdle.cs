using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[RequireComponent(typeof(Animator))]
public class RandomIdle : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController _animatorController;
    [SerializeField] private List<AnimationClip> _idleEventList;
    [SerializeField][Range(0f, 10f)] private float _tickRate = 1f;
    [SerializeField] private float _timeBeforeIdleEvent = 5f;
    [SerializeField] private float _transitionTime = 0.5f;
    [SerializeField] private AnimationClip _idleClip;
    [SerializeField] private StarterAssetsInputs _inputs;

    private PlayableGraph _graph;
    private Animator _animator;
    private AnimationMixerPlayable _mixerPlayable;
    private float _idleEventTimer;
    private Coroutine _transitionCoroutine;
    private bool _isPlayingIdleEvent;
    private bool _isPlayingInteraction;

    private const int ANIMATOR_CONTROLLER_INPUT_INDEX = 0;
    private const int IDLE_EVENT_INPUT_INDEX = 1;
    private const int INTERACTION_INPUT_INDEX = 2;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        _graph = PlayableGraph.Create("PlayableIdle");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        _mixerPlayable = AnimationMixerPlayable.Create(_graph, inputCount: 3);

        var outputPlayable = AnimationPlayableOutput.Create(_graph, "AnimationPlayableOutput", _animator);
        var animatorControllerPlayable = AnimatorControllerPlayable.Create(_graph, _animatorController);

        _mixerPlayable.ConnectInput(ANIMATOR_CONTROLLER_INPUT_INDEX, animatorControllerPlayable, sourceOutputIndex: 0);
        _mixerPlayable.SetInputWeight(ANIMATOR_CONTROLLER_INPUT_INDEX, weight: 1);

        outputPlayable.SetSourcePlayable(_mixerPlayable);
        _graph.Play();
    }

    private void Update()
    {
        _graph.Evaluate(Time.deltaTime * _tickRate);

        HandleIdleEvents();

        if (_isPlayingInteraction)
        {
            CheckInteractionCompletion();
        }
    }

    private void HandleIdleEvents()
    {
        if (!IsInIdleState())
        {
            StopIdleEvent();

            return;
        }

        if (_isPlayingIdleEvent)
        {
            CheckIdleEventCompletion();
        }
        else
        {
            TryPlayIdleEvent();
        }
    }

    private bool IsInIdleState()
    {
        //on check si on se trouve dans le blend tree idle walk run, et si la speed est à 0
        return
            !_isPlayingInteraction &&
            _animator.GetCurrentAnimatorClipInfo(0).Length > 0 && _animator.GetCurrentAnimatorClipInfo(0)[0].clip == _idleClip
            && _animator.GetFloat("Speed") == 0f;
    }

    private void StopIdleEvent()
    {
        if (!_isPlayingIdleEvent)
        {
            return;
        }

        ToggleIdleEvent(false);
    }

    private void CheckIdleEventCompletion()
    {
        if (_mixerPlayable.GetInput(IDLE_EVENT_INPUT_INDEX).IsDone())
        {
            StopIdleEvent();
        }
    }

    private void CheckInteractionCompletion()
    {
        if (_mixerPlayable.GetInput(INTERACTION_INPUT_INDEX).IsDone())
        {
            StopInteraction();
        }
    }

    private void StopInteraction()
    {
        if (_isPlayingInteraction)
        {
            _transitionCoroutine = StartCoroutine(TransitionPlayablesCoroutine(_mixerPlayable, ANIMATOR_CONTROLLER_INPUT_INDEX));
            _isPlayingInteraction = false;
            _inputs.MovementAllowed = true;
        }
    }

    private void TryPlayIdleEvent()
    {
        if (_isPlayingIdleEvent)
        {
            return;
        }

        _idleEventTimer += Time.deltaTime;

        if (_idleEventTimer > _timeBeforeIdleEvent)
        {
            StartIdleEvent();
        }
    }

    private void StartIdleEvent()
    {
        AnimationClip randomIdleEvent = _idleEventList[Random.Range(0, _idleEventList.Count)];
        AddAnimation(randomIdleEvent, IDLE_EVENT_INPUT_INDEX);
        ToggleIdleEvent(true);
    }

    private void ToggleIdleEvent(bool mustPlayEvent)
    {
        int toIndex = mustPlayEvent ? IDLE_EVENT_INPUT_INDEX : ANIMATOR_CONTROLLER_INPUT_INDEX;

        _transitionCoroutine = StartCoroutine(TransitionPlayablesCoroutine(_mixerPlayable, toIndex));
        _idleEventTimer = 0;
        _isPlayingIdleEvent = mustPlayEvent;
    }

    private IEnumerator TransitionPlayablesCoroutine(AnimationMixerPlayable mixer, int toIndex, float? transitionTime = null)
    {
        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }

        float transitionTimer = 0f;
        transitionTime ??= _transitionTime;
        float[] startingValues = new float[mixer.GetInputCount()];

        for (int inputIndex = 0; inputIndex < mixer.GetInputCount(); inputIndex++)
        {
            startingValues[inputIndex] = mixer.GetInput(inputIndex).IsValid() ? mixer.GetInputWeight(inputIndex) : 0f;
        }

        while (transitionTimer < transitionTime.Value)
        {
            for (int inputIndex = 0; inputIndex < mixer.GetInputCount(); inputIndex++)
            {
                float weight = Mathf.InverseLerp(startingValues[inputIndex], inputIndex == toIndex ? 1f : 0f, transitionTimer / transitionTime.Value);

                if (mixer.GetInput(inputIndex).IsValid())
                {
                    mixer.SetInputWeight(inputIndex, weight);
                }
            }
            transitionTimer += Time.deltaTime;

            yield return null;
        }

        for (int inputIndex = 0; inputIndex < mixer.GetInputCount(); inputIndex++)
        {
            if (mixer.GetInput(inputIndex).IsValid())
            {
                mixer.SetInputWeight(inputIndex, inputIndex == toIndex ? 1 : 0);
            }

            var playable = mixer.GetInput(inputIndex);

            if (inputIndex != toIndex && inputIndex != ANIMATOR_CONTROLLER_INPUT_INDEX && playable.IsValid())
            {
                playable.Destroy();
            }
        }

        _transitionCoroutine = null;
    }

    //TODO: interface
    public void InjectInteractionAnimation(AnimationClip clip, float? transitionTime = null)
    {
        AddAnimation(clip, INTERACTION_INPUT_INDEX);
        _transitionCoroutine = StartCoroutine(TransitionPlayablesCoroutine(_mixerPlayable, INTERACTION_INPUT_INDEX, transitionTime));
        _isPlayingInteraction = true;
        _inputs.MovementAllowed = false;
    }

    private void AddAnimation(AnimationClip clip, int inputIndex, float weight = 0f)
    {
        var clipPlayable = AnimationClipPlayable.Create(_graph, clip);
        clipPlayable.SetDuration(clip.length);

        _mixerPlayable.ConnectInput(inputIndex, clipPlayable, sourceOutputIndex: 0);
        _mixerPlayable.SetInputWeight(inputIndex, weight);
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new(Vector2.zero, new(300, 200)));

        GUILayout.Label("Animator controller: " + _mixerPlayable.GetInputWeight(ANIMATOR_CONTROLLER_INPUT_INDEX).ToString("0.00"));
        GUILayout.Label("Idle events: " + (_mixerPlayable.GetInput(IDLE_EVENT_INPUT_INDEX).IsValid() ? _mixerPlayable.GetInputWeight(IDLE_EVENT_INPUT_INDEX).ToString("0.00") : 0.ToString("0.00")));
        GUILayout.Label("Interactions: " + (_mixerPlayable.GetInput(INTERACTION_INPUT_INDEX).IsValid() ? _mixerPlayable.GetInputWeight(INTERACTION_INPUT_INDEX).ToString("0.00") : 0.ToString("0.00")));

        GUILayout.EndArea();
    }

    private void OnDestroy()
    {
        _graph.Destroy();
    }
}
