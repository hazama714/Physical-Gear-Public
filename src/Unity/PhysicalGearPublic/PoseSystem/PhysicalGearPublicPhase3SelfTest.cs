// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhysicalGearPublic.Runtime;
using SalieriAI.Body.Command;
using SalieriAI.Body.IK;
using SalieriAI.Body.Joint;
using SalieriAI.Body.Servo.Bridge;
using SalieriAI.Body.Servo.Safety;
using SalieriAI.Expression.Motion;
using SalieriAI.Runtime;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PhysicalGearPublic.PoseSystem
{
    public sealed class PhysicalGearPublicPhase3SelfTest : MonoBehaviour
    {
        public const string SessionKey = "PhysicalGearPublic.Phase3.RunValidation";

        [SerializeField] private IKPoseRecorder recorder;
        [SerializeField] private IKPosePlayer player;
        [SerializeField] private PoseSequenceBuilder sequenceBuilder;
        [SerializeField] private PoseSequencePlayer sequencePlayer;

        private bool animatorArmMotionObserved;

#if UNITY_EDITOR
        private IEnumerator Start()
        {
            if (!SessionState.GetBool(SessionKey, false))
            {
                yield break;
            }

            SessionState.SetBool(SessionKey, false);
            // Allow Animator IK and RobotNeckIKSolver to establish their neutral
            // pose before the validation targets are changed.
            yield return null;
            yield return null;
            IEnumerator validation = RunValidationBody();
            Exception failure = null;
            while (true)
            {
                bool hasNext;
                object current = null;
                try
                {
                    hasNext = validation.MoveNext();
                    if (hasNext)
                    {
                        current = validation.Current;
                    }
                }
                catch (Exception exception)
                {
                    failure = exception;
                    break;
                }

                if (!hasNext)
                {
                    break;
                }

                yield return current;
            }

            string result;
            if (failure == null)
            {
                result =
                    "PHYSICAL_GEAR_PUBLIC_PHASE3: PASS\n" +
                    "Pose format: legacy six VRM-side IK targets\n" +
                    "Record/save/load/interpolate: PASS\n" +
                    "Two-pose sequence: PASS\n" +
                    "Named Japanese Pose/Motion save and reload: PASS\n" +
                    "Duplicate/invalid name rejection: PASS\n" +
                    "Delete confirmation/cancel/reference protection: PASS\n" +
                    "Legacy numbered pose compatibility: PASS\n" +
                    "Stop hold: PASS\n" +
                    "New VRM right/left arm IK: PASS\n" +
                    "New VRM face target: PASS\n" +
                    "Vbody_03 arm/neck retarget: PASS\n" +
                    "Mirrored arm pole/continuous solve: PASS\n" +
                    (animatorArmMotionObserved
                        ? "Animator motion -> VBody arm retarget: PASS\n"
                        : "Animator motion -> VBody dynamic arm retarget: " +
                          "NOT EXERCISED (StandingIdle arms are static)\n") +
                    "Target IK / Animator motion explicit source gate: PASS\n" +
                    "Servo Monitor updates after Pose playback: PASS\n" +
                    "Camera initial/reset front view: PASS\n" +
                    "VRM camera target horizontal centering: PASS\n" +
                    "Target visibility preserves pose references: PASS\n" +
                    "Mouse drag/camera input: HUMAN VALIDATION REQUIRED\n" +
                    "Servo/serial output: DISABLED\n";
            }
            else
            {
                result = "PHYSICAL_GEAR_PUBLIC_PHASE3: FAIL\nError: " + failure + "\n";
                Debug.LogException(failure, this);
            }

            Directory.CreateDirectory("Assets/Documentation");
            File.WriteAllText("Assets/Documentation/PHASE3_VALIDATION.txt", result);
            AssetDatabase.Refresh();
            Debug.Log(result);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(failure == null ? 0 : 2);
            }
            else
            {
                EditorApplication.isPlaying = false;
            }
        }

        private IEnumerator RunValidationBody()
        {
            Require(recorder != null && player != null && sequenceBuilder != null && sequencePlayer != null,
                "Pose system references are incomplete.");

            Dictionary<string, Transform> targets = ResolveTargets();
            GameObject avatarRoot = GameObject.Find("Physical Gear Test VRM");
            Require(avatarRoot != null && avatarRoot.activeInHierarchy, "New VRM is not active.");
            Animator animator = avatarRoot.GetComponentInChildren<Animator>(true);
            Require(animator != null && animator.avatar != null && animator.avatar.isHuman,
                "New VRM Humanoid Animator is unavailable.");
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Require(rightHand != null && leftHand != null && head != null,
                "New VRM arm/head bones are incomplete.");

            VRMArmTargetIKController armTargetController =
                animator.GetComponent<VRMArmTargetIKController>();
            PhysicalGearPublicVrmHeadTargetController headTargetController =
                animator.GetComponent<PhysicalGearPublicVrmHeadTargetController>();
            Require(
                armTargetController != null && headTargetController != null,
                "VRM target control components are incomplete."
            );

            GameObject vbody = GameObject.Find("Vbody_03");
            Require(vbody != null && vbody.activeInHierarchy,
                "Vbody_03 is not active.");
            Transform vbodyRightHand = vbody
                .GetComponentsInChildren<Transform>(true)
                .Single(item => item.name == "R_Hand");
            Transform vbodyLeftHand = vbody
                .GetComponentsInChildren<Transform>(true)
                .Single(item => item.name == "L_Hand");
            BodyJointConstraint neckYaw =
                FindObjectsOfType<BodyJointConstraint>(true)
                .Single(item => item.JointId == "upperbody.neck.yaw");
            BodyJointConstraint neckPitch =
                FindObjectsOfType<BodyJointConstraint>(true)
                .Single(item => item.JointId == "upperbody.neck.pitch");
            RobotArmIKSolver[] armSolvers =
                FindObjectsOfType<RobotArmIKSolver>(true);
            Require(armSolvers.Length == 2,
                "Exactly two VBody arm solvers are required.");
            RobotArmIKSolver rightArmSolver =
                armSolvers.Single(item => item.ArmLabel == "Right");
            RobotArmIKSolver leftArmSolver =
                armSolvers.Single(item => item.ArmLabel == "Left");

            Camera mainCamera = Camera.main;
            SimpleCameraOrbit orbit = mainCamera != null
                ? mainCamera.GetComponent<SimpleCameraOrbit>()
                : null;
            Require(orbit != null && orbit.Target != null, "Camera orbit is not configured.");
            orbit.ResetCameraPosition();
            yield return null;
            Vector3 cameraSide = Vector3.ProjectOnPlane(
                mainCamera.transform.position - orbit.Target.position, Vector3.up).normalized;
            Vector3 avatarFront = Vector3.ProjectOnPlane(
                avatarRoot.transform.forward, Vector3.up).normalized;
            Require(Vector3.Dot(cameraSide, avatarFront) > 0.95f,
                "Camera reset is not on the new VRM's actual front side.");
            Vector3 targetViewport =
                mainCamera.WorldToViewportPoint(orbit.Target.position);
            Require(targetViewport.z > 0f &&
                    Mathf.Abs(targetViewport.x - 0.5f) < 0.02f,
                "VRM camera target is not horizontally centered. " +
                "viewportX=" + targetViewport.x.ToString("F3"));

            PhysicalGearPublicTargetVisibility visibility =
                FindObjectOfType<PhysicalGearPublicTargetVisibility>(true);
            Require(visibility != null && visibility.HandleCount == 3 &&
                    visibility.DisabledHandleCount == 3,
                "Three active and three disabled target handles are required.");
            visibility.SetVisible(false);
            yield return null;
            Require(targets.Values.All(item => item.gameObject.activeInHierarchy),
                "Hiding target visuals disabled a canonical pose target.");
            Require(recorder.TryRecordCurrentPose(out string hiddenError), hiddenError);
            visibility.SetVisible(true);
            yield return null;

            recorder.filePrefix = "phase3_validation_a_";
            Require(recorder.TryRecordCurrentPose(out string error), error);
            Require(recorder.TrySaveRecordedPose(out string poseAPath, out error), error);
            PoseWrapper poseA = recorder.LastRecordedPose;

            float rightBefore = Vector3.Distance(rightHand.position, targets["RH_Setting"].position);
            float leftBefore = Vector3.Distance(leftHand.position, targets["LH_Setting"].position);
            Vector3 headForwardBefore = head.forward;
            Vector3 vbodyRightBefore = vbodyRightHand.position;
            Vector3 vbodyLeftBefore = vbodyLeftHand.position;
            float neckYawBefore = neckYaw.AppliedAngle;
            float neckPitchBefore = neckPitch.AppliedAngle;
            targets["RH_Setting"].position += new Vector3(0.10f, 0.08f, 0.04f);
            targets["LH_Setting"].position += new Vector3(-0.10f, 0.08f, 0.04f);
            targets["Face_Setting"].position += new Vector3(0.30f, 0.05f, 0f);
            float headErrorAtTargetMove = Vector3.Angle(
                head.forward,
                targets["Face_Setting"].position - head.position
            );
            for (int frame = 0; frame < 30; frame++) yield return null;

            float rightAfter = Vector3.Distance(rightHand.position, targets["RH_Setting"].position);
            float leftAfter = Vector3.Distance(leftHand.position, targets["LH_Setting"].position);
            Require(rightAfter < rightBefore + 0.02f && leftAfter < leftBefore + 0.02f,
                "New VRM hand bones did not follow their IK targets.");
            Require(Vector3.Angle(headForwardBefore, head.forward) > 0.05f,
                "New VRM head did not respond to Face_Setting.");
            float headErrorAfter = Vector3.Angle(
                head.forward,
                targets["Face_Setting"].position - head.position
            );
            Require(
                headErrorAfter + 0.5f < headErrorAtTargetMove &&
                headErrorAfter < 35f,
                "VRM head LookAt remained excessively clamped. " +
                "before=" + headErrorAtTargetMove.ToString("F2") +
                ", after=" + headErrorAfter.ToString("F2")
            );
            float vbodyRightMovement =
                Vector3.Distance(vbodyRightBefore, vbodyRightHand.position);
            float vbodyLeftMovement =
                Vector3.Distance(vbodyLeftBefore, vbodyLeftHand.position);
            Require(
                (vbodyRightMovement > 0.0001f ||
                 rightArmSolver.LastSolveReachedTarget) &&
                (vbodyLeftMovement > 0.0001f ||
                 leftArmSolver.LastSolveReachedTarget),
                "Vbody_03 hands did not follow the retargeted arm solvers. " +
                "rightMove=" + vbodyRightMovement.ToString("F6") +
                ", leftMove=" + vbodyLeftMovement.ToString("F6") +
                ", rightHand=" +
                rightArmSolver.LastDistance.ToString("F5") +
                ", rightPole=" +
                rightArmSolver.LastPoleDirectionError.ToString("F4") +
                ", rightDegenerate=" + rightArmSolver.LastPoleDegenerate +
                ", leftHand=" +
                leftArmSolver.LastDistance.ToString("F5") +
                ", leftPole=" +
                leftArmSolver.LastPoleDirectionError.ToString("F4") +
                ", leftDegenerate=" + leftArmSolver.LastPoleDegenerate
            );
            Require(
                Mathf.Abs(neckYaw.AppliedAngle - neckYawBefore) > 0.01f ||
                Mathf.Abs(neckPitch.AppliedAngle - neckPitchBefore) > 0.01f,
                "Vbody_03 neck constraints did not follow the neck solver."
            );
            Require(
                rightArmSolver.LastSolveResultValid &&
                leftArmSolver.LastSolveResultValid,
                "A mirrored VBody arm solve restored the original pose."
            );
            Require(
                rightArmSolver.LastPoleDirectionError < 0.45f &&
                leftArmSolver.LastPoleDirectionError < 0.45f,
                "Mirrored VBody elbow planes did not follow the VRM poles. " +
                "right=" + rightArmSolver.LastPoleDirectionError.ToString("F3") +
                ", left=" + leftArmSolver.LastPoleDirectionError.ToString("F3")
            );

            yield return ValidateContinuousArmSolve(
                targets,
                rightArmSolver,
                leftArmSolver
            );

            yield return ValidateAnimatorMotionRetarget(
                animator,
                armTargetController,
                headTargetController,
                rightHand,
                leftHand,
                vbodyRightHand,
                vbodyLeftHand
            );

            recorder.filePrefix = "phase3_validation_b_";
            Require(recorder.TryRecordCurrentPose(out error), error);
            Require(recorder.TrySaveRecordedPose(out string poseBPath, out error), error);

            Require(player.PlayPoseData(poseA, 0.15f, out error), error);
            while (player.IsPlaying) yield return null;
            Require(Vector3.Distance(targets["RH_Setting"].position,
                poseA.poses.First(p => p.name == "RH_Setting").position) < 0.001f,
                "Pose interpolation did not reach the recorded target.");
            ValidateServoMonitorAfterPosePlayback();

            sequenceBuilder.LoadPoseFiles();
            sequenceBuilder.ClearFrames();
            Require(sequenceBuilder.AddPose(Path.GetFileName(poseAPath), 0.10f, out error), error);
            Require(sequenceBuilder.AddPose(Path.GetFileName(poseBPath), 0.10f, out error), error);
            Require(sequenceBuilder.SaveSequence("phase3_validation_sequence", false,
                out string sequencePath, out error), error);
            Require(sequencePlayer.Play(Path.GetFileName(sequencePath)), sequencePlayer.LastError);
            while (sequencePlayer.IsPlaying) yield return null;

            Vector3 held = targets["RH_Setting"].position;
            sequencePlayer.Stop();
            yield return null;
            yield return null;
            Require(Vector3.Distance(held, targets["RH_Setting"].position) < 0.0001f,
                "Stop did not hold the current pose target.");
            ValidateNamedPoseMotionManagement();
            ValidateSafety();
        }

        private static IEnumerator ValidateContinuousArmSolve(
            Dictionary<string, Transform> targets,
            RobotArmIKSolver rightSolver,
            RobotArmIKSolver leftSolver)
        {
            Vector3 rightOrigin = targets["RH_Setting"].position;
            Vector3 leftOrigin = targets["LH_Setting"].position;
            Vector3[] rightOffsets =
            {
                new Vector3(0.04f, 0.03f, 0.04f),
                new Vector3(0.07f, -0.02f, 0.01f),
                new Vector3(0.02f, 0.05f, -0.03f),
                Vector3.zero
            };

            int invalidFrames = 0;
            for (int segment = 0; segment < rightOffsets.Length; segment++)
            {
                Vector3 rightDestination = rightOrigin + rightOffsets[segment];
                Vector3 leftOffset = rightOffsets[segment];
                leftOffset.x = -leftOffset.x;
                Vector3 leftDestination = leftOrigin + leftOffset;

                for (int frame = 0; frame < 18; frame++)
                {
                    float t = (frame + 1f) / 18f;
                    targets["RH_Setting"].position = Vector3.Lerp(
                        targets["RH_Setting"].position,
                        rightDestination,
                        t
                    );
                    targets["LH_Setting"].position = Vector3.Lerp(
                        targets["LH_Setting"].position,
                        leftDestination,
                        t
                    );
                    yield return null;
                    if (!rightSolver.LastSolveResultValid ||
                        !leftSolver.LastSolveResultValid)
                    {
                        invalidFrames++;
                    }
                }
            }

            Require(invalidFrames == 0,
                "Continuous mirrored arm solve restored/locked on " +
                invalidFrames + " frames.");
            Require(
                rightSolver.LastPoleDirectionError < 0.45f &&
                leftSolver.LastPoleDirectionError < 0.45f,
                "Continuous arm solve ended with a pole-direction regression."
            );
        }

        private IEnumerator ValidateAnimatorMotionRetarget(
            Animator animator,
            VRMArmTargetIKController armTargetController,
            PhysicalGearPublicVrmHeadTargetController headTargetController,
            Transform rightHand,
            Transform leftHand,
            Transform vbodyRightHand,
            Transform vbodyLeftHand)
        {
            armTargetController.SetTargetIkEnabled(false);
            headTargetController.SetTargetLookEnabled(false);
            Require(
                !armTargetController.TargetIkEnabled &&
                !headTargetController.TargetLookEnabled,
                "Animator motion source gate did not disable target control."
            );

            yield return null;
            yield return null;

            Vector3 initialRight = rightHand.position;
            Vector3 initialLeft = leftHand.position;
            Vector3 initialVbodyRight = vbodyRightHand.position;
            Vector3 initialVbodyLeft = vbodyLeftHand.position;
            float maxVrmMotion = 0f;
            float maxVbodyMotion = 0f;

            animator.Play("StandingIdle", 0, 0f);
            for (int frame = 0; frame < 75; frame++)
            {
                // Batchmode may run with a very small deltaTime. Advance the
                // actual Animator state deterministically while retaining the
                // normal OnAnimatorIK -> LateUpdate retarget path.
                animator.Update(1f / 60f);
                yield return null;
                maxVrmMotion = Mathf.Max(
                    maxVrmMotion,
                    Vector3.Distance(initialRight, rightHand.position),
                    Vector3.Distance(initialLeft, leftHand.position)
                );
                maxVbodyMotion = Mathf.Max(
                    maxVbodyMotion,
                    Vector3.Distance(initialVbodyRight, vbodyRightHand.position),
                    Vector3.Distance(initialVbodyLeft, vbodyLeftHand.position)
                );
            }

            armTargetController.SetTargetIkEnabled(true);
            headTargetController.SetTargetLookEnabled(true);
            yield return null;
            yield return null;

            animatorArmMotionObserved = maxVrmMotion > 0.0001f;
            if (animatorArmMotionObserved)
            {
                Require(maxVbodyMotion > 0.00001f,
                    "VBody arms did not follow the Animator motion pose.");
            }
            Require(
                armTargetController.TargetIkEnabled &&
                headTargetController.TargetLookEnabled,
                "Target control was not restored after motion retarget validation."
            );
        }

        private void ValidateNamedPoseMotionManagement()
        {
            string token = DateTime.UtcNow.Ticks.ToString();
            string testRootRelative = Path.Combine(
                "CodexPoseMotionTests",
                token
            );
            string testPoseRelative = Path.Combine(
                testRootRelative,
                "RecordedPoses"
            );
            string testMotionRelative = Path.Combine(
                testRootRelative,
                "PoseAnimations"
            );
            string testRootFull = Path.Combine(
                Application.persistentDataPath,
                testRootRelative
            );

            string originalRecorderFolder = recorder.folderRelativePath;
            string originalPlayerFolder = player.folderRelativePath;
            string originalBuilderPoseFolder = sequenceBuilder.folderRelativePath;
            string originalBuilderMotionFolder =
                sequenceBuilder.sequenceFolderRelativePath;
            string originalSequencePlayerFolder =
                sequencePlayer.sequenceFolderRelativePath;
            string originalPrefix = recorder.filePrefix;

            try
            {
                recorder.folderRelativePath = testPoseRelative;
                player.folderRelativePath = testPoseRelative;
                sequenceBuilder.folderRelativePath = testPoseRelative;
                sequenceBuilder.sequenceFolderRelativePath = testMotionRelative;
                sequencePlayer.sequenceFolderRelativePath = testMotionRelative;
                recorder.filePrefix = "legacy_numbered_";

                Require(recorder.TryRecordCurrentPose(out string error), error);
                Require(recorder.TrySaveRecordedPose(
                        out string numberedPosePath,
                        out error),
                    error);

                string poseName = "日本語ポーズ_" + token;
                Require(recorder.TrySaveRecordedPose(
                        poseName,
                        out string namedPosePath,
                        out error),
                    error);
                Require(!recorder.TrySaveRecordedPose(
                        poseName,
                        out _,
                        out _),
                    "Duplicate named Pose was not rejected.");
                Require(!recorder.TrySaveRecordedPose(
                        string.Empty,
                        out _,
                        out _) &&
                        !recorder.TrySaveRecordedPose(
                            "invalid/name",
                            out _,
                            out _),
                    "Empty or invalid Pose name was not rejected.");

                sequenceBuilder.LoadPoseFiles();
                string numberedPoseFile = Path.GetFileName(numberedPosePath);
                string namedPoseFile = Path.GetFileName(namedPosePath);
                Require(sequenceBuilder.AvailablePoseFiles.Contains(
                            numberedPoseFile,
                            StringComparer.OrdinalIgnoreCase) &&
                        sequenceBuilder.AvailablePoseFiles.Contains(
                            namedPoseFile,
                            StringComparer.OrdinalIgnoreCase),
                    "Named or legacy numbered Pose was not listed.");
                Require(player.TryLoadPoseData(
                        namedPoseFile,
                        out _,
                        out error),
                    "Japanese named Pose reload failed: " + error);

                sequenceBuilder.ClearFrames();
                Require(sequenceBuilder.AddPose(
                        namedPoseFile,
                        0.01f,
                        out error),
                    error);
                string motionName = "日本語モーション_" + token;
                Require(sequenceBuilder.TrySaveSequenceNamed(
                        motionName,
                        false,
                        out string motionPath,
                        out error),
                    error);
                Require(!sequenceBuilder.TrySaveSequenceNamed(
                        motionName,
                        false,
                        out _,
                        out _),
                    "Duplicate named Motion was not rejected.");

                string motionFile = Path.GetFileName(motionPath);
                sequenceBuilder.LoadSequenceFiles();
                Require(sequenceBuilder.AvailableSequenceFiles.Contains(
                        motionFile,
                        StringComparer.OrdinalIgnoreCase),
                    "Japanese named Motion was not listed.");
                sequencePlayer.animationDataFile = motionFile;
                Require(sequencePlayer.TryLoadAnimationData(
                        out PoseAnimationData loadedMotion,
                        out error) &&
                        loadedMotion.sequence.Length == 1 &&
                        string.Equals(
                            loadedMotion.sequence[0].poseFile,
                            namedPoseFile,
                            StringComparison.OrdinalIgnoreCase),
                    "Japanese named Motion reload failed: " + error);

                PhysicalGearPublicPosePanel panel =
                    FindObjectOfType<PhysicalGearPublicPosePanel>(true);
                Require(panel != null, "Pose Control panel is missing.");
                Require(!panel.HasPendingDelete &&
                        !panel.CanConfirmPendingDelete &&
                        !panel.ConfirmPendingDelete(out _),
                    "Delete confirmation was enabled without a target.");

                panel.SelectLibrary(true);
                Require(panel.BeginDeleteMotion(motionFile, out error) &&
                        panel.CanConfirmPendingDelete,
                    error);
                panel.SelectLibrary(false);
                Require(!panel.HasPendingDelete &&
                        !panel.CanConfirmPendingDelete,
                    "Pose/Motion tab switch did not clear pending delete.");

                Require(panel.BeginDeleteMotion(motionFile, out error), error);
                panel.CancelPendingDelete();
                Require(!panel.HasPendingDelete &&
                        !panel.CanConfirmPendingDelete &&
                        File.Exists(motionPath),
                    "Delete cancellation removed the Motion.");

                string staleMotionName = "削除対象消失_" + token;
                Require(sequenceBuilder.TrySaveSequenceNamed(
                        staleMotionName,
                        false,
                        out string staleMotionPath,
                        out error),
                    error);
                sequenceBuilder.LoadSequenceFiles();
                Require(panel.BeginDeleteMotion(
                            Path.GetFileName(staleMotionPath),
                            out error) &&
                        panel.CanConfirmPendingDelete,
                    error);
                File.Delete(staleMotionPath);
                Require(!panel.CanConfirmPendingDelete &&
                        !panel.ConfirmPendingDelete(out _),
                    "A missing pending target remained deletable.");
                sequenceBuilder.LoadSequenceFiles();

                Require(panel.BeginDeletePose(namedPoseFile, out error), error);
                Require(!panel.ConfirmPendingDelete(out error) &&
                        File.Exists(namedPosePath),
                    "A Pose referenced by Motion was deleted.");

                Require(panel.BeginDeleteMotion(motionFile, out error), error);
                Require(panel.ConfirmPendingDelete(out error) &&
                        !File.Exists(motionPath) &&
                        File.Exists(namedPosePath),
                    "Motion deletion did not preserve its Pose.");

                Require(panel.BeginDeletePose(namedPoseFile, out error), error);
                Require(panel.ConfirmPendingDelete(out error) &&
                        !File.Exists(namedPosePath),
                    "Unreferenced Pose deletion failed.");

                Require(recorder.TrySaveRecordedPose(
                        "一括保護_" + token,
                        out string protectedPosePath,
                        out error),
                    error);
                Require(recorder.TrySaveRecordedPose(
                        "一括削除A_" + token,
                        out string batchPoseAPath,
                        out error),
                    error);
                Require(recorder.TrySaveRecordedPose(
                        "一括削除B_" + token,
                        out string batchPoseBPath,
                        out error),
                    error);
                string protectedPoseFile =
                    Path.GetFileName(protectedPosePath);
                string batchPoseAFile = Path.GetFileName(batchPoseAPath);
                string batchPoseBFile = Path.GetFileName(batchPoseBPath);

                sequenceBuilder.LoadPoseFiles();
                sequenceBuilder.ClearFrames();
                Require(sequenceBuilder.AddPose(
                        protectedPoseFile,
                        0.01f,
                        out error),
                    error);
                Require(sequenceBuilder.TrySaveSequenceNamed(
                        "一括参照Motion_" + token,
                        false,
                        out string protectedMotionPath,
                        out error),
                    error);
                string protectedMotionFile =
                    Path.GetFileName(protectedMotionPath);
                sequenceBuilder.LoadSequenceFiles();

                panel.SelectLibrary(false);
                Require(panel.SetDeleteSelected(
                        protectedPoseFile,
                        false,
                        true,
                        out error),
                    error);
                Require(panel.SetDeleteSelected(
                        batchPoseAFile,
                        false,
                        true,
                        out error),
                    error);
                Require(panel.SetDeleteSelected(
                        batchPoseBFile,
                        false,
                        true,
                        out error),
                    error);
                PhysicalGearPublicPosePanel.DeleteSelectionSummary poseSummary =
                    panel.GetDeleteSelectionSummary(false);
                Require(poseSummary.Total == 3 &&
                        poseSummary.Deletable == 2 &&
                        poseSummary.Protected == 1 &&
                        panel.CanConfirmPendingDelete,
                    "Pose batch-delete preview did not protect Motion references.");
                Require(panel.ConfirmPendingDelete(out error) &&
                        File.Exists(protectedPosePath) &&
                        !File.Exists(batchPoseAPath) &&
                        !File.Exists(batchPoseBPath) &&
                        panel.SelectedPoseDeleteCount == 0,
                    "Pose batch deletion result was incorrect: " + error);

                panel.SelectLibrary(true);
                Require(panel.SetDeleteSelected(
                        protectedMotionFile,
                        true,
                        true,
                        out error),
                    error);
                PhysicalGearPublicPosePanel.DeleteSelectionSummary motionSummary =
                    panel.GetDeleteSelectionSummary(true);
                Require(motionSummary.Total == 1 &&
                        motionSummary.Deletable == 1 &&
                        motionSummary.Blocked == 0 &&
                        panel.ConfirmPendingDelete(out error) &&
                        !File.Exists(protectedMotionPath) &&
                        File.Exists(protectedPosePath) &&
                        panel.SelectedMotionDeleteCount == 0,
                    "Motion batch deletion removed a Pose or failed: " + error);

                panel.SelectLibrary(false);
                Require(panel.SetDeleteSelected(
                        protectedPoseFile,
                        false,
                        true,
                        out error),
                    error);
                Require(panel.ConfirmPendingDelete(out error) &&
                        !File.Exists(protectedPosePath),
                    "Pose remained undeletable after its Motion was removed: " +
                    error);
            }
            finally
            {
                recorder.folderRelativePath = originalRecorderFolder;
                player.folderRelativePath = originalPlayerFolder;
                sequenceBuilder.folderRelativePath = originalBuilderPoseFolder;
                sequenceBuilder.sequenceFolderRelativePath =
                    originalBuilderMotionFolder;
                sequencePlayer.sequenceFolderRelativePath =
                    originalSequencePlayerFolder;
                recorder.filePrefix = originalPrefix;
                sequenceBuilder.LoadPoseFiles();
                sequenceBuilder.LoadSequenceFiles();
                if (Directory.Exists(testRootFull))
                {
                    Directory.Delete(testRootFull, true);
                }
            }
        }

        private static void ValidateServoMonitorAfterPosePlayback()
        {
            PhysicalGearPublicServoMonitorPanel monitor =
                FindObjectOfType<PhysicalGearPublicServoMonitorPanel>(true);
            string reason = "monitor missing";
            Require(monitor != null &&
                    monitor.HasExactlyTenConfiguredBridges(out reason),
                "Servo Monitor is not configured after Pose playback: " +
                reason);

            for (int id = 0; id < 10; id++)
            {
                Require(monitor.TryGetAxisSnapshot(
                        id,
                        out PhysicalGearPublicServoMonitorPanel.AxisSnapshot snapshot),
                    "Servo Monitor snapshot failed after Pose playback for ID " +
                    id + ": " + snapshot.Error);
                BodyJointServoBridge bridge = monitor.Bridges[id];
                BodyJointServoBridge.PulseConversionPreview preview =
                    bridge.GetPulseConversionPreview(
                        bridge.JointConstraint.AppliedAngle
                    );
                Require(Mathf.Abs(snapshot.AppliedAngle -
                                  bridge.JointConstraint.AppliedAngle) < 0.001f &&
                        snapshot.PlannedPulseMicroseconds == preview.FinalPulse,
                    "Servo Monitor did not reflect the post-Pose state for ID " + id);
            }
        }

        private static Dictionary<string, Transform> ResolveTargets()
        {
            var result = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (string name in IKPoseRecorder.RequiredTargetNames)
            {
                GameObject target = GameObject.Find(name);
                Require(target != null, "Missing IK target: " + name);
                result.Add(name, target.transform);
            }
            return result;
        }

        private static void ValidateSafety()
        {
            RuntimeConnectionSettings settings = FindObjectOfType<RuntimeConnectionSettings>(true);
            Require(settings != null && !settings.useServo, "Runtime servo gate must remain off.");
            GameObject vbody = GameObject.Find("Vbody_03");
            Require(vbody != null, "Canonical Vbody_03 is missing.");
            BodyJointServoBridge[] bridges =
                vbody.GetComponentsInChildren<BodyJointServoBridge>(true);
            Require(bridges.Length == 10 &&
                    bridges.Select(item => item.ServoId).OrderBy(id => id)
                        .SequenceEqual(Enumerable.Range(0, 10)),
                "Unified Servo Bridges must route exactly IDs 0..9.");
            Require(bridges.All(b => !b.IsOutputArmed),
                "A unified servo bridge is runtime-enabled.");
            Require(FindObjectsOfType<BodyJointServoBridge>(true)
                    .Where(item => !item.transform.IsChildOf(vbody.transform))
                    .All(item => !item.IsOutputArmed),
                "A remaining legacy servo bridge is runtime-enabled.");
            Require(FindObjectsOfType<PhysicalGearPublicNeckJointBridge>(true)
                    .All(item => !item.enabled && !item.OutputEnabled),
                "A not-yet-removed neck output bridge is enabled.");
            SerialSender_PC_Body serial = FindObjectOfType<SerialSender_PC_Body>(true);
            BodyCommandCoordinator coordinator = FindObjectOfType<BodyCommandCoordinator>(true);
            ServoOutputController arms = FindObjectOfType<ServoOutputController>(true);
            Require(serial != null && !serial.enabled, "Serial sender must remain disabled.");
            Require(coordinator != null && !coordinator.enabled, "Coordinator must remain disabled.");
            Require(arms != null && !arms.enabled, "Arm output controller must remain disabled.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
#endif
    }
}
