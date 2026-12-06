// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Ported from AibouMaker2. Interpolates the six VRM-side IK targets.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed class IKPosePlayer : MonoBehaviour
{
    [Header("Persistent pose file")]
    public string poseFileName = "pose_001.json";
    public string folderRelativePath = "RecordedPoses";
    public float defaultInterpolationSeconds = 1f;

    [Header("Editor triggers")]
    public bool loadNow;
    public bool stopNow;

    private Coroutine playbackCoroutine;

    public bool IsPlaying { get; private set; }
    public string LastError { get; private set; }
    public PoseWrapper LoadedPose { get; private set; }
    public float DiagnosticLinearProgress { get; private set; }
    public float DiagnosticSmoothedProgress { get; private set; }
    public float DiagnosticDurationSeconds { get; private set; }
    public int DiagnosticStartFrame { get; private set; } = -1;
    public PoseWrapper DiagnosticStartPose { get; private set; }
    public PoseWrapper DiagnosticTargetPose { get; private set; }
    public string PoseFolderPath => Path.Combine(
        Application.persistentDataPath,
        folderRelativePath);

    private void Update()
    {
#if UNITY_EDITOR
        if (loadNow)
        {
            loadNow = false;
            LoadPose();
        }

        if (stopNow)
        {
            stopNow = false;
            StopPlayback();
        }
#endif
    }

    public void LoadPose()
    {
        LastError = string.Empty;
        if (!TryLoadPoseData(poseFileName, out PoseWrapper pose, out string error) ||
            !PlayPoseData(pose, defaultInterpolationSeconds, out error))
        {
            LastError = error;
            Debug.LogError("[IKPosePlayer] " + error, this);
        }
    }

    public bool TryLoadPoseData(
        string fileName,
        out PoseWrapper pose,
        out string error)
    {
        pose = null;
        string path = Path.Combine(
            PoseFolderPath,
            Path.GetFileName(fileName ?? string.Empty));
        if (!File.Exists(path))
        {
            error = "Pose file not found: " + path;
            return false;
        }

        try
        {
            pose = JsonUtility.FromJson<PoseWrapper>(File.ReadAllText(path));
        }
        catch (Exception exception)
        {
            error = "Pose JSON parse failed: " + exception.Message;
            return false;
        }

        if (!IKPoseRecorder.TryValidatePose(pose, out error))
        {
            return false;
        }

        LoadedPose = pose;
        LastError = string.Empty;
        return true;
    }

    public bool PlayPoseData(PoseWrapper pose, float duration, out string error)
    {
        if (!IKPoseRecorder.TryValidatePose(pose, out error))
        {
            return false;
        }

        if (!TryResolveTargets(out Dictionary<string, Transform> targets, out error))
        {
            return false;
        }

        StopPlayback();
        var start = new Dictionary<string, BonePose>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, Transform> pair in targets)
        {
            start[pair.Key] = new BonePose
            {
                name = pair.Key,
                position = pair.Value.position,
                rotation = pair.Value.rotation
            };
        }

        DiagnosticStartPose = new PoseWrapper
        {
            poses = start.Values.Select(ClonePose).ToArray()
        };
        DiagnosticTargetPose = ClonePoseWrapper(pose);
        DiagnosticDurationSeconds = Mathf.Max(0f, duration);
        DiagnosticLinearProgress = 0f;
        DiagnosticSmoothedProgress = 0f;
        DiagnosticStartFrame = Time.frameCount;

        playbackCoroutine = StartCoroutine(
            PlayRoutine(start, targets, pose, Mathf.Max(0f, duration)));
        LastError = string.Empty;
        error = string.Empty;
        return true;
    }

    public void StopPlayback()
    {
        if (playbackCoroutine != null)
        {
            StopCoroutine(playbackCoroutine);
            playbackCoroutine = null;
        }

        IsPlaying = false;
        DiagnosticLinearProgress = 0f;
        DiagnosticSmoothedProgress = 0f;
    }

    private IEnumerator PlayRoutine(
        Dictionary<string, BonePose> start,
        Dictionary<string, Transform> targets,
        PoseWrapper targetPose,
        float duration)
    {
        IsPlaying = true;
        float elapsed = 0f;
        do
        {
            float linear = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            float t = Mathf.SmoothStep(0f, 1f, linear);
            DiagnosticLinearProgress = linear;
            DiagnosticSmoothedProgress = t;
            foreach (BonePose destination in targetPose.poses)
            {
                Transform target = targets[destination.name];
                BonePose origin = start[destination.name];
                target.position = Vector3.Lerp(origin.position, destination.position, t);
                target.rotation = Quaternion.Slerp(origin.rotation, destination.rotation, t);
            }

            if (linear >= 1f)
            {
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
        while (true);

        IsPlaying = false;
        DiagnosticLinearProgress = 1f;
        DiagnosticSmoothedProgress = 1f;
        playbackCoroutine = null;
    }

    private static BonePose ClonePose(BonePose source)
    {
        return new BonePose
        {
            name = source.name,
            position = source.position,
            rotation = source.rotation
        };
    }

    private static PoseWrapper ClonePoseWrapper(PoseWrapper source)
    {
        if (source == null || source.poses == null)
        {
            return null;
        }

        return new PoseWrapper
        {
            poses = source.poses.Select(ClonePose).ToArray()
        };
    }

    private static bool TryResolveTargets(
        out Dictionary<string, Transform> targets,
        out string error)
    {
        targets = new Dictionary<string, Transform>(StringComparer.Ordinal);
        foreach (string targetName in IKPoseRecorder.RequiredTargetNames)
        {
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                error = "Required VRM IK target is missing: " + targetName;
                return false;
            }

            targets.Add(targetName, target.transform);
        }

        error = string.Empty;
        return true;
    }
}
