// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhysicalGearPublic.Runtime;
using SalieriAI.Body.Servo.Bridge;
using SalieriAI.Runtime;
using UnityEngine;

namespace PhysicalGearPublic.PoseSystem
{
    /// <summary>
    /// Dependency-free public UI for the retained AibouMaker2 pose workflow.
    /// It operates on the six VRM-side IK targets, never on servo/PWM values.
    /// </summary>
    public sealed class PhysicalGearPublicPosePanel : MonoBehaviour
    {
        [SerializeField] private IKPoseRecorder recorder;
        [SerializeField] private IKPosePlayer player;
        [SerializeField] private PoseSequenceBuilder sequenceBuilder;
        [SerializeField] private PoseSequencePlayer sequencePlayer;
        [SerializeField] private PhysicalGearPublicTargetVisibility targetVisibility;
        [SerializeField] private SimpleCameraOrbit cameraOrbit;

        [SerializeField] private bool expanded = true;
        [SerializeField] private float panelWidth =
            PhysicalGearPublicPanelLayout.PreferredPanelWidth;

        private Vector2 poseListScroll;
        private Vector2 motionPoseListScroll;
        private Vector2 motionListScroll;
        private Vector2 motionFramesScroll;
        private Vector2 fallbackScroll;
        private string status = "Ready";
        private string poseName = string.Empty;
        private string motionName = string.Empty;
        private string durationText = "1.0";
        private bool sequenceLoop;
        private int selectedPose = -1;
        private int selectedMotion = -1;
        private bool showMotions;
        private bool showSavedMotions = true;
        private string pendingDeleteFile = string.Empty;
        private bool pendingDeleteIsMotion;
        private readonly HashSet<string> poseDeleteSelection =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> motionDeleteSelection =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public struct DeleteSelectionSummary
        {
            public int Total;
            public int Deletable;
            public int Protected;
            public int Invalid;
            public string ReasonSummary;

            public int Blocked => Protected + Invalid;
        }

        public bool HasPendingDelete =>
            !string.IsNullOrEmpty(pendingDeleteFile) ||
            CurrentDeleteSelectionCount > 0;

        public bool CanConfirmPendingDelete =>
            !string.IsNullOrEmpty(pendingDeleteFile)
                ? IsPendingDeleteAvailable()
                : GetCurrentDeleteSelectionSummary().Deletable > 0;

        public string PendingDeleteDisplayName =>
            !string.IsNullOrEmpty(pendingDeleteFile)
                ? PhysicalGearPublicSavedDataUtility.GetDisplayName(
                    pendingDeleteFile)
                : CurrentDeleteSelectionCount + "件";

        public int SelectedPoseDeleteCount => poseDeleteSelection.Count;
        public int SelectedMotionDeleteCount => motionDeleteSelection.Count;

        private int CurrentDeleteSelectionCount => showMotions
            ? motionDeleteSelection.Count
            : poseDeleteSelection.Count;

        private void Start()
        {
            Refresh();
        }

        private void OnGUI()
        {
            bool contentVisible =
                PhysicalGearPublicPanelLayout.IsContentVisible(
                    PhysicalGearPublicPanelSide.Pose,
                    expanded
                );
            float width = PhysicalGearPublicPanelLayout.ResolveAreaWidth(
                contentVisible,
                panelWidth
            );
            float x = PhysicalGearPublicPanelLayout.ResolveX(
                PhysicalGearPublicPanelSide.Pose,
                width
            );
            PhysicalGearPublicPanelLayout.VerticalLayout layout =
                PhysicalGearPublicPanelLayout.ResolvePoseVerticalLayoutAt(
                    Screen.height
                );
            float height = contentVisible ? layout.PanelHeight : 44f;
            Rect panelRect = new Rect(
                x,
                PhysicalGearPublicPanelLayout.EdgeMargin,
                width,
                height
            );

            if (!contentVisible)
            {
                GUILayout.BeginArea(panelRect, GUI.skin.box);
                DrawPanelToggle(false);
                GUILayout.EndArea();
                return;
            }

            GUI.Box(panelRect, GUIContent.none);
            if (layout.ScrollFallback)
            {
                GUILayout.BeginArea(panelRect);
                DrawPanelToggle(true);
                fallbackScroll = GUILayout.BeginScrollView(fallbackScroll);
                DrawCommonHeader(true);
                DrawLibraryTabs();
                if (showMotions)
                {
                    DrawMotionWorkspace(520f);
                }
                else
                {
                    DrawPoseLibrary(420f);
                }
                DrawDeleteConfirmation();
                GUILayout.Label(status);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }

            const float inset = 8f;
            Rect headerRect = new Rect(
                panelRect.x + inset,
                panelRect.y + inset,
                panelRect.width - inset * 2f,
                layout.HeaderHeight - inset
            );
            Rect bodyRect = new Rect(
                panelRect.x + inset,
                panelRect.y + layout.HeaderHeight,
                panelRect.width - inset * 2f,
                layout.BodyHeight
            );
            Rect footerRect = new Rect(
                panelRect.x + inset,
                panelRect.y + layout.HeaderHeight + layout.BodyHeight,
                panelRect.width - inset * 2f,
                layout.FooterHeight - inset
            );

            GUILayout.BeginArea(headerRect);
            DrawPanelToggle(true);
            DrawCommonHeader(layout.Compact);
            DrawLibraryTabs();
            GUILayout.EndArea();

            GUILayout.BeginArea(bodyRect);
            if (showMotions)
            {
                DrawMotionWorkspace(layout.BodyHeight);
            }
            else
            {
                DrawPoseLibrary(layout.BodyHeight);
            }
            GUILayout.EndArea();

            GUILayout.BeginArea(footerRect);
            DrawDeleteConfirmation();
            GUILayout.Space(4f);
            GUILayout.Label(status, GUILayout.Height(34f));
            GUILayout.EndArea();
        }

        private void DrawPanelToggle(bool contentVisible)
        {
            if (!GUILayout.Button(
                    (contentVisible ? "▼ " : "▶ ") + "Pose Control",
                    GUILayout.Height(28f)))
            {
                return;
            }

            if (contentVisible)
            {
                expanded = false;
            }
            else
            {
                expanded = true;
                PhysicalGearPublicPanelLayout.Activate(
                    PhysicalGearPublicPanelSide.Pose
                );
            }
        }

        private void DrawCommonHeader(bool compact)
        {
            GUILayout.Label("Physical Gear Public - VRM Pose");
            GUILayout.Label(GetSafetyStatus());
            if (!compact)
            {
                GUILayout.Label("Format: legacy six IK targets (VRM side)");
            }

            GUILayout.BeginHorizontal();
            bool currentVisibility = targetVisibility == null || targetVisibility.Visible;
            bool requestedVisibility = GUILayout.Toggle(currentVisibility, "Show IK Targets");
            if (targetVisibility != null && requestedVisibility != currentVisibility)
            {
                targetVisibility.SetVisible(requestedVisibility);
            }
            if (GUILayout.Button("Reset Camera", GUILayout.Width(110f)))
            {
                cameraOrbit?.ResetCameraPosition();
            }
            GUILayout.EndHorizontal();
            if (!compact)
            {
                GUILayout.Label("Active targets: Face=Yellow  RH=Red  LH=Blue");
                GUILayout.Label("Drag: Left | Orbit: Right | Pan: Middle | Zoom: Wheel");
            }
        }

        private void DrawLibraryTabs()
        {
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal(GUILayout.Height(32f));
            bool poseTab = GUILayout.Toggle(
                !showMotions,
                "ポーズ",
                "Button",
                GUILayout.Height(30f)
            );
            bool motionTab = GUILayout.Toggle(
                showMotions,
                "モーション",
                "Button",
                GUILayout.Height(30f)
            );
            if (poseTab && showMotions)
            {
                SelectLibrary(false);
            }
            else if (motionTab && !showMotions)
            {
                SelectLibrary(true);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawPoseLibrary(float availableHeight)
        {
            float poseListHeight = Mathf.Max(100f, availableHeight - 178f);

            GUILayout.Label("Pose Name");
            poseName = GUILayout.TextField(
                poseName,
                GUILayout.Height(26f)
            );
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Record"))
            {
                if (recorder == null)
                {
                    status = "Recorder reference is missing.";
                }
                else
                {
                    status = recorder.TryRecordCurrentPose(out string error)
                        ? "Pose captured."
                        : error;
                }
            }
            if (GUILayout.Button("Save Pose"))
            {
                if (recorder == null)
                {
                    status = "Recorder reference is missing.";
                }
                else
                {
                    status = recorder.TrySaveRecordedPose(
                            poseName,
                            out string path,
                            out string error)
                        ? "Saved: " + Path.GetFileName(path)
                        : error;
                }
                Refresh();
            }
            if (GUILayout.Button("Refresh"))
            {
                Refresh();
            }
            GUILayout.EndHorizontal();

            IReadOnlyList<string> files = sequenceBuilder != null
                ? sequenceBuilder.AvailablePoseFiles
                : Array.Empty<string>();
            GUILayout.Label(
                "Selected Pose: " +
                (TryGetSelectedPose(out string selected)
                    ? PhysicalGearPublicSavedDataUtility.GetDisplayName(selected)
                    : "—")
            );
            DrawDeleteSelectionToolbar(files, isMotion: false);
            poseListScroll =
                PhysicalGearPublicPanelLayout.BeginListScrollView(
                poseListScroll,
                poseListHeight
            );
            for (int index = 0; index < files.Count; index++)
            {
                string file = files[index];
                GUILayout.BeginHorizontal(GUI.skin.box);
                bool deleteSelected = poseDeleteSelection.Contains(file);
                bool requestedDelete = GUILayout.Toggle(
                    deleteSelected,
                    GUIContent.none,
                    GUILayout.Width(24f)
                );
                if (requestedDelete != deleteSelected)
                {
                    SetDeleteSelected(
                        file,
                        isMotion: false,
                        requestedDelete,
                        out status
                    );
                }
                if (GUILayout.Toggle(
                        selectedPose == index,
                        PhysicalGearPublicSavedDataUtility.GetDisplayName(file),
                        "Button"))
                {
                    selectedPose = index;
                }
                if (GUILayout.Button("再生", GUILayout.Width(58f)))
                {
                    selectedPose = index;
                    PlayPose(file);
                }
                if (GUILayout.Button("削除", GUILayout.Width(52f)))
                {
                    selectedPose = index;
                    BeginDeletePose(file, out status);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("選択Poseを再生") &&
                TryGetSelectedPose(out string selectedPoseFile))
            {
                PlayPose(selectedPoseFile);
            }
            if (GUILayout.Button("Stop Pose"))
            {
                player?.StopPlayback();
                status = "Pose stopped; current VRM targets held.";
            }
            GUILayout.EndHorizontal();
        }

        private void DrawMotionWorkspace(float availableHeight)
        {
            float fixedHeight = showSavedMotions ? 220f : 165f;
            float variableHeight = Mathf.Max(
                90f,
                availableHeight - fixedHeight
            );
            float sourcePoseListHeight;
            float frameListHeight;
            float savedMotionListHeight;
            if (showSavedMotions)
            {
                sourcePoseListHeight = Mathf.Max(32f, variableHeight * 0.40f);
                frameListHeight = Mathf.Max(28f, variableHeight * 0.30f);
                savedMotionListHeight = Mathf.Max(
                    26f,
                    variableHeight - sourcePoseListHeight - frameListHeight
                );
            }
            else
            {
                sourcePoseListHeight = Mathf.Max(55f, variableHeight * 0.55f);
                frameListHeight = Mathf.Max(
                    47f,
                    variableHeight - sourcePoseListHeight
                );
                savedMotionListHeight = 0f;
            }

            GUILayout.Label("Motion Name");
            motionName = GUILayout.TextField(
                motionName,
                GUILayout.Height(26f)
            );
            GUILayout.Space(4f);

            IReadOnlyList<string> poseFiles = sequenceBuilder != null
                ? sequenceBuilder.AvailablePoseFiles
                : Array.Empty<string>();
            GUILayout.Label(
                "構成Pose: " +
                (TryGetSelectedPose(out string selectedPoseFile)
                    ? PhysicalGearPublicSavedDataUtility.GetDisplayName(
                        selectedPoseFile)
                    : "—")
            );
            motionPoseListScroll =
                PhysicalGearPublicPanelLayout.BeginListScrollView(
                motionPoseListScroll,
                sourcePoseListHeight
            );
            for (int index = 0; index < poseFiles.Count; index++)
            {
                string file = poseFiles[index];
                if (GUILayout.Toggle(
                        selectedPose == index,
                        PhysicalGearPublicSavedDataUtility.GetDisplayName(file),
                        "Button"))
                {
                    selectedPose = index;
                }
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Seconds", GUILayout.Width(64f));
            durationText = GUILayout.TextField(durationText);
            if (GUILayout.Button("Add Selected") &&
                TryGetSelectedPose(out string selectedForMotion))
            {
                float duration = float.TryParse(durationText, out float parsed) ? parsed : 1f;
                if (sequenceBuilder == null)
                {
                    status = "Sequence builder reference is missing.";
                }
                else
                {
                    status = sequenceBuilder.AddPose(
                            selectedForMotion,
                            duration,
                            out string error)
                        ? "Pose added to sequence."
                        : error;
                }
            }
            GUILayout.EndHorizontal();

            IReadOnlyList<PoseFrame> frames = sequenceBuilder != null
                ? sequenceBuilder.Frames
                : Array.Empty<PoseFrame>();
            GUILayout.Label("Motion Frames: " + frames.Count);
            motionFramesScroll =
                PhysicalGearPublicPanelLayout.BeginListScrollView(
                motionFramesScroll,
                frameListHeight
            );
            for (int index = 0; index < frames.Count; index++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((index + 1) + ". " + frames[index].poseFile + " / " + frames[index].duration.ToString("0.00") + "s");
                if (GUILayout.Button("Up", GUILayout.Width(42f))) sequenceBuilder.MoveFrame(index, -1);
                if (GUILayout.Button("Down", GUILayout.Width(48f))) sequenceBuilder.MoveFrame(index, 1);
                if (GUILayout.Button("X", GUILayout.Width(28f))) sequenceBuilder.RemoveFrame(index);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            sequenceLoop = GUILayout.Toggle(
                sequenceLoop,
                "Loop",
                GUILayout.Width(58f)
            );
            if (GUILayout.Button("Save Motion"))
            {
                if (sequenceBuilder == null)
                {
                    status = "Sequence builder reference is missing.";
                }
                else
                {
                    status = sequenceBuilder.TrySaveSequenceNamed(
                            motionName,
                            sequenceLoop,
                            out string path,
                            out string error)
                        ? "Saved: " + Path.GetFileName(path)
                        : error;
                }
                Refresh();
            }
            if (GUILayout.Button("Clear Frames"))
            {
                sequenceBuilder?.ClearFrames();
                status = "Motion frames cleared.";
            }
            GUILayout.EndHorizontal();

            IReadOnlyList<string> motionFiles = sequenceBuilder != null
                ? sequenceBuilder.AvailableSequenceFiles
                : Array.Empty<string>();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    showSavedMotions
                        ? "▼ 保存済みMotion"
                        : "▶ 保存済みMotion"))
            {
                showSavedMotions = !showSavedMotions;
            }
            GUILayout.Label(
                (TryGetSelectedMotion(out string selected)
                    ? PhysicalGearPublicSavedDataUtility.GetDisplayName(selected)
                    : "—")
            );
            GUILayout.EndHorizontal();
            if (showSavedMotions)
            {
                DrawDeleteSelectionToolbar(motionFiles, isMotion: true);
                motionListScroll =
                    PhysicalGearPublicPanelLayout.BeginListScrollView(
                    motionListScroll,
                    savedMotionListHeight
                );
                for (int index = 0; index < motionFiles.Count; index++)
                {
                    string file = motionFiles[index];
                    GUILayout.BeginHorizontal(GUI.skin.box);
                    bool deleteSelected =
                        motionDeleteSelection.Contains(file);
                    bool requestedDelete = GUILayout.Toggle(
                        deleteSelected,
                        GUIContent.none,
                        GUILayout.Width(24f)
                    );
                    if (requestedDelete != deleteSelected)
                    {
                        SetDeleteSelected(
                            file,
                            isMotion: true,
                            requestedDelete,
                            out status
                        );
                    }
                    if (GUILayout.Toggle(
                            selectedMotion == index,
                            PhysicalGearPublicSavedDataUtility.GetDisplayName(file),
                            "Button"))
                    {
                        selectedMotion = index;
                    }
                    if (GUILayout.Button("再生", GUILayout.Width(58f)))
                    {
                        selectedMotion = index;
                        PlayMotion(file);
                    }
                    if (GUILayout.Button("削除", GUILayout.Width(52f)))
                    {
                        selectedMotion = index;
                        BeginDeleteMotion(file, out status);
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("選択Motionを再生") &&
                    TryGetSelectedMotion(out string selectedMotionFile))
                {
                    PlayMotion(selectedMotionFile);
                }
                if (GUILayout.Button("Stop Motion"))
                {
                    sequencePlayer?.Stop();
                    status = "Motion stopped; current VRM targets held.";
                }
                if (GUILayout.Button("Refresh"))
                {
                    Refresh();
                }
                GUILayout.EndHorizontal();
            }
        }

        private void DrawDeleteSelectionToolbar(
            IReadOnlyList<string> files,
            bool isMotion)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("すべて選択"))
            {
                SelectAllDeleteCandidates(isMotion);
                status = "削除候補を全件選択しました。";
            }
            if (GUILayout.Button("選択解除"))
            {
                ClearDeleteSelection(isMotion);
                status = "削除候補の選択を解除しました。";
            }
            int count = isMotion
                ? motionDeleteSelection.Count
                : poseDeleteSelection.Count;
            GUILayout.Label(
                "選択中: " + count + "件",
                GUILayout.Width(92f)
            );
            GUILayout.EndHorizontal();
        }

        private void DrawDeleteConfirmation()
        {
            bool hasSingle = !string.IsNullOrEmpty(pendingDeleteFile);
            DeleteSelectionSummary summary = hasSingle
                ? default
                : GetCurrentDeleteSelectionSummary();
            GUILayout.Space(8f);
            GUILayout.BeginVertical(GUI.skin.box);
            if (hasSingle)
            {
                GUILayout.Label(
                    "削除対象: " + PendingDeleteDisplayName +
                    (pendingDeleteIsMotion ? " (Motion)" : " (Pose)")
                );
            }
            else if (summary.Total > 0)
            {
                GUILayout.Label(
                    "一括削除: 選択 " + summary.Total +
                    "件 / 削除可能 " + summary.Deletable +
                    "件 / 削除不可 " + summary.Blocked + "件"
                );
                GUILayout.Label(
                    summary.Blocked > 0
                        ? "保護・無効理由: " + summary.ReasonSummary
                        : "選択項目はすべて削除可能です。",
                    GUILayout.Height(22f)
                );
            }
            else
            {
                GUILayout.Label("削除対象: —");
            }
            GUILayout.BeginHorizontal();
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && CanConfirmPendingDelete;
            string confirmLabel = !hasSingle && summary.Total > 0
                ? "選択した" + summary.Total + "件を削除"
                : "削除を確定";
            if (GUILayout.Button(confirmLabel))
            {
                ConfirmPendingDelete(out status);
            }
            GUI.enabled = previousEnabled && HasPendingDelete;
            if (GUILayout.Button("キャンセル"))
            {
                CancelPendingDelete();
                status = "Delete cancelled.";
            }
            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void Refresh()
        {
            string previousPose = TryGetSelectedPose(out string pose)
                ? pose
                : string.Empty;
            string previousMotion = TryGetSelectedMotion(out string motion)
                ? motion
                : string.Empty;
            sequenceBuilder?.LoadPoseFiles();
            sequenceBuilder?.LoadSequenceFiles();
            selectedPose = FindIndex(
                sequenceBuilder?.AvailablePoseFiles,
                previousPose
            );
            selectedMotion = FindIndex(
                sequenceBuilder?.AvailableSequenceFiles,
                previousMotion
            );
            ClearSinglePendingDelete();
            PruneDeleteSelections();
        }

        public bool BeginDeletePose(string fileName, out string message)
        {
            return BeginDelete(fileName, isMotion: false, out message);
        }

        public bool BeginDeleteMotion(string fileName, out string message)
        {
            return BeginDelete(fileName, isMotion: true, out message);
        }

        public void CancelPendingDelete()
        {
            ClearSinglePendingDelete();
            ClearDeleteSelection(showMotions);
        }

        public void SelectLibrary(bool motions)
        {
            if (showMotions == motions)
            {
                return;
            }

            showMotions = motions;
            ClearSinglePendingDelete();
        }

        public bool ConfirmPendingDelete(out string message)
        {
            if (sequenceBuilder == null)
            {
                message = "削除対象が選択されていません。";
                return false;
            }
            if (string.IsNullOrEmpty(pendingDeleteFile))
            {
                return ConfirmBatchDelete(out message);
            }
            if (!IsPendingDeleteAvailable())
            {
                ClearSinglePendingDelete();
                message = "削除対象が一覧に存在しないため削除できません。";
                return false;
            }

            string file = pendingDeleteFile;
            bool motion = pendingDeleteIsMotion;
            bool deleted;
            if (motion)
            {
                if (sequencePlayer != null && sequencePlayer.IsPlaying &&
                    string.Equals(
                        sequencePlayer.animationDataFile,
                        file,
                        StringComparison.OrdinalIgnoreCase))
                {
                    sequencePlayer.Stop();
                }
                deleted = sequenceBuilder.TryDeleteMotionFile(
                    file,
                    out message
                );
            }
            else
            {
                if (player != null && player.IsPlaying &&
                    string.Equals(
                        player.poseFileName,
                        file,
                        StringComparison.OrdinalIgnoreCase))
                {
                    player.StopPlayback();
                }
                deleted = sequenceBuilder.TryDeletePoseFile(
                    file,
                    out message
                );
            }

            if (deleted)
            {
                message = "Deleted: " +
                    PhysicalGearPublicSavedDataUtility.GetDisplayName(file);
                Refresh();
            }
            else
            {
                ClearSinglePendingDelete();
            }
            return deleted;
        }

        private bool BeginDelete(
            string fileName,
            bool isMotion,
            out string message)
        {
            message = "保存管理コンポーネントが見つかりません。";
            string managedFolder = isMotion
                ? sequenceBuilder?.SequenceFolderPath
                : sequenceBuilder?.PoseFolderPath;
            if (sequenceBuilder == null ||
                !PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                    managedFolder,
                    fileName,
                    requireExisting: true,
                    out _,
                    out message))
            {
                return false;
            }

            ClearDeleteSelection(isMotion);
            pendingDeleteFile = Path.GetFileName(fileName);
            pendingDeleteIsMotion = isMotion;
            message = "Confirm delete: " + PendingDeleteDisplayName;
            return true;
        }

        private void PlayPose(string fileName)
        {
            if (player == null)
            {
                status = "Player reference is missing.";
                return;
            }
            sequencePlayer?.Stop();
            player.poseFileName = Path.GetFileName(fileName);
            player.LoadPose();
            status = string.IsNullOrEmpty(player.LastError)
                ? "Playing pose: " +
                  PhysicalGearPublicSavedDataUtility.GetDisplayName(fileName)
                : player.LastError;
        }

        private void PlayMotion(string fileName)
        {
            if (sequencePlayer == null)
            {
                status = "Sequence player reference is missing.";
                return;
            }
            player?.StopPlayback();
            status = sequencePlayer.Play(Path.GetFileName(fileName))
                ? "Playing motion: " +
                  PhysicalGearPublicSavedDataUtility.GetDisplayName(fileName)
                : sequencePlayer.LastError;
        }

        private bool TryGetSelectedPose(out string file)
        {
            IReadOnlyList<string> files = sequenceBuilder?.AvailablePoseFiles;
            if (files != null && selectedPose >= 0 && selectedPose < files.Count)
            {
                file = files[selectedPose];
                return true;
            }
            file = string.Empty;
            return false;
        }

        private bool TryGetSelectedMotion(out string file)
        {
            IReadOnlyList<string> files = sequenceBuilder?.AvailableSequenceFiles;
            if (files != null && selectedMotion >= 0 && selectedMotion < files.Count)
            {
                file = files[selectedMotion];
                return true;
            }
            file = string.Empty;
            return false;
        }

        private static int FindIndex(
            IReadOnlyList<string> files,
            string previous)
        {
            if (files == null || files.Count == 0)
            {
                return -1;
            }
            if (!string.IsNullOrEmpty(previous))
            {
                for (int index = 0; index < files.Count; index++)
                {
                    if (string.Equals(
                            files[index],
                            previous,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return index;
                    }
                }
            }
            return 0;
        }

        public bool SetDeleteSelected(
            string fileName,
            bool isMotion,
            bool selected,
            out string message)
        {
            message = string.Empty;
            HashSet<string> selection = isMotion
                ? motionDeleteSelection
                : poseDeleteSelection;
            string safeFile = Path.GetFileName(fileName ?? string.Empty);
            if (!selected)
            {
                selection.Remove(safeFile);
                ClearSinglePendingDelete();
                message = "削除候補から解除しました。";
                return true;
            }

            IReadOnlyList<string> files = isMotion
                ? sequenceBuilder?.AvailableSequenceFiles
                : sequenceBuilder?.AvailablePoseFiles;
            string managedFolder = isMotion
                ? sequenceBuilder?.SequenceFolderPath
                : sequenceBuilder?.PoseFolderPath;
            if (sequenceBuilder == null || files == null ||
                !files.Any(file => string.Equals(
                    file,
                    safeFile,
                    StringComparison.OrdinalIgnoreCase)) ||
                !PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                    managedFolder,
                    safeFile,
                    requireExisting: true,
                    out _,
                    out message))
            {
                return false;
            }

            ClearSinglePendingDelete();
            selection.Add(safeFile);
            message = "削除候補に追加しました。";
            return true;
        }

        public int SelectAllDeleteCandidates(bool motions)
        {
            HashSet<string> selection = motions
                ? motionDeleteSelection
                : poseDeleteSelection;
            IReadOnlyList<string> files = motions
                ? sequenceBuilder?.AvailableSequenceFiles
                : sequenceBuilder?.AvailablePoseFiles;
            selection.Clear();
            ClearSinglePendingDelete();
            if (files != null)
            {
                foreach (string file in files)
                {
                    selection.Add(Path.GetFileName(file));
                }
            }
            return selection.Count;
        }

        public void ClearDeleteSelection(bool motions)
        {
            if (motions)
            {
                motionDeleteSelection.Clear();
            }
            else
            {
                poseDeleteSelection.Clear();
            }
            ClearSinglePendingDelete();
        }

        public DeleteSelectionSummary GetDeleteSelectionSummary(bool motions)
        {
            DeleteSelectionSummary summary = new DeleteSelectionSummary();
            if (sequenceBuilder == null)
            {
                return summary;
            }

            HashSet<string> selection = motions
                ? motionDeleteSelection
                : poseDeleteSelection;
            IReadOnlyList<string> files = motions
                ? sequenceBuilder.AvailableSequenceFiles
                : sequenceBuilder.AvailablePoseFiles;
            string managedFolder = motions
                ? sequenceBuilder.SequenceFolderPath
                : sequenceBuilder.PoseFolderPath;
            List<string> reasons = new List<string>();
            summary.Total = selection.Count;

            foreach (string selectedFile in selection)
            {
                string display =
                    PhysicalGearPublicSavedDataUtility.GetDisplayName(
                        selectedFile);
                bool listed = files != null && files.Any(file =>
                    string.Equals(
                        file,
                        selectedFile,
                        StringComparison.OrdinalIgnoreCase));
                string pathError = "一覧に存在しません";
                bool validPath = listed &&
                    PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                        managedFolder,
                        selectedFile,
                        requireExisting: true,
                        out _,
                        out pathError);
                if (!validPath)
                {
                    summary.Invalid++;
                    reasons.Add(display + ": " + pathError);
                    continue;
                }

                if (!motions)
                {
                    if (!sequenceBuilder.TryFindMotionReferences(
                            selectedFile,
                            out List<string> references,
                            out string referenceError))
                    {
                        summary.Invalid++;
                        reasons.Add(display + ": " + referenceError);
                        continue;
                    }
                    if (references.Count > 0)
                    {
                        summary.Protected++;
                        reasons.Add(
                            display + ": Motion参照 " +
                            string.Join(", ", references)
                        );
                        continue;
                    }
                }

                summary.Deletable++;
            }

            summary.ReasonSummary = reasons.Count == 0
                ? string.Empty
                : string.Join(" / ", reasons.Take(2)) +
                  (reasons.Count > 2
                      ? " / 他" + (reasons.Count - 2) + "件"
                      : string.Empty);
            return summary;
        }

        private DeleteSelectionSummary GetCurrentDeleteSelectionSummary()
        {
            return GetDeleteSelectionSummary(showMotions);
        }

        private bool ConfirmBatchDelete(out string message)
        {
            bool motions = showMotions;
            HashSet<string> selection = motions
                ? motionDeleteSelection
                : poseDeleteSelection;
            DeleteSelectionSummary preview =
                GetDeleteSelectionSummary(motions);
            if (preview.Total == 0 || preview.Deletable == 0)
            {
                message = preview.Total == 0
                    ? "削除対象が選択されていません。"
                    : "選択項目に削除可能なデータがありません。";
                return false;
            }

            string[] targets = selection.ToArray();
            int deleted = 0;
            int protectedSkipped = 0;
            int failed = 0;
            foreach (string file in targets)
            {
                if (motions)
                {
                    if (sequencePlayer != null && sequencePlayer.IsPlaying &&
                        string.Equals(
                            sequencePlayer.animationDataFile,
                            file,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        sequencePlayer.Stop();
                    }
                    if (sequenceBuilder.TryDeleteMotionFile(
                            file,
                            out _))
                    {
                        deleted++;
                    }
                    else
                    {
                        failed++;
                    }
                    continue;
                }

                if (player != null && player.IsPlaying &&
                    string.Equals(
                        player.poseFileName,
                        file,
                        StringComparison.OrdinalIgnoreCase))
                {
                    player.StopPlayback();
                }
                if (sequenceBuilder.TryDeletePoseFile(
                        file,
                        out string deleteError))
                {
                    deleted++;
                }
                else if (!string.IsNullOrEmpty(deleteError) &&
                         deleteError.Contains("参照"))
                {
                    protectedSkipped++;
                }
                else
                {
                    failed++;
                }
            }

            selection.Clear();
            ClearSinglePendingDelete();
            Refresh();
            message = "削除 " + deleted +
                "件、保護によりスキップ " + protectedSkipped +
                "件、失敗 " + failed + "件";
            return deleted > 0 && failed == 0;
        }

        private void PruneDeleteSelections()
        {
            PruneDeleteSelection(
                poseDeleteSelection,
                sequenceBuilder?.AvailablePoseFiles
            );
            PruneDeleteSelection(
                motionDeleteSelection,
                sequenceBuilder?.AvailableSequenceFiles
            );
        }

        private static void PruneDeleteSelection(
            HashSet<string> selection,
            IReadOnlyList<string> files)
        {
            if (files == null)
            {
                selection.Clear();
                return;
            }
            selection.RemoveWhere(selected => !files.Any(file =>
                string.Equals(
                    file,
                    selected,
                    StringComparison.OrdinalIgnoreCase)));
        }

        private void ClearSinglePendingDelete()
        {
            pendingDeleteFile = string.Empty;
            pendingDeleteIsMotion = false;
        }

        private bool IsPendingDeleteAvailable()
        {
            if (!HasPendingDelete || sequenceBuilder == null)
            {
                return false;
            }

            IReadOnlyList<string> files = pendingDeleteIsMotion
                ? sequenceBuilder.AvailableSequenceFiles
                : sequenceBuilder.AvailablePoseFiles;
            if (files == null || !files.Any(file => string.Equals(
                    file,
                    pendingDeleteFile,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            string managedFolder = pendingDeleteIsMotion
                ? sequenceBuilder.SequenceFolderPath
                : sequenceBuilder.PoseFolderPath;
            return PhysicalGearPublicSavedDataUtility.TryValidateManagedJsonPath(
                managedFolder,
                pendingDeleteFile,
                requireExisting: true,
                out _,
                out _
            );
        }

        private static string GetSafetyStatus()
        {
            RuntimeConnectionSettings settings = FindObjectOfType<RuntimeConnectionSettings>(true);
            BodyJointServoBridge[] bridges = FindObjectsOfType<BodyJointServoBridge>(true);
            bool safe = settings != null && !settings.useServo &&
                        Array.TrueForAll(bridges, bridge => !bridge.IsOutputArmed) &&
                        Array.TrueForAll(
                            FindObjectsOfType<PhysicalGearPublicNeckJointBridge>(true),
                            neck => !neck.enabled && !neck.OutputEnabled);
            return safe ? "Servo output: DISABLED" : "WARNING: servo output gate is not safe";
        }
    }
}
