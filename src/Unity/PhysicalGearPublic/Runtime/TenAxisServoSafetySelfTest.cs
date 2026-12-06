// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public - editor-only isolated fake-sender regression.

using System;
using System.Collections;
using System.IO;
using SalieriAI.Body.Command;
using SalieriAI.Body.Servo.Bridge;
using SalieriAI.Body.Servo.Safety;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PhysicalGearPublic.Runtime
{
    public sealed class TenAxisServoSafetySelfTest : MonoBehaviour
    {
        public const string SessionKey =
            "PhysicalGearPublic.TenAxisServoSafetySelfTest";

        [SerializeField] private TenAxisFakeBodySender fakeSender;
        [SerializeField] private ServoOutputController controller;
        [SerializeField] private BodyCommandCoordinator coordinator;
        [SerializeField] private PhysicalGearPublicServoMonitorPanel monitor;
        [SerializeField]
        private PhysicalGearPublicVBodyJointTestPanel jointTestPanel;
        [SerializeField]
        private PhysicalGearPublicServoBridgeTestPanel servoBridgeTestPanel;
        [SerializeField] private BodyJointServoBridge[] bridges;

#if UNITY_EDITOR
        private IEnumerator Start()
        {
            if (!SessionState.GetBool(SessionKey, false))
            {
                yield break;
            }
            SessionState.SetBool(SessionKey, false);

            Exception failure = null;
            IEnumerator body = RunBody();
            while (true)
            {
                bool next;
                object current = null;
                try
                {
                    next = body.MoveNext();
                    if (next)
                    {
                        current = body.Current;
                    }
                }
                catch (Exception exception)
                {
                    failure = exception;
                    break;
                }
                if (!next)
                {
                    break;
                }
                yield return current;
            }

            string report = failure == null
                ? "PHYSICAL_GEAR_TEN_AXIS_FAKE_SENDER: PASS\n" +
                  "ID 0..9 routing: PASS\n" +
                  "No send before explicit Servo Output Enable: PASS\n" +
                  "Single-axis test isolation (ID0 and ID9): PASS\n" +
                  "Body-group output remains IDs 2..9: PASS\n" +
                  "Neck-group output remains IDs 0..1: PASS\n" +
                  "Unified Servo IDs 0..9 output: PASS\n" +
                  "Servo Monitor 10-axis snapshot / PWM conversion: PASS\n" +
                  "Servo Monitor unified ON/OFF controls: PASS\n" +
                  "Servo Monitor last normal dispatch values: PASS\n" +
                  "Servo Monitor disconnected/test-mode rejection: PASS\n" +
                  "VBody Joint Test ten-axis hold / one-axis control: PASS\n" +
                  "VBody Joint Test every ID 0..9 selectable/isolation: PASS\n" +
                  "VBody Joint Test IK/Pose write suppression: PASS\n" +
                  "VBody Joint Test physical output suppression: PASS\n" +
                  "ServoBridge Test conversion / selected-axis dispatch: PASS\n" +
                  "ServoBridge Test explicit permission / ID switch stop: PASS\n" +
                  "ServoBridge Test disconnect / E-Stop gates: PASS\n" +
                  "Shared VBody/Servo/Inspector ownership exclusion: PASS\n" +
                  "Responsive symmetric panel layout: PASS\n" +
                  "Connection loss disable / no automatic re-enable: PASS\n" +
                  "Startup auto enable / manual-OFF suppression: PASS\n" +
                  "Firmware readiness gate before first ON: PASS\n" +
                  "Repeated ON idempotency: PASS\n" +
                  "OFF during startup synchronization: PASS\n" +
                  "Startup no-progress timeout / stale queue clear: PASS\n" +
                  "Manual COM list / numeric ordering / no-port handling: PASS\n" +
                  "Manual COM connect / readiness / output separation: PASS\n" +
                  "Manual COM disconnect / reconnect cleanup: PASS\n" +
                  "Emergency output disable: PASS\n" +
                  "Real hardware send: NOT RUN\n"
                : "PHYSICAL_GEAR_TEN_AXIS_FAKE_SENDER: FAIL\n" +
                  failure + "\n";

            Directory.CreateDirectory("Assets/Documentation");
            File.WriteAllText(
                "Assets/Documentation/TEN_AXIS_FAKE_SENDER_VALIDATION.txt",
                report
            );
            AssetDatabase.Refresh();
            Debug.Log(report);
            if (failure != null)
            {
                Debug.LogException(failure, this);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(failure == null ? 0 : 2);
            }
            else
            {
                EditorApplication.isPlaying = false;
            }
        }

        private IEnumerator RunBody()
        {
            Require(fakeSender != null && controller != null &&
                    coordinator != null && monitor != null &&
                    jointTestPanel != null &&
                    servoBridgeTestPanel != null &&
                    bridges != null && bridges.Length == 10,
                "Self-test references are incomplete. " +
                $"fakeSender={fakeSender != null} " +
                $"controller={controller != null} " +
                    $"coordinator={coordinator != null} " +
                    $"monitor={monitor != null} " +
                    $"jointTestPanel={jointTestPanel != null} " +
                    $"servoBridgeTestPanel={servoBridgeTestPanel != null} " +
                $"bridgeCount={(bridges == null ? -1 : bridges.Length)}");

            ValidateResponsivePanelLayout();
            Require(!controller.AutoEnableAllOnStartup,
                "Fake Sender regression must keep startup auto enable OFF.");

            const float wrappedHeader = 300f;
            PhysicalGearPublicPanelLayout.VerticalLayout dynamicServoLayout =
                PhysicalGearPublicPanelLayout.ApplyRequiredHeaderHeight(
                    PhysicalGearPublicPanelLayout.ResolveServoVerticalLayoutAt(
                        1080f
                    ),
                    wrappedHeader
                );
            Require(!dynamicServoLayout.ScrollFallback &&
                    dynamicServoLayout.HeaderHeight >= wrappedHeader &&
                    dynamicServoLayout.BodyHeight >= 80f,
                "Dynamic Servo Monitor header overlaps the axis list.");

            yield return null;
            yield return null;
            Require(fakeSender.TotalAngleCount == 0 &&
                    fakeSender.TotalPulseCount == 0,
                "A command was sent before explicit Arm.");

            yield return TestVBodyJointPanel();

            Require(monitor.HasExactlyTenConfiguredBridges(out string monitorReason),
                "Monitor bridge configuration failed: " + monitorReason);
            for (int id = 0; id < 10; id++)
            {
                Require(monitor.TryGetAxisSnapshot(
                        id,
                        out PhysicalGearPublicServoMonitorPanel.AxisSnapshot snapshot),
                    "Monitor snapshot failed for ID " + id + ": " +
                    snapshot.Error);
                BodyJointServoBridge.PulseConversionPreview expected =
                    bridges[id].GetPulseConversionPreview(
                        bridges[id].JointConstraint.AppliedAngle
                    );
                Require(snapshot.PlannedPulseMicroseconds == expected.FinalPulse &&
                        Mathf.Abs(snapshot.ServoCommandAngleDegrees -
                                  expected.ServoCommandAngleDegrees) < 0.001f &&
                        !snapshot.HasLastDispatchedPulse,
                    "Monitor conversion/unsent state mismatch for ID " + id);
            }

            fakeSender.SetConnected(false);
            yield return null;
            Require(!monitor.RequestEnableAll(),
                "Monitor enabled output while disconnected.");
            Require(fakeSender.TotalPulseCount == 0,
                "Disconnected monitor request emitted a pulse.");
            fakeSender.SetConnected(true);
            yield return null;
            yield return null;

            yield return TestServoBridgePanel();

            yield return TestSingleAxis(0, 1600);
            yield return TestSingleAxis(9, 1700);

            int armStart = fakeSender.TotalPulseCount;
            int[] beforeArmCounts = new int[10];
            for (int id = 0; id < 10; id++)
            {
                beforeArmCounts[id] = fakeSender.GetPulseCount(id);
            }
            Require(controller.EnableArmServoOutputs(), "EnableArmServoOutputs request was rejected.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed,
                300,
                "Eight-axis startup synchronization did not complete."
            );
            for (int id = 2; id <= 9; id++)
            {
                Require(fakeSender.GetPulseCount(id) > beforeArmCounts[id],
                    "EnableArmServoOutputs did not route Servo ID " + id);
            }
            Require(fakeSender.GetPulseCount(0) == beforeArmCounts[0] &&
                    fakeSender.GetPulseCount(1) == beforeArmCounts[1],
                "EnableArmServoOutputs incorrectly included a neck Servo ID.");
            Require(fakeSender.TotalPulseCount >= armStart + 8,
                "EnableArmServoOutputs did not dispatch all eight startup commands.");
            controller.DisableAllServoOutputs(ServoOutputDisableReason.UserRequest);
            yield return null;

            int[] armCounts = new int[10];
            for (int id = 0; id < 10; id++)
            {
                armCounts[id] = fakeSender.GetPulseCount(id);
            }

            Require(controller.EnableNeckServoOutputs(), "EnableNeckServoOutputs request was rejected.");
            yield return WaitFor(
                () => controller.NeckState == ServoOutputState.Armed,
                300,
                "Two-axis neck startup synchronization did not complete."
            );
            Require(fakeSender.GetPulseCount(0) > armCounts[0] &&
                    fakeSender.GetPulseCount(1) > armCounts[1],
                "Neck servo output enable did not route IDs 0 and 1.");
            for (int id = 2; id <= 9; id++)
            {
                Require(fakeSender.GetPulseCount(id) == armCounts[id],
                    "Neck output request sent to body Servo ID " + id);
            }

            controller.DisableAllServoOutputs(ServoOutputDisableReason.UserRequest);
            yield return null;

            int[] unifiedCounts = new int[10];
            for (int id = 0; id < 10; id++)
            {
                unifiedCounts[id] = fakeSender.GetPulseCount(id);
            }

            Require(monitor.RequestEnableAll(),
                "Unified ten-axis output request was rejected.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed &&
                      controller.IsUnifiedTenAxisOutputMode,
                300,
                "Unified ten-axis startup synchronization did not complete."
            );
            for (int id = 0; id < 10; id++)
            {
                Require(fakeSender.GetPulseCount(id) > unifiedCounts[id],
                    "Unified output did not route Servo ID " + id);
                Require(monitor.TryGetAxisSnapshot(
                        id,
                        out PhysicalGearPublicServoMonitorPanel.AxisSnapshot snapshot) &&
                        snapshot.HasLastDispatchedPulse &&
                        fakeSender.TryGetLastPulse(id, out int fakePulse) &&
                        snapshot.LastDispatchedPulseMicroseconds == fakePulse,
                    "Monitor last dispatch mismatch for ID " + id);
            }

            monitor.RequestDisableAll();
            yield return null;
            Require(!controller.IsAnyArmed,
                "Monitor OFF did not disable normal output.");
            int offCount = fakeSender.TotalPulseCount;
            float beforeAngle = bridges[2].JointConstraint.AppliedAngle;
            bridges[2].JointConstraint.SetTargetAngle(beforeAngle + 5f);
            yield return null;
            Require(Mathf.Abs(bridges[2].JointConstraint.AppliedAngle -
                              beforeAngle) > 0.1f,
                "VBody stopped while normal servo output was OFF.");
            Require(fakeSender.TotalPulseCount == offCount,
                "A pulse was sent after monitor OFF.");

            Require(monitor.RequestEnableAll(),
                "Unified output re-enable before connection-loss test failed.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed,
                300,
                "Unified output re-enable did not complete."
            );

            fakeSender.SetConnected(false);
            yield return null;
            Require(!controller.IsAnyArmed &&
                    controller.NeckState != ServoOutputState.Armed,
                "Connection loss did not disable all servo output.");
            fakeSender.SetConnected(true);
            yield return null;
            yield return null;
            Require(!controller.IsAnyArmed,
                "Reconnect automatically re-enabled servo output.");

            controller.DisableNeckServoOutputs(ServoOutputDisableReason.UserRequest);
            Require(controller.EnableNeckServoOutputs(),
                "Explicit neck output re-enable after reconnect was rejected.");
            yield return WaitFor(
                () => controller.NeckState == ServoOutputState.Armed,
                300,
                "Neck output was not re-enabled after explicit request."
            );
            monitor.RequestEmergencyStop();
            yield return null;
            Require(controller.IsEmergencyActive && !controller.IsAnyArmed,
                "Emergency did not disable all servo output.");
            controller.SetEmergencyActive(false);
            controller.DisableAllServoOutputs(ServoOutputDisableReason.UserRequest);
            yield return null;

            SerializedObject controllerSo = new SerializedObject(controller);
            SerializedProperty autoEnableProperty =
                controllerSo.FindProperty("autoEnableAllOnStartup");
            Require(autoEnableProperty != null,
                "Startup auto-enable Inspector setting is missing.");
            autoEnableProperty.boolValue = true;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            int beforeReadinessGate = fakeSender.TotalPulseCount;
            fakeSender.SetServoStartupReady(false);
            controller.enabled = false;
            yield return null;
            controller.enabled = true;
            yield return null;
            yield return null;
            Require(!controller.IsAnyArmed &&
                    controller.StartupAutoEnableState ==
                        ServoStartupAutoEnableState.WaitingForConnection &&
                    fakeSender.TotalPulseCount == beforeReadinessGate,
                "Startup auto enable bypassed firmware readiness.");

            fakeSender.SetServoStartupReady(true);
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed &&
                      controller.IsUnifiedTenAxisOutputMode,
                300,
                "Startup auto enable did not complete ten-axis synchronization."
            );
            Require(controller.StartupAutoEnableState ==
                    ServoStartupAutoEnableState.OutputOn,
                "Startup auto-enable state did not reach OutputOn.");

            int beforeRepeatedOn = fakeSender.TotalPulseCount;
            Require(controller.EnableAllServoOutputs(),
                "Repeated unified ON was not idempotently accepted.");
            yield return null;
            Require(controller.State == ServoOutputState.Armed &&
                    controller.NeckState == ServoOutputState.Armed &&
                    fakeSender.TotalPulseCount == beforeRepeatedOn,
                "Repeated ON restarted startup synchronization.");

            controller.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            yield return null;
            Require(controller.EnableAllServoOutputs(),
                "Enable request for sync-cancel test failed.");
            yield return null;
            Require(controller.State == ServoOutputState.Arming ||
                    controller.NeckState == ServoOutputState.Arming,
                "Sync-cancel test did not enter startup synchronization.");
            controller.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            int afterSyncCancel = fakeSender.TotalPulseCount;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Require(!controller.IsAnyArmed &&
                    fakeSender.TotalPulseCount == afterSyncCancel,
                "OFF during startup left commands or automatic output active.");

            SerializedProperty timeoutProperty =
                controllerSo.FindProperty("armingTimeoutSeconds");
            Require(timeoutProperty != null,
                "Output-enable no-progress timeout setting is missing.");
            float originalTimeout = timeoutProperty.floatValue;
            timeoutProperty.floatValue = 0.1f;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            float originalMovingAngle =
                bridges[2].JointConstraint.AppliedAngle;
            int beforeTimeout = fakeSender.TotalPulseCount;
            Require(controller.EnableAllServoOutputs(),
                "Enable request for no-progress timeout test failed.");
            float timeoutTestStartedAt = Time.realtimeSinceStartup;
            int timeoutChangeIndex = 0;
            while (Time.realtimeSinceStartup - timeoutTestStartedAt < 0.25f &&
                   controller.State != ServoOutputState.Fault &&
                   controller.NeckState != ServoOutputState.Fault)
            {
                bridges[2].JointConstraint.SetTargetAngle(
                    originalMovingAngle +
                    (timeoutChangeIndex++ % 2 == 0 ? 2f : -2f)
                );
                yield return null;
            }
            Require(controller.State == ServoOutputState.Fault ||
                    controller.NeckState == ServoOutputState.Fault,
                "Unstable startup pose did not reach the no-progress timeout.");
            int afterTimeout = fakeSender.TotalPulseCount;
            yield return null;
            yield return null;
            Require(!controller.IsAnyArmed &&
                    fakeSender.TotalPulseCount == afterTimeout &&
                    afterTimeout == beforeTimeout,
                "Timed-out startup dispatched or retained stale commands.");

            bridges[2].JointConstraint.SetTargetAngle(originalMovingAngle);
            timeoutProperty.floatValue = originalTimeout;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();
            controller.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            yield return null;

            Require(controller.EnableAllServoOutputs(),
                "Explicit ON after sync cancel failed.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed,
                300,
                "Explicit ON after sync cancel did not complete."
            );

            Require(jointTestPanel.BeginJointTest(out string jointTestReason),
                "Joint Test could not suppress armed output: " +
                jointTestReason);
            int afterManualOff = fakeSender.TotalPulseCount;
            yield return null;
            yield return null;
            Require(!controller.IsAnyArmed &&
                    controller.StartupAutoEnableState ==
                        ServoStartupAutoEnableState.Suppressed &&
                    fakeSender.TotalPulseCount == afterManualOff,
                "Joint Test did not suppress startup automatic re-enable.");
            Require(jointTestPanel.EndJointTest(out string endReason),
                "Joint Test exit failed: " + endReason);

            yield return TestManualSerialConnection();
        }

        private IEnumerator TestManualSerialConnection()
        {
            controller.SetEmergencyActive(false);
            controller.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            fakeSender.SetAvailablePortNames("COM12", "COM7", "COM3");
            fakeSender.DisconnectManual();
            monitor.ConfigureManualSerialConnection(fakeSender);
            yield return null;

            string[] ports = monitor.AvailableComPorts;
            Require(ports.Length == 3 &&
                    ports[0] == "COM3" &&
                    ports[1] == "COM7" &&
                    ports[2] == "COM12",
                "COM ports were not sorted in numeric order.");
            Require(!fakeSender.IsConnected && !controller.IsAnyArmed,
                "Manual COM mode connected or enabled output at startup.");
            Require(!monitor.SelectComPort("COM99"),
                "A missing COM port was selectable.");
            Require(monitor.SelectComPort("COM7"),
                "COM7 could not be selected.");

            fakeSender.SetFailNextConnect(true);
            Require(!monitor.RequestSerialConnect() &&
                    fakeSender.ManualConnectionState ==
                        ManualSerialConnectionState.Failed &&
                    !controller.IsAnyArmed,
                "Connection failure did not remain safely disconnected.");

            Require(monitor.RequestSerialConnect(),
                "Manual COM connect request was rejected.");
            yield return null;
            Require(fakeSender.IsConnected &&
                    !fakeSender.IsServoStartupReady &&
                    fakeSender.ManualConnectionState ==
                        ManualSerialConnectionState.WaitingForFirmware &&
                    !controller.IsAnyArmed,
                "Transport connect bypassed firmware readiness or output OFF.");

            fakeSender.SetServoStartupReady(true);
            yield return null;
            yield return null;
            Require(fakeSender.ManualConnectionState ==
                        ManualSerialConnectionState.Ready &&
                    !controller.IsAnyArmed,
                "Firmware readiness automatically enabled servo output.");

            Require(monitor.RequestEnableAll(),
                "Manual output ON after COM readiness was rejected.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed,
                300,
                "Manual output ON did not complete startup synchronization."
            );

            monitor.RequestSerialDisconnect();
            yield return null;
            Require(!fakeSender.IsConnected &&
                    !controller.IsAnyArmed &&
                    fakeSender.ManualConnectionState ==
                        ManualSerialConnectionState.Disconnected,
                "Manual disconnect did not disable output and close transport.");

            Require(monitor.RequestSerialConnect(),
                "Manual reconnect request was rejected.");
            fakeSender.SetServoStartupReady(true);
            yield return null;
            yield return null;
            Require(!controller.IsAnyArmed,
                "Reconnect automatically enabled servo output.");
            Require(monitor.RequestEnableAll(),
                "Manual output ON after reconnect was rejected.");
            yield return WaitFor(
                () => controller.State == ServoOutputState.Armed &&
                      controller.NeckState == ServoOutputState.Armed,
                300,
                "Reconnect startup synchronization did not complete."
            );
            monitor.RequestSerialDisconnect();
            yield return null;

            fakeSender.SetAvailablePortNames();
            Require(monitor.RefreshComPorts() &&
                    monitor.AvailableComPorts.Length == 0 &&
                    !monitor.RequestSerialConnect(),
                "No-port state did not reject connection safely.");
        }

        private IEnumerator TestVBodyJointPanel()
        {
            Require(jointTestPanel.HasExactlyTenConfiguredJoints(
                    out string configurationReason),
                "Joint Test configuration failed: " +
                configurationReason);
            Require(jointTestPanel.HasConfiguredControlSources(
                    out string controlReason),
                "Joint Test control source configuration failed: " +
                controlReason);

            float[] beforeAngles = new float[10];
            Quaternion[] beforeRotations = new Quaternion[10];
            for (int id = 0; id < 10; id++)
            {
                beforeAngles[id] =
                    bridges[id].JointConstraint.AppliedAngle;
                beforeRotations[id] =
                    bridges[id].JointConstraint.transform.localRotation;
                Require(jointTestPanel.TryGetAxisSnapshot(
                        id,
                        out PhysicalGearPublicVBodyJointTestPanel.AxisSnapshot
                            snapshot) &&
                        snapshot.ServoId == id,
                    "Joint Test snapshot failed at ID " + id);
            }

            Require(jointTestPanel.TryGetAxisSnapshot(
                    0,
                    out PhysicalGearPublicVBodyJointTestPanel.AxisSnapshot
                        wrapSnapshot) &&
                    Mathf.Approximately(wrapSnapshot.MinInspector, 300f) &&
                    Mathf.Approximately(wrapSnapshot.CenterInspector, 0f) &&
                    Mathf.Approximately(wrapSnapshot.MaxInspector, 60f),
                "Joint Test did not expose 300 -> 0 -> 60.");
            Require(jointTestPanel.TryGetAxisSnapshot(
                    1,
                    out PhysicalGearPublicVBodyJointTestPanel.AxisSnapshot
                        reverseSnapshot) &&
                    Mathf.Approximately(reverseSnapshot.MinInspector, 270f) &&
                    Mathf.Approximately(
                        reverseSnapshot.CenterInspector, 180f) &&
                    Mathf.Approximately(reverseSnapshot.MaxInspector, 90f),
                "Joint Test did not expose 270 -> 180 -> 90.");

            int pulseCount = fakeSender.TotalPulseCount;
            Require(jointTestPanel.BeginJointTest(out string beginReason),
                "Joint Test start failed: " + beginReason);
            var blockedServoSession = new ServoBridgeTestSession();
            Require(!blockedServoSession.Begin(
                    this,
                    controller,
                    bridges[0],
                    out string blockedServoReason) &&
                    blockedServoReason.StartsWith("test_mode_owned_by:"),
                "ServoBridge Test was not blocked by VBody Joint Test: " +
                blockedServoReason);
            Require(jointTestPanel.AreIkSolversDisabled,
                "Joint Test did not disable all IK solvers.");
            for (int id = 0; id < 10; id++)
            {
                Require(bridges[id].JointConstraint.IsJointTestOverrideActive,
                    "Joint Test did not hold ID " + id);
                Require(Mathf.Abs(
                        bridges[id].JointConstraint.AppliedAngle -
                        beforeAngles[id]) < 0.001f,
                    "Joint Test start moved ID " + id);
            }

            Require(jointTestPanel.SelectServoId(0, out string selectReason),
                "Joint Test ID0 select failed: " + selectReason);
            Require(jointTestPanel.SetSelectedPathPosition(
                    120f,
                    out string setReason),
                "Joint Test ID0 set failed: " + setReason);
            Require(Mathf.Abs(
                    bridges[0].JointConstraint.AppliedAngle - 60f) < 0.001f,
                "Joint Test ID0 did not reach Max.");
            Require(Quaternion.Angle(
                    beforeRotations[0],
                    bridges[0].JointConstraint.transform.localRotation) > 1f,
                "Joint Test selected local rotation did not change.");
            for (int id = 1; id < 10; id++)
            {
                Require(Mathf.Abs(
                        bridges[id].JointConstraint.AppliedAngle -
                        beforeAngles[id]) < 0.001f &&
                        Quaternion.Angle(
                            beforeRotations[id],
                            bridges[id].JointConstraint.transform
                                .localRotation) < 0.001f,
                    "Joint Test changed unselected local axis ID " + id);
            }

            // All production writers terminate at SetTargetAngle. This call
            // represents an IK/Pose write while the test owns the joint.
            bridges[0].JointConstraint.SetTargetAngle(-60f);
            Require(Mathf.Abs(
                    bridges[0].JointConstraint.AppliedAngle - 60f) < 0.001f,
                "Normal IK/Pose write overrode Joint Test.");

            Require(jointTestPanel.SelectServoId(
                    1,
                    out string reverseSelectReason),
                "Joint Test ID1 select failed: " +
                reverseSelectReason);
            Require(jointTestPanel.SetSelectedPathPosition(
                    0f,
                    out string reverseReason),
                "Joint Test reverse-path set failed: " + reverseReason);
            Require(Mathf.Abs(
                    bridges[1].JointConstraint.AppliedAngle + 90f) < 0.001f,
                "Joint Test reverse path did not reach Min.");
            Require(jointTestPanel.MoveSelectedToCenter(
                    out string centerReason) &&
                    Mathf.Abs(
                        bridges[1].JointConstraint.AppliedAngle) < 0.001f,
                "Joint Test Center failed: " + centerReason);

            for (int selected = 0; selected < 10; selected++)
            {
                Require(jointTestPanel.SelectServoId(
                        selected,
                        out string allSelectReason),
                    "Joint Test all-ID selection failed at ID " +
                    selected + ": " + allSelectReason);
                Require(jointTestPanel.MoveSelectedToCenter(
                        out string allCenterReason),
                    "Joint Test all-ID Center failed at ID " +
                    selected + ": " + allCenterReason);
                Quaternion[] heldRotations = new Quaternion[10];
                for (int id = 0; id < 10; id++)
                {
                    heldRotations[id] = bridges[id].JointConstraint
                        .transform.localRotation;
                }
                Require(jointTestPanel.TryGetAxisSnapshot(
                        selected,
                        out PhysicalGearPublicVBodyJointTestPanel.AxisSnapshot
                            selectedSnapshot),
                    "Joint Test all-ID snapshot failed at ID " + selected);
                float endpoint =
                    selectedSnapshot.CenterPathPosition >=
                    selectedSnapshot.PathLength * 0.5f
                        ? 0f
                        : selectedSnapshot.PathLength;
                Require(jointTestPanel.SetSelectedPathPosition(
                        endpoint,
                        out string allSetReason),
                    "Joint Test all-ID movement failed at ID " +
                    selected + ": " + allSetReason);
                Require(Quaternion.Angle(
                        heldRotations[selected],
                        bridges[selected].JointConstraint.transform
                            .localRotation) > 0.1f,
                    "Selected joint did not move at ID " + selected);
                for (int other = 0; other < 10; other++)
                {
                    if (other == selected)
                    {
                        continue;
                    }
                    Require(Quaternion.Angle(
                            heldRotations[other],
                            bridges[other].JointConstraint.transform
                                .localRotation) < 0.001f,
                        "ID " + selected +
                        " movement changed unselected ID " + other);
                }
            }
            Require(fakeSender.TotalPulseCount == pulseCount,
                "Joint Test emitted a physical pulse.");

            Require(jointTestPanel.EndJointTest(out string endReason),
                "Joint Test end failed: " + endReason);
            Require(!jointTestPanel.AreIkSolversDisabled,
                "Joint Test did not restore IK solver enabled states.");
            for (int id = 0; id < 10; id++)
            {
                Require(!bridges[id].JointConstraint
                        .IsJointTestOverrideActive,
                    "Joint Test did not release ID " + id);
            }
            bridges[0].JointConstraint.SetTargetAngle(-10f);
            Require(Mathf.Abs(
                    bridges[0].JointConstraint.AppliedAngle + 10f) < 0.001f,
                "Normal control did not resume after Joint Test.");

            for (int id = 0; id < 10; id++)
            {
                bridges[id].JointConstraint.SetTargetAngle(
                    beforeAngles[id]
                );
            }
            yield return null;
        }

        private IEnumerator TestServoBridgePanel()
        {
            Require(servoBridgeTestPanel.HasExactlyTenConfiguredBridges(
                    out string configurationReason),
                "ServoBridge Test configuration failed: " +
                configurationReason);
            Require(servoBridgeTestPanel.SelectServoId(4, out string selectReason),
                "ServoBridge Test ID4 select failed: " + selectReason);

            int[] before = new int[10];
            for (int id = 0; id < 10; id++)
            {
                before[id] = fakeSender.GetPulseCount(id);
            }
            int totalBefore = fakeSender.TotalPulseCount;
            Require(servoBridgeTestPanel.BeginTest(out string beginReason),
                "ServoBridge Test start failed: " + beginReason);
            Require(fakeSender.TotalPulseCount == totalBefore,
                "ServoBridge Test start sent without output permission.");

            var competingSession = new ServoBridgeTestSession();
            Require(!competingSession.Begin(
                    this,
                    controller,
                    bridges[5],
                    out string competingReason) &&
                    competingReason.StartsWith("test_mode_owned_by:"),
                "A second Inspector/UI ServoBridge owner was accepted: " +
                competingReason);
            Require(!jointTestPanel.BeginJointTest(out string jointReason) &&
                    jointReason.StartsWith("test_mode_owned_by:"),
                "VBody Joint Test was not blocked by ServoBridge Test: " +
                jointReason);

            Require(servoBridgeTestPanel.SetCommandAngle(
                    20f,
                    out string previewReason),
                "ServoBridge preview failed: " + previewReason);
            Require(fakeSender.TotalPulseCount == totalBefore,
                "ServoBridge preview sent without output permission.");
            Require(servoBridgeTestPanel.TryGetSnapshot(
                    out PhysicalGearPublicServoBridgeTestPanel.Snapshot snapshot),
                "ServoBridge Test snapshot failed.");
            BodyJointServoBridge.PulseConversionPreview expected =
                bridges[4].GetPulseConversionPreview(20f);
            Require(snapshot.PulseMicroseconds == expected.FinalPulse &&
                    Mathf.Abs(snapshot.CommandAngle - 20f) < 0.001f &&
                    !snapshot.OutputPermitted,
                "ServoBridge Test preview did not use Bridge conversion. " +
                $"angle={snapshot.CommandAngle} expectedAngle=20 " +
                $"pulse={snapshot.PulseMicroseconds} " +
                $"expectedPulse={expected.FinalPulse} " +
                $"output={snapshot.OutputPermitted}");

            fakeSender.SetConnected(false);
            yield return null;
            Require(!servoBridgeTestPanel.EnablePhysicalOutput(
                    out string disconnectedReason) &&
                    disconnectedReason == "connection_not_ready" &&
                    fakeSender.TotalPulseCount == totalBefore,
                "ServoBridge Test bypassed disconnected output gate: " +
                disconnectedReason);
            fakeSender.SetConnected(true);
            yield return null;
            yield return null;

            controller.SetEmergencyActive(true);
            Require(!servoBridgeTestPanel.EnablePhysicalOutput(
                    out string emergencyReason) &&
                    emergencyReason == "emergency_active" &&
                    fakeSender.TotalPulseCount == totalBefore,
                "ServoBridge Test bypassed E-Stop gate: " + emergencyReason);
            controller.SetEmergencyActive(false);
            controller.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            yield return null;

            Require(servoBridgeTestPanel.EnablePhysicalOutput(
                    out string enableReason),
                "ServoBridge Test output enable failed: " + enableReason);
            yield return WaitFor(
                () => fakeSender.GetPulseCount(4) > before[4],
                60,
                "ServoBridge Test did not dispatch selected ID4."
            );
            for (int id = 0; id < 10; id++)
            {
                if (id != 4)
                {
                    Require(fakeSender.GetPulseCount(id) == before[id],
                        "ServoBridge Test leaked from ID4 to ID " + id);
                }
            }

            int id4AfterEnable = fakeSender.GetPulseCount(4);
            Require(servoBridgeTestPanel.SelectServoId(
                    8,
                    out string switchReason),
                "ServoBridge Test ID switch failed: " + switchReason);
            Require(!servoBridgeTestPanel.IsPhysicalOutputPermitted &&
                    !controller.IsAnyArmed &&
                    fakeSender.GetPulseCount(4) == id4AfterEnable,
                "ServoBridge Test ID switch did not stop old output first.");
            Require(servoBridgeTestPanel.SetCommandAngle(
                    -30f,
                    out string reverseReason),
                "ServoBridge reverse preview failed: " + reverseReason);
            Require(servoBridgeTestPanel.TryGetSnapshot(out snapshot),
                "ServoBridge reverse snapshot failed.");
            expected = bridges[8].GetPulseConversionPreview(-30f);
            Require(snapshot.PulseMicroseconds == expected.FinalPulse &&
                    snapshot.Direction ==
                        BodyJointServoBridge.ServoDirection.Reverse,
                "ServoBridge reverse/offset/clamp preview mismatch.");

            int id8Before = fakeSender.GetPulseCount(8);
            Require(servoBridgeTestPanel.EnablePhysicalOutput(
                    out string id8EnableReason),
                "ServoBridge Test ID8 enable failed: " + id8EnableReason);
            yield return WaitFor(
                () => fakeSender.GetPulseCount(8) > id8Before,
                60,
                "ServoBridge Test did not dispatch selected ID8."
            );
            int afterId8 = fakeSender.TotalPulseCount;
            fakeSender.SetConnected(false);
            yield return null;
            Require(!servoBridgeTestPanel.IsPhysicalOutputPermitted &&
                    !controller.IsAnyArmed,
                "Connection loss did not stop ServoBridge Test output.");
            fakeSender.SetConnected(true);
            yield return null;
            yield return null;
            Require(!servoBridgeTestPanel.IsPhysicalOutputPermitted &&
                    fakeSender.TotalPulseCount == afterId8,
                "Reconnect automatically resumed ServoBridge Test output.");
            Require(servoBridgeTestPanel.EndTest(out string endReason),
                "ServoBridge Test end failed: " + endReason);
            Require(!controller.IsAnyArmed &&
                    PhysicalGearPublicTestModeCoordinator.CurrentKind ==
                        PhysicalGearPublicTestModeKind.None,
                "ServoBridge Test did not leave output/ownership disabled.");
            yield return null;
        }

        private IEnumerator TestSingleAxis(int id, int pulse)
        {
            int before = fakeSender.TotalPulseCount;
            int[] priorCounts = new int[10];
            for (int other = 0; other < 10; other++)
            {
                priorCounts[other] = fakeSender.GetPulseCount(other);
            }
            Require(controller.TryEnableSingleServoTestOutput(
                    bridges[id],
                    out string armReason),
                "Single-axis output enable failed for ID " + id + ": " + armReason);
            Require(bridges[id].SetServoTestMode(true, out string modeReason),
                "Test mode failed for ID " + id + ": " + modeReason);
            Require(!monitor.RequestEnableAll(),
                "Monitor enabled normal output during Servo Test Mode.");
            Require(bridges[id].SetTestPulseWidthMicroseconds(
                    pulse,
                    out string pulseReason),
                "Pulse request failed for ID " + id + ": " + pulseReason);
            yield return null;
            yield return null;
            Require(fakeSender.GetPulseCount(id) > 0 &&
                    fakeSender.TotalPulseCount > before,
                "Pulse did not reach selected ID " + id);
            for (int other = 0; other < 10; other++)
            {
                if (other != id)
                {
                    Require(fakeSender.GetPulseCount(other) ==
                            priorCounts[other],
                        "Single-axis test leaked to ID " + other);
                }
            }
            Require(bridges[id].SetServoTestMode(false, out string offReason),
                "Test exit failed for ID " + id + ": " + offReason);
            Require(controller.DisableSingleServoTestOutput(
                    bridges[id],
                    out string disarmReason),
                "Single-axis output disable failed for ID " + id + ": " +
                disarmReason);
            yield return null;
        }

        private static void ValidateResponsivePanelLayout()
        {
            foreach (Vector2 resolution in new[]
            {
                new Vector2(1920f, 1080f),
                new Vector2(1600f, 900f),
                new Vector2(1280f, 720f),
                new Vector2(1024f, 768f),
                new Vector2(800f, 600f)
            })
            {
                float width = resolution.x;
                float height = resolution.y;
                bool wide =
                    PhysicalGearPublicPanelLayout.CanShowBothExpandedAt(width);
                float poseWidth =
                    PhysicalGearPublicPanelLayout.ResolveAreaWidthAt(
                        true,
                        PhysicalGearPublicPanelLayout.PreferredPanelWidth,
                        width
                    );
                float servoWidth = wide
                    ? poseWidth
                    : PhysicalGearPublicPanelLayout.ResolveAreaWidthAt(
                        false,
                        PhysicalGearPublicPanelLayout.PreferredPanelWidth,
                        width
                    );
                float poseX = PhysicalGearPublicPanelLayout.ResolveXAt(
                    PhysicalGearPublicPanelSide.Pose,
                    poseWidth,
                    width
                );
                float servoX = PhysicalGearPublicPanelLayout.ResolveXAt(
                    PhysicalGearPublicPanelSide.Servo,
                    servoWidth,
                    width
                );
                Require(poseX >= 0f && servoX >= 0f &&
                        poseX + poseWidth <= width + 0.01f &&
                        servoX + servoWidth <= width + 0.01f &&
                        poseX + poseWidth <= servoX + 0.01f,
                    "Pose-active responsive layout overlaps/offscreen at width " +
                    width);

                PhysicalGearPublicPanelLayout.VerticalLayout poseVertical =
                    PhysicalGearPublicPanelLayout.ResolvePoseVerticalLayoutAt(
                        height
                    );
                PhysicalGearPublicPanelLayout.VerticalLayout servoVertical =
                    PhysicalGearPublicPanelLayout.ResolveServoVerticalLayoutAt(
                        height
                    );
                Require(
                    PhysicalGearPublicPanelLayout.EdgeMargin +
                    poseVertical.PanelHeight <=
                    height - PhysicalGearPublicPanelLayout.EdgeMargin + 0.01f &&
                    PhysicalGearPublicPanelLayout.EdgeMargin +
                    servoVertical.PanelHeight <=
                    height - PhysicalGearPublicPanelLayout.EdgeMargin + 0.01f,
                    "Panel bottom is offscreen at " + width + "x" + height
                );
                Require(!poseVertical.ScrollFallback &&
                        !servoVertical.ScrollFallback &&
                        poseVertical.HeaderHeight > 0f &&
                        poseVertical.BodyHeight >= 80f &&
                        poseVertical.FooterHeight > 0f &&
                        servoVertical.HeaderHeight > 0f &&
                        servoVertical.BodyHeight >= 80f &&
                        servoVertical.FooterHeight > 0f,
                    "Fixed header/body/footer layout is invalid at " +
                    width + "x" + height);

                if (Mathf.Approximately(width, 1920f))
                {
                    Require(Mathf.Abs(poseWidth - 430f) < 0.01f &&
                            Mathf.Abs(servoWidth - 430f) < 0.01f,
                        "1920x1080 does not retain 430 px panels.");
                    Require(poseVertical.PanelHeight > 720f &&
                            servoVertical.PanelHeight > 720f &&
                            poseVertical.BodyHeight >= 500f &&
                            servoVertical.BodyHeight >= 500f,
                        "1920x1080 does not use the available vertical space.");
                }

                if (wide)
                {
                    Require(Mathf.Abs(poseWidth - servoWidth) < 0.01f &&
                            Mathf.Abs(poseX -
                                      (width - servoX - servoWidth)) < 0.01f,
                        "Wide layout is not symmetric at width " + width);
                    continue;
                }

                float collapsedPoseWidth =
                    PhysicalGearPublicPanelLayout.ResolveAreaWidthAt(
                        false,
                        PhysicalGearPublicPanelLayout.PreferredPanelWidth,
                        width
                    );
                float expandedServoWidth =
                    PhysicalGearPublicPanelLayout.ResolveAreaWidthAt(
                        true,
                        PhysicalGearPublicPanelLayout.PreferredPanelWidth,
                        width
                    );
                float collapsedPoseX =
                    PhysicalGearPublicPanelLayout.ResolveXAt(
                        PhysicalGearPublicPanelSide.Pose,
                        collapsedPoseWidth,
                        width
                    );
                float expandedServoX =
                    PhysicalGearPublicPanelLayout.ResolveXAt(
                        PhysicalGearPublicPanelSide.Servo,
                        expandedServoWidth,
                        width
                    );
                Require(collapsedPoseX + collapsedPoseWidth <=
                        expandedServoX + 0.01f,
                    "Servo-active responsive layout overlaps at width " + width);
            }
        }

        private static IEnumerator WaitFor(
            Func<bool> predicate,
            int maximumFrames,
            string failure)
        {
            for (int i = 0; i < maximumFrames; i++)
            {
                if (predicate())
                {
                    yield break;
                }
                yield return null;
            }
            throw new InvalidOperationException(failure);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
#endif
    }
}
