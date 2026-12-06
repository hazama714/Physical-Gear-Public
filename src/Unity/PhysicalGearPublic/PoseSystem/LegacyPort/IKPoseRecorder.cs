// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Ported from AibouMaker2. Records the six canonical VRM-side IK targets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhysicalGearPublic.PoseSystem;
using UnityEngine;

public sealed class IKPoseRecorder : MonoBehaviour
{
    public static readonly string[] RequiredTargetNames =
    {
        "Face_Setting",
        "RH_Setting",
        "LH_Setting",
        "Body_Setting",
        "RF_Setting",
        "LF_Setting"
    };

    [Header("Persistent storage")]
    public string folderRelativePath = "RecordedPoses";
    public string filePrefix = "pose_";
    public bool saveNow;

    public PoseWrapper LastRecordedPose { get; private set; }
    public string LastSavedPath { get; private set; }
    public string PoseFolderPath => Path.Combine(
        Application.persistentDataPath,
        folderRelativePath);

    private void Update()
    {
#if UNITY_EDITOR
        if (saveNow)
        {
            saveNow = false;
            SaveCurrentPose();
        }
#endif
    }

    public void SaveCurrentPose()
    {
        if (!TryRecordCurrentPose(out string error) ||
            !TrySaveRecordedPose(out _, out error))
        {
            Debug.LogError("[IKPoseRecorder] " + error, this);
        }
    }

    public bool TryRecordCurrentPose(out string error)
    {
        var poses = new List<BonePose>(RequiredTargetNames.Length);
        foreach (string targetName in RequiredTargetNames)
        {
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                error = "Required VRM IK target is missing: " + targetName;
                return false;
            }

            poses.Add(new BonePose
            {
                name = targetName,
                position = target.transform.position,
                rotation = target.transform.rotation
            });
        }

        LastRecordedPose = new PoseWrapper { poses = poses.ToArray() };
        return TryValidatePose(LastRecordedPose, out error);
    }

    public bool TrySaveRecordedPose(out string filePath, out string error)
    {
        filePath = string.Empty;
        if (!TryValidatePose(LastRecordedPose, out error))
        {
            return false;
        }

        Directory.CreateDirectory(PoseFolderPath);
        string prefix = SanitizeFileName(filePrefix);
        if (string.IsNullOrWhiteSpace(prefix))
        {
            prefix = "pose_";
        }

        filePath = GetUniqueFilePath(PoseFolderPath, prefix, ".json");
        File.WriteAllText(filePath, JsonUtility.ToJson(LastRecordedPose, true));
        LastSavedPath = filePath;
        error = string.Empty;
        Debug.Log("[IKPoseRecorder] Saved legacy IK-target pose: " + filePath, this);
        return true;
    }

    public bool TrySaveRecordedPose(
        string requestedName,
        out string filePath,
        out string error)
    {
        filePath = string.Empty;
        if (!TryValidatePose(LastRecordedPose, out error))
        {
            return false;
        }
        if (!PhysicalGearPublicSavedDataUtility.TryCreateNamedJsonPath(
                PoseFolderPath,
                requestedName,
                out filePath,
                out error))
        {
            return false;
        }

        File.WriteAllText(filePath, JsonUtility.ToJson(LastRecordedPose, true));
        LastSavedPath = filePath;
        error = string.Empty;
        Debug.Log("[IKPoseRecorder] Saved named IK-target pose: " + filePath, this);
        return true;
    }

    public static bool TryValidatePose(PoseWrapper wrapper, out string error)
    {
        if (wrapper == null || wrapper.poses == null ||
            wrapper.poses.Length != RequiredTargetNames.Length)
        {
            error = "Legacy pose must contain exactly six IK targets.";
            return false;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (BonePose pose in wrapper.poses)
        {
            if (pose == null ||
                !RequiredTargetNames.Contains(pose.name, StringComparer.Ordinal) ||
                !names.Add(pose.name))
            {
                error = "Pose contains an unknown, empty, or duplicate IK target.";
                return false;
            }

            if (!IsFinite(pose.position) || !IsFinite(pose.rotation))
            {
                error = "Pose contains a non-finite transform: " + pose.name;
                return false;
            }
        }

        string missing = RequiredTargetNames.FirstOrDefault(name => !names.Contains(name));
        if (missing != null)
        {
            error = "Pose is missing IK target: " + missing;
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }

    private static bool IsFinite(Quaternion value)
    {
        return IsFinite(value.x) && IsFinite(value.y) &&
               IsFinite(value.z) && IsFinite(value.w);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static string GetUniqueFilePath(string folder, string prefix, string extension)
    {
        int index = 1;
        string path;
        do
        {
            path = Path.Combine(folder, prefix + index.ToString("D3") + extension);
            index++;
        }
        while (File.Exists(path));

        return path;
    }

    private static string SanitizeFileName(string value)
    {
        string result = value ?? string.Empty;
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            result = result.Replace(invalid.ToString(), string.Empty);
        }

        return result.Trim();
    }
}
