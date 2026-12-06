// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Ported from AibouMaker2. Keeps its optional prefab UI and exposes a minimal API.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhysicalGearPublic.PoseSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PoseSequenceBuilder : MonoBehaviour
{
    [Header("Optional legacy UI")]
    public Transform entryContainer;
    public GameObject entryPrefab;
    public Button loadButton;
    public Button saveButton;
    public TMP_InputField inputSaveName;
    public Toggle toggleLoop;
    public TMP_Text statusText;

    public string folderRelativePath = "RecordedPoses";
    public string sequenceFolderRelativePath = "PoseAnimations";

    private readonly List<PoseFrameEntryUI> entries = new List<PoseFrameEntryUI>();
    private readonly List<PoseFrame> frames = new List<PoseFrame>();
    private readonly List<string> availablePoseFiles = new List<string>();
    private readonly List<string> availableSequenceFiles = new List<string>();

    public IReadOnlyList<PoseFrame> Frames => frames;
    public IReadOnlyList<string> AvailablePoseFiles => availablePoseFiles;
    public IReadOnlyList<string> AvailableSequenceFiles => availableSequenceFiles;
    public string PoseFolderPath => Path.Combine(
        Application.persistentDataPath,
        folderRelativePath);
    public string SequenceFolderPath => Path.Combine(
        Application.persistentDataPath,
        sequenceFolderRelativePath);

    private void Start()
    {
        if (loadButton != null)
        {
            loadButton.onClick.AddListener(LoadPoseFiles);
        }

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(SaveSequenceFromLegacyUi);
        }
    }

    public void LoadPoseFiles()
    {
        availablePoseFiles.Clear();
        if (Directory.Exists(PoseFolderPath))
        {
            foreach (string path in Directory.GetFiles(PoseFolderPath, "*.json"))
            {
                try
                {
                    PoseWrapper pose = JsonUtility.FromJson<PoseWrapper>(File.ReadAllText(path));
                    if (IKPoseRecorder.TryValidatePose(pose, out _))
                    {
                        availablePoseFiles.Add(Path.GetFileName(path));
                    }
                }
                catch (Exception)
                {
                    // Invalid JSON is excluded from the pose list.
                }
            }
        }

        availablePoseFiles.Sort(StringComparer.OrdinalIgnoreCase);
        RebuildLegacyUi();
        SetStatus(availablePoseFiles.Count + " valid pose files loaded.");
    }

    public void LoadSequenceFiles()
    {
        availableSequenceFiles.Clear();
        if (Directory.Exists(SequenceFolderPath))
        {
            foreach (string path in Directory.GetFiles(
                         SequenceFolderPath,
                         "*.json"))
            {
                if (TryReadSequenceFile(
                        SequenceFolderPath,
                        Path.GetFileName(path),
                        out _,
                        out _))
                {
                    availableSequenceFiles.Add(Path.GetFileName(path));
                }
            }
        }

        availableSequenceFiles.Sort(StringComparer.OrdinalIgnoreCase);
        SetStatus(availableSequenceFiles.Count + " valid motion files loaded.");
    }

    public bool AddPose(string fileName, float duration, out string error)
    {
        string safeName = Path.GetFileName(fileName ?? string.Empty);
        if (!availablePoseFiles.Contains(safeName, StringComparer.OrdinalIgnoreCase))
        {
            error = "Pose is not in the validated pose list: " + safeName;
            return false;
        }

        if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0f)
        {
            error = "Duration must be finite and non-negative.";
            return false;
        }

        frames.Add(new PoseFrame { poseFile = safeName, duration = duration });
        error = string.Empty;
        return true;
    }

    public bool MoveFrame(int index, int delta)
    {
        int next = index + delta;
        if (index < 0 || index >= frames.Count || next < 0 || next >= frames.Count)
        {
            return false;
        }

        PoseFrame frame = frames[index];
        frames.RemoveAt(index);
        frames.Insert(next, frame);
        return true;
    }

    public bool RemoveFrame(int index)
    {
        if (index < 0 || index >= frames.Count)
        {
            return false;
        }

        frames.RemoveAt(index);
        return true;
    }

    public void ClearFrames()
    {
        frames.Clear();
    }

    public bool SaveSequence(
        string requestedName,
        bool loop,
        out string filePath,
        out string error)
    {
        filePath = string.Empty;
        if (frames.Count == 0)
        {
            error = "Sequence has no poses.";
            return false;
        }

        string safeName = SanitizeFileName(requestedName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "pose_sequence";
        }

        Directory.CreateDirectory(SequenceFolderPath);
        filePath = Path.Combine(SequenceFolderPath, safeName + ".json");
        int suffix = 1;
        while (File.Exists(filePath))
        {
            filePath = Path.Combine(
                SequenceFolderPath,
                safeName + "_" + suffix.ToString("D3") + ".json");
            suffix++;
        }

        PoseAnimationData data = CreateSequenceData(loop);
        File.WriteAllText(filePath, JsonUtility.ToJson(data, true));
        error = string.Empty;
        SetStatus("Saved: " + Path.GetFileName(filePath));
        return true;
    }

    public bool TrySaveSequenceNamed(
        string requestedName,
        bool loop,
        out string filePath,
        out string error)
    {
        filePath = string.Empty;
        if (frames.Count == 0)
        {
            error = "MotionにPoseが登録されていません。";
            return false;
        }
        if (!PhysicalGearPublicSavedDataUtility.TryCreateNamedJsonPath(
                SequenceFolderPath,
                requestedName,
                out filePath,
                out error))
        {
            return false;
        }

        PoseAnimationData data = CreateSequenceData(loop);
        if (!TryValidateSequenceData(data, out error))
        {
            return false;
        }
        File.WriteAllText(filePath, JsonUtility.ToJson(data, true));
        error = string.Empty;
        SetStatus("Saved named motion: " + Path.GetFileName(filePath));
        return true;
    }

    public bool TryDeleteMotionFile(string fileName, out string error)
    {
        if (!PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                SequenceFolderPath,
                fileName,
                requireExisting: true,
                out string path,
                out error))
        {
            return false;
        }
        File.Delete(path);
        error = string.Empty;
        return true;
    }

    public bool TryDeletePoseFile(string fileName, out string error)
    {
        if (!PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                PoseFolderPath,
                fileName,
                requireExisting: true,
                out string path,
                out error))
        {
            return false;
        }
        if (!TryFindMotionReferences(
                Path.GetFileName(fileName),
                out List<string> references,
                out error))
        {
            return false;
        }
        if (references.Count > 0)
        {
            error = "このPoseはMotionから参照されているため削除できません: " +
                string.Join(", ", references);
            return false;
        }

        File.Delete(path);
        error = string.Empty;
        return true;
    }

    public bool TryFindMotionReferences(
        string poseFileName,
        out List<string> references,
        out string error)
    {
        references = new List<string>();
        if (!Directory.Exists(SequenceFolderPath))
        {
            error = string.Empty;
            return true;
        }

        string safePoseName = Path.GetFileName(poseFileName ?? string.Empty);
        foreach (string path in Directory.GetFiles(SequenceFolderPath, "*.json"))
        {
            string motionFile = Path.GetFileName(path);
            if (!TryReadSequenceFile(
                    SequenceFolderPath,
                    motionFile,
                    out PoseAnimationData data,
                    out string readError))
            {
                error = "Motion参照を確認できないためPoseを削除しません。" +
                    " File=" + motionFile + " Error=" + readError;
                return false;
            }
            if (data.sequence.Any(frame => string.Equals(
                    Path.GetFileName(frame.poseFile),
                    safePoseName,
                    StringComparison.OrdinalIgnoreCase)))
            {
                references.Add(motionFile);
            }
        }

        error = string.Empty;
        return true;
    }

    public static bool TryReadSequenceFile(
        string folder,
        string fileName,
        out PoseAnimationData data,
        out string error)
    {
        data = null;
        if (!PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                folder,
                fileName,
                requireExisting: true,
                out string path,
                out error))
        {
            return false;
        }
        try
        {
            data = JsonUtility.FromJson<PoseAnimationData>(File.ReadAllText(path));
        }
        catch (Exception exception)
        {
            error = "Motion JSON parse failed: " + exception.Message;
            return false;
        }
        return TryValidateSequenceData(data, out error);
    }

    public static bool TryValidateSequenceData(
        PoseAnimationData data,
        out string error)
    {
        if (data == null || data.sequence == null || data.sequence.Length == 0)
        {
            error = "Motion is empty.";
            return false;
        }
        foreach (PoseFrame frame in data.sequence)
        {
            if (frame == null || string.IsNullOrWhiteSpace(frame.poseFile) ||
                Path.GetFileName(frame.poseFile) != frame.poseFile ||
                float.IsNaN(frame.duration) || float.IsInfinity(frame.duration) ||
                frame.duration < 0f)
            {
                error = "Motion contains an invalid frame.";
                return false;
            }
        }
        error = string.Empty;
        return true;
    }

    private PoseAnimationData CreateSequenceData(bool loop)
    {
        return new PoseAnimationData
        {
            loop = loop,
            sequence = frames.Select(frame => new PoseFrame
            {
                poseFile = frame.poseFile,
                duration = frame.duration
            }).ToArray()
        };
    }

    public void MoveUp(PoseFrameEntryUI target)
    {
        int index = entries.IndexOf(target);
        if (index <= 0)
        {
            return;
        }

        entries.RemoveAt(index);
        entries.Insert(index - 1, target);
        RedrawEntries();
    }

    public void MoveDown(PoseFrameEntryUI target)
    {
        int index = entries.IndexOf(target);
        if (index < 0 || index >= entries.Count - 1)
        {
            return;
        }

        entries.RemoveAt(index);
        entries.Insert(index + 1, target);
        RedrawEntries();
    }

    public void Remove(PoseFrameEntryUI target)
    {
        entries.Remove(target);
        if (target != null)
        {
            Destroy(target.gameObject);
        }
        RedrawEntries();
    }

    private void RebuildLegacyUi()
    {
        if (entryContainer == null || entryPrefab == null)
        {
            return;
        }

        foreach (Transform child in entryContainer)
        {
            Destroy(child.gameObject);
        }
        entries.Clear();

        foreach (string fileName in availablePoseFiles)
        {
            GameObject instance = Instantiate(entryPrefab, entryContainer);
            PoseFrameEntryUI entry = instance.GetComponent<PoseFrameEntryUI>();
            if (entry != null)
            {
                entry.Setup(fileName, this);
                entries.Add(entry);
            }
        }
    }

    private void SaveSequenceFromLegacyUi()
    {
        frames.Clear();
        foreach (PoseFrameEntryUI entry in entries)
        {
            frames.Add(new PoseFrame
            {
                poseFile = entry.GetFileName(),
                duration = entry.GetDuration()
            });
        }

        string name = inputSaveName != null ? inputSaveName.text : "pose_sequence";
        bool loop = toggleLoop != null && toggleLoop.isOn;
        if (!SaveSequence(name, loop, out _, out string error))
        {
            SetStatus(error);
        }
    }

    private void RedrawEntries()
    {
        for (int index = 0; index < entries.Count; index++)
        {
            entries[index].transform.SetSiblingIndex(index);
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log("[PoseSequenceBuilder] " + message, this);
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
