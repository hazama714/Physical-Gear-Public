// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Ported from AibouMaker2. Plays legacy IK-target pose sequences.
using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed class PoseSequencePlayer : MonoBehaviour
{
    [SerializeField] private IKPosePlayer posePlayer;

    public string animationDataFile = "pose_sequence_001.json";
    public string sequenceFolderRelativePath = "PoseAnimations";
    public bool isPlayingToggle;

    private bool previousToggleState;
    private Coroutine currentCoroutine;

    public bool IsPlaying => currentCoroutine != null;
    public string LastError { get; private set; }
    public string AnimationFolderPath => Path.Combine(
        Application.persistentDataPath,
        sequenceFolderRelativePath);

    private void Update()
    {
#if UNITY_EDITOR
        if (isPlayingToggle == previousToggleState)
        {
            return;
        }

        previousToggleState = isPlayingToggle;
        if (isPlayingToggle)
        {
            Play(animationDataFile);
        }
        else
        {
            Stop();
        }
#endif
    }

    public bool Play(string fileName)
    {
        Stop();
        LastError = string.Empty;
        animationDataFile = Path.GetFileName(fileName ?? string.Empty);
        if (!TryLoadAnimationData(out PoseAnimationData data, out string error))
        {
            LastError = error;
            Debug.LogError("[PoseSequencePlayer] " + error, this);
            return false;
        }

        isPlayingToggle = true;
        previousToggleState = true;
        currentCoroutine = StartCoroutine(PlaySequence(data));
        LastError = string.Empty;
        return true;
    }

    public void Stop()
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            currentCoroutine = null;
        }

        if (posePlayer != null)
        {
            posePlayer.StopPlayback();
        }

        isPlayingToggle = false;
        previousToggleState = false;
    }

    public bool TryLoadAnimationData(
        out PoseAnimationData data,
        out string error)
    {
        return PoseSequenceBuilder.TryReadSequenceFile(
            AnimationFolderPath,
            Path.GetFileName(animationDataFile ?? string.Empty),
            out data,
            out error
        );
    }

    private IEnumerator PlaySequence(PoseAnimationData data)
    {
        do
        {
            foreach (PoseFrame frame in data.sequence)
            {
                if (!isPlayingToggle)
                {
                    currentCoroutine = null;
                    yield break;
                }

                if (posePlayer == null)
                {
                    Fail("IKPosePlayer reference is missing.");
                    yield break;
                }

                if (!posePlayer.TryLoadPoseData(
                        frame.poseFile,
                        out PoseWrapper pose,
                        out string loadError))
                {
                    Fail(loadError);
                    yield break;
                }

                if (!posePlayer.PlayPoseData(pose, frame.duration, out string playError))
                {
                    Fail(playError);
                    yield break;
                }

                while (posePlayer.IsPlaying)
                {
                    if (!isPlayingToggle)
                    {
                        posePlayer.StopPlayback();
                        currentCoroutine = null;
                        yield break;
                    }

                    yield return null;
                }
            }
        }
        while (data.loop && isPlayingToggle);

        currentCoroutine = null;
        isPlayingToggle = false;
        previousToggleState = false;
    }

    private void Fail(string error)
    {
        LastError = error;
        Debug.LogError("[PoseSequencePlayer] " + error, this);
        currentCoroutine = null;
        isPlayingToggle = false;
        previousToggleState = false;
    }
}
