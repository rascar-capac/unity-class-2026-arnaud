using System.Collections;
using System.Collections.Generic;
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

    private PlayableGraph _graph;
    private Animator _animator;
    private AnimationMixerPlayable _playableMixer;
    private float _idleEventTimer;
    private List<AnimationClipPlayable> _playableIdleEventList = new();
    private int _idleEventBeingPlayed = -1;
    private Coroutine _toggleCoroutine;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        _graph = PlayableGraph.Create("PlayableIdle");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var outputPlayable = AnimationPlayableOutput.Create(_graph, "AnimationPlayableOutput", _animator);

        var animatorControllerPlayable = AnimatorControllerPlayable.Create(_graph, _animatorController);

        foreach (AnimationClip clip in _idleEventList)
        {
            var playableClip = AnimationClipPlayable.Create(_graph, clip);
            playableClip.SetDuration(clip.length);
            _playableIdleEventList.Add(playableClip);
        }

        _playableMixer = AnimationMixerPlayable.Create(_graph, inputCount: _playableIdleEventList.Count + 1);
        _playableMixer.ConnectInput(0, animatorControllerPlayable, sourceOutputIndex: 0);

        _playableMixer.SetInputWeight(0, weight: 1);

        for (int clipIndex = 0; clipIndex < _playableIdleEventList.Count; clipIndex++)
        {
            _playableMixer.ConnectInput(clipIndex + 1, _playableIdleEventList[clipIndex], sourceOutputIndex: 0);
            _playableMixer.SetInputWeight(clipIndex + 1, weight: 0);
        }

        outputPlayable.SetSourcePlayable(_playableMixer);
        _graph.Play();
    }

    private void Update()
    {
        _graph.Evaluate(Time.deltaTime * _tickRate);

        HandleIdleEvents();
    }

    private void HandleIdleEvents()
    {
        if (!IsInIdleState())
        {
            StopIdleEvent();

            return;
        }

        if (_idleEventBeingPlayed > -1)
        {
            CheckIdleEventCompletion();
        }
        else
        {
            WaitForIdleEvent();
        }
    }

    private bool IsInIdleState()
    {
        //on check si on se trouve dans le blend tree idle walk run, et si la speed est à 0
        return _animator.GetCurrentAnimatorClipInfo(0)[0].clip == _idleClip && _animator.GetFloat("Speed") == 0f;
    }

    private void StopIdleEvent()
    {
        if (_idleEventBeingPlayed == -1)
        {
            return;
        }

        if (_toggleCoroutine != null)
        {
            StopCoroutine(_toggleCoroutine);
            _toggleCoroutine = null;
        }

        _toggleCoroutine = StartCoroutine(ToggleEventIdleCoroutine(mustPlayEvent: false, _idleEventBeingPlayed + 1));

        _idleEventBeingPlayed = -1;
        _idleEventTimer = 0;
    }

    private void CheckIdleEventCompletion()
    {
        if (!_playableIdleEventList[_idleEventBeingPlayed].IsDone())
        {
            return;
        }

        StopIdleEvent();
    }

    private void WaitForIdleEvent()
    {
        if (_idleEventBeingPlayed > -1)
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
        _idleEventBeingPlayed = Random.Range(0, _playableIdleEventList.Count);
        _playableIdleEventList[_idleEventBeingPlayed].SetTime(0);
        _playableIdleEventList[_idleEventBeingPlayed].SetDone(false);

        if (_toggleCoroutine != null)
        {
            StopCoroutine(_toggleCoroutine);
            _toggleCoroutine = null;
        }

        _toggleCoroutine = StartCoroutine(ToggleEventIdleCoroutine(mustPlayEvent: true, _idleEventBeingPlayed + 1));
    }

    private IEnumerator ToggleEventIdleCoroutine(bool mustPlayEvent, int idleEventMixerIndex)
    {
        float transitionTimer = 0f;
        int inputIndexToEnable = mustPlayEvent ? idleEventMixerIndex : 0;
        int inputIndexToDisable = mustPlayEvent ? 0 : idleEventMixerIndex;

        while (transitionTimer < _transitionTime)
        {
            float weight = transitionTimer / _transitionTime;
            _playableMixer.SetInputWeight(inputIndexToEnable, weight);
            _playableMixer.SetInputWeight(inputIndexToDisable, 1 - weight);
            transitionTimer += Time.deltaTime;

            yield return null;
        }

        _playableMixer.SetInputWeight(inputIndexToEnable, 1);
        _playableMixer.SetInputWeight(inputIndexToDisable, 0);

        _toggleCoroutine = null;
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new(Vector2.zero, new(300, 100)));

        GUILayout.Label("Animator controller: " + _playableMixer.GetInputWeight(0).ToString("0.00"));

        for (int mixerIndex = 1; mixerIndex < _playableMixer.GetInputCount(); mixerIndex++)
        {
            GUILayout.Label(_idleEventList[mixerIndex - 1].name + ": " + _playableMixer.GetInputWeight(mixerIndex).ToString("0.00"));
        }

        GUILayout.EndArea();
    }

    private void OnDestroy()
    {
        _graph.Destroy();
    }
}
