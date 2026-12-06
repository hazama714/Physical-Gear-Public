// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public - Development servo calibration inspector.

using PhysicalGearPublic.Runtime;
using SalieriAI.Body.Joint;
using SalieriAI.Body.Servo.Bridge;
using SalieriAI.Body.Servo.Safety;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BodyJointServoBridge))]
public sealed class BodyJointServoBridgeEditor : Editor
{
    private readonly ServoBridgeTestSession testSession =
        new ServoBridgeTestSession();
    private float previewAngle;
    private bool previewInitialized;
    private string lastStatus = "Test OFF / physical output prohibited";
    private MessageType lastStatusType = MessageType.Info;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        bool calibrationLocked = testSession.IsOutputPermitted;
        using (new EditorGUI.DisabledScope(calibrationLocked))
        {
            DrawProperty("jointConstraint", "Joint Constraint");
            DrawProperty("senderBehaviour", "Sender Behaviour");
            DrawProperty("runtimeSettings", "Runtime Settings");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Physical Servo", EditorStyles.boldLabel);
            DrawProperty("servo.servoIndex", "Servo ID");
            DrawProperty("servo.servoName", "Servo Name");
            DrawProperty("servoType", "Servo Type");
            DrawProperty("servoDirection", "Servo Direction");
            DrawProperty("pulseOffsetMicroseconds", "Offset (µs)");
            DrawProperty("pulseMinMicroseconds", "Pulse Min (µs)");
            DrawProperty("pulseMaxMicroseconds", "Pulse Max (µs)");
        }
        if (calibrationLocked)
        {
            EditorGUILayout.HelpBox(
                "Disable Selected Physical Output before editing Servo ID or " +
                "calibration settings. This prevents a setting edit from changing " +
                "the active physical command implicitly.",
                MessageType.Info
            );
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Output Control", EditorStyles.boldLabel);
        DrawProperty("outputEnabled", "Output Enabled");
        DrawProperty("armOutputOnStart", "Enable Output On Start");
        DrawProperty("sendInitialAngleOnStart", "Send Initial Pulse On Start");
        DrawProperty("sendWhenAppliedAngleChanges", "Send When Applied Angle Changes");
        DrawProperty("minimumVirtualAngleDelta", "Minimum VBody Angle Delta");
        DrawProperty("initializeStartupBaselineWithoutSending", "Initialize Baseline Without Sending");
        DrawProperty("assumedPulseWidthMicrosecondsOnStartup", "Assumed Startup Pulse (µs)");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Pulse Interpolation", EditorStyles.boldLabel);
        DrawProperty("interpolateServoOutput", "Interpolate Servo Output");
        DrawProperty("interpolationDurationSeconds", "Duration (s)");
        DrawProperty("interpolationSendIntervalSeconds", "Send Interval (s)");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Diagnostics", EditorStyles.boldLabel);
        DrawProperty("logConversion", "Log Conversion");
        DrawProperty("logInterpolation", "Log Interpolation");
        serializedObject.ApplyModifiedProperties();

        BodyJointServoBridge bridge = (BodyJointServoBridge)target;
        ServoOutputController outputController =
            Object.FindObjectOfType<ServoOutputController>();
        DrawTypeMatchAndConversionTable(bridge);
        DrawServoBridgeTest(bridge, outputController);

        serializedObject.Update();
        DrawProperty("testPulseSendIntervalSeconds", "Minimum Send Interval (s)");
        serializedObject.ApplyModifiedProperties();

        if (!string.IsNullOrEmpty(lastStatus))
        {
            EditorGUILayout.HelpBox(lastStatus, lastStatusType);
        }
        if (Application.isPlaying)
        {
            Repaint();
        }
    }

    private void OnDisable()
    {
        testSession.ForceEnd();
    }

    private void DrawServoBridgeTest(
        BodyJointServoBridge bridge,
        ServoOutputController outputController)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("ServoBridge Test", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Edit Mode is conversion preview only. Play Mode uses the existing " +
            "single-axis ServoOutputController and BodyCommandCoordinator safety " +
            "path. Test ON does not send; Enable Selected Physical Output is the " +
            "explicit physical-output permission.",
            MessageType.Warning
        );

        if (!previewInitialized)
        {
            previewAngle = bridge.JointConstraint != null
                ? bridge.JointConstraint.AppliedAngle
                : 0f;
            previewInitialized = true;
        }
        bridge.GetServoTestInputAngleRange(
            out float minimum,
            out float maximum
        );
        float displayAngle = testSession.IsActive
            ? testSession.CommandAngle
            : Mathf.Clamp(previewAngle, minimum, maximum);
        BodyJointServoBridge.PulseConversionPreview preview =
            bridge.GetPulseConversionPreview(displayAngle);

        EditorGUILayout.LabelField("Servo ID", bridge.ServoId.ToString());
        EditorGUILayout.LabelField("Command Angle (not measured)",
            $"{displayAngle:+0.###;-0.###;0}°");
        EditorGUILayout.LabelField("Converted PWM", preview.FinalPulse + " µs");
        EditorGUILayout.LabelField("Servo Direction",
            bridge.ConfiguredServoDirection.ToString());
        EditorGUILayout.LabelField("Pulse Offset",
            bridge.PulseOffsetMicroseconds + " µs");
        EditorGUILayout.LabelField("Pulse Limits",
            bridge.PulseMinMicroseconds + " .. " +
            bridge.PulseMaxMicroseconds + " µs");

        bool configurationValid =
            bridge.ValidateNormalConversionConfiguration(out string configReason);
        if (!configurationValid)
        {
            EditorGUILayout.HelpBox(
                "Test conversion invalid: " + configReason,
                MessageType.Error
            );
            if (testSession.IsOutputPermitted)
            {
                testSession.DisableOutput(out _);
            }
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "Edit Mode: settings and PWM preview only. No transport is opened.",
                MessageType.Info
            );
        }
        else if (outputController == null)
        {
            EditorGUILayout.HelpBox(
                "ServoOutputController was not found in the active Scene.",
                MessageType.Error
            );
        }
        else
        {
            EditorGUILayout.LabelField("COM / Controller Ready",
                outputController.IsConnectionReady ? "READY" : "NOT READY");
            EditorGUILayout.LabelField("Emergency Stop",
                outputController.IsEmergencyActive ? "ACTIVE" : "CLEAR");
            EditorGUILayout.LabelField("Physical Output Permission",
                testSession.IsOutputPermitted ? "ENABLED" : "DISABLED");
            if (testSession.IsOutputPermitted &&
                !bridge.GetServoTestReadiness(out string readinessReason))
            {
                EditorGUILayout.HelpBox(
                    "Output readiness lost: " + readinessReason,
                    MessageType.Error
                );
            }
        }

        using (new EditorGUI.DisabledScope(
            !Application.isPlaying || targets.Length != 1 ||
            outputController == null || !configurationValid))
        {
            bool requested = EditorGUILayout.Toggle(
                "Test",
                testSession.IsActive
            );
            if (requested != testSession.IsActive)
            {
                if (requested)
                {
                    if (testSession.Begin(
                            this,
                            outputController,
                            bridge,
                            out string reason))
                    {
                        testSession.SetCommandAngle(
                            displayAngle,
                            dispatchWhenPermitted: false,
                            out _
                        );
                        SetStatus(
                            "Test ON / physical output still prohibited.",
                            MessageType.Info
                        );
                    }
                    else
                    {
                        SetStatus("Test rejected: " + reason, MessageType.Error);
                    }
                }
                else
                {
                    testSession.End(out string reason);
                    SetStatus(
                        string.IsNullOrEmpty(reason)
                            ? "Test OFF / physical output remains disabled."
                            : "Test stop: " + reason,
                        string.IsNullOrEmpty(reason)
                            ? MessageType.Info
                            : MessageType.Error
                    );
                }
            }
        }

        bool angleControlEnabled = !Application.isPlaying || testSession.IsActive;
        using (new EditorGUI.DisabledScope(!angleControlEnabled || !configurationValid))
        {
            EditorGUI.BeginChangeCheck();
            float requestedAngle = Mathf.Round(EditorGUILayout.Slider(
                "Center-relative Angle",
                displayAngle,
                minimum,
                maximum
            ));
            if (EditorGUI.EndChangeCheck())
            {
                previewAngle = requestedAngle;
                if (testSession.IsActive)
                {
                    if (!testSession.SetCommandAngle(
                            requestedAngle,
                            dispatchWhenPermitted: true,
                            out string reason))
                    {
                        SetStatus("Angle rejected: " + reason, MessageType.Error);
                    }
                    else
                    {
                        SetStatus(
                            testSession.IsOutputPermitted
                                ? "Converted command dispatched."
                                : "Preview updated / physical output prohibited.",
                            MessageType.Info
                        );
                    }
                }
                Repaint();
            }
            if (GUILayout.Button("Center (0°)"))
            {
                previewAngle = 0f;
                if (testSession.IsActive && !testSession.MoveToCenter(
                        dispatchWhenPermitted: true,
                        out string reason))
                {
                    SetStatus("Center rejected: " + reason, MessageType.Error);
                }
                else
                {
                    SetStatus(
                        testSession.IsOutputPermitted
                            ? "Center command dispatched."
                            : "Center preview selected / physical output prohibited.",
                        MessageType.Info
                    );
                }
            }
        }

        using (new EditorGUI.DisabledScope(
            !Application.isPlaying || !testSession.IsActive ||
            outputController == null || !configurationValid))
        {
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(testSession.IsOutputPermitted))
            {
                if (GUILayout.Button("Enable Selected Physical Output"))
                {
                    if (!testSession.EnableOutput(out string reason))
                    {
                        SetStatus(
                            "Output enable rejected: " + reason,
                            MessageType.Error
                        );
                    }
                    else
                    {
                        SetStatus(
                            "Selected physical output enabled through the existing safety path.",
                            MessageType.Info
                        );
                    }
                }
            }
            using (new EditorGUI.DisabledScope(!testSession.IsOutputPermitted))
            {
                if (GUILayout.Button("Disable Selected Physical Output"))
                {
                    testSession.DisableOutput(out string reason);
                    SetStatus(
                        string.IsNullOrEmpty(reason)
                            ? "Selected physical output disabled."
                            : "Output disable: " + reason,
                        string.IsNullOrEmpty(reason)
                            ? MessageType.Info
                            : MessageType.Error
                    );
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawProperty(string propertyName, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            EditorGUILayout.PropertyField(property, new GUIContent(label));
        }
    }

    private void SetStatus(string message, MessageType type)
    {
        lastStatus = message;
        lastStatusType = type;
        Repaint();
    }

    private static void DrawTypeMatchAndConversionTable(
        BodyJointServoBridge bridge)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Conversion Validation", EditorStyles.boldLabel);
        BodyJointConstraint joint = bridge.JointConstraint;
        string constraintType = joint != null
            ? joint.ConfiguredServoType.ToString()
            : "Missing";
        EditorGUILayout.LabelField("Constraint Servo Type", constraintType);
        EditorGUILayout.LabelField("Bridge Servo Type",
            bridge.ConfiguredServoType.ToString());
        EditorGUILayout.LabelField("Servo Type Match",
            bridge.IsServoTypeMatch ? "MATCH" : "MISMATCH - OUTPUT BLOCKED");
        if (!bridge.ValidateNormalConversionConfiguration(out string reason))
        {
            EditorGUILayout.HelpBox(
                "Normal output blocked: " + reason,
                MessageType.Error
            );
        }
        if (joint == null)
        {
            return;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Angle to Pulse Preview", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "VBody Angle | Base Pulse | Direction | + Offset | Final",
            EditorStyles.miniBoldLabel
        );
        float[] samples =
        {
            joint.MinRelativeAngle,
            Mathf.Lerp(joint.MinRelativeAngle, 0f, 0.5f),
            0f,
            Mathf.Lerp(0f, joint.MaxRelativeAngle, 0.5f),
            joint.MaxRelativeAngle
        };
        for (int i = 0; i < samples.Length; i++)
        {
            BodyJointServoBridge.PulseConversionPreview preview =
                bridge.GetPulseConversionPreview(samples[i]);
            EditorGUILayout.LabelField(
                $"{preview.VBodyAngle,10:F1}° | " +
                $"{preview.BasePulse,10:F1} | " +
                $"{preview.DirectionPulse,9:F1} | " +
                $"{preview.OffsetPulse,8:F1} | " +
                $"{preview.FinalPulse,5} µs"
            );
        }
        EditorGUILayout.HelpBox(
            "Normal conversion is VBody center -> 1500 µs. Reverse uses " +
            "3000 - pulse. Offset is then applied and the final value is " +
            "clamped to Pulse Min/Max. ServoBridge Test sends that same final " +
            "conversion through the existing direct-pulse safety gate.",
            MessageType.Info
        );
    }
}
