// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Ported from AibouMaker2. Lists validated legacy IK-target pose files.
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PosePreviewController : MonoBehaviour
{
    [SerializeField] private IKPosePlayer posePlayer;

    [Header("Optional legacy UI")]
    public Transform entryContainer;
    public GameObject entryPrefab;
    public Button loadButton;

    private readonly List<string> poseFiles = new List<string>();
    public IReadOnlyList<string> PoseFiles => poseFiles;
    public string FolderPath => Path.Combine(
        Application.persistentDataPath,
        "RecordedPoses");

    private void Start()
    {
        if (loadButton != null)
        {
            loadButton.onClick.AddListener(LoadPoseFiles);
        }
    }

    public void LoadPoseFiles()
    {
        poseFiles.Clear();
        if (Directory.Exists(FolderPath))
        {
            foreach (string path in Directory.GetFiles(FolderPath, "*.json"))
            {
                try
                {
                    PoseWrapper pose = JsonUtility.FromJson<PoseWrapper>(File.ReadAllText(path));
                    if (IKPoseRecorder.TryValidatePose(pose, out _))
                    {
                        poseFiles.Add(Path.GetFileName(path));
                    }
                }
                catch (Exception)
                {
                    // Malformed files are deliberately omitted.
                }
            }
        }

        poseFiles.Sort(StringComparer.OrdinalIgnoreCase);
        RebuildLegacyUi();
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

        foreach (string fileName in poseFiles)
        {
            GameObject instance = Instantiate(entryPrefab, entryContainer);
            PoseEntryUI entry = instance.GetComponent<PoseEntryUI>();
            if (entry == null)
            {
                continue;
            }

            string fullPath = Path.Combine(FolderPath, fileName);
            entry.Setup(fileName, fullPath, _ =>
            {
                if (posePlayer == null)
                {
                    return;
                }
                posePlayer.poseFileName = fileName;
                posePlayer.LoadPose();
            });
        }
    }
}
