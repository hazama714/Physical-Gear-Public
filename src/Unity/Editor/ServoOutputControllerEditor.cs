// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public - explicit body/neck servo output controls.

using SalieriAI.Body.Servo.Safety;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ServoOutputController))]
public sealed class ServoOutputControllerEditor : Editor
{
    private string status = string.Empty;
    private MessageType statusType = MessageType.Info;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        ServoOutputController controller =
            (ServoOutputController)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            "Runtime Output Control",
            EditorStyles.boldLabel
        );
        EditorGUILayout.HelpBox(
            "Enable All Servo Outputs starts the neck IDs 0..1 and body " +
            "IDs 2..9 synchronization together. The individual controls " +
            "remain available for maintenance. Connection alone never " +
            "enables output.",
            MessageType.Warning
        );

        EditorGUILayout.LabelField(
            "Body Servo Output",
            FormatOutputState(controller.State)
        );
        EditorGUILayout.LabelField(
            "Neck Servo Output",
            FormatOutputState(controller.NeckState)
        );
        EditorGUILayout.LabelField(
            "Connection",
            controller.IsConnectionReady ? "READY" : "NOT READY"
        );
        EditorGUILayout.LabelField(
            "Emergency",
            controller.IsEmergencyActive ? "ACTIVE" : "CLEAR"
        );
        EditorGUILayout.LabelField(
            "Unified 10-Axis Mode",
            controller.IsUnifiedTenAxisOutputMode
                ? "ACTIVE"
                : "INACTIVE"
        );

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Enable All Servo Outputs (IDs 0-9)"))
            {
                bool accepted = controller.EnableAllServoOutputs();
                status = accepted
                    ? "Ten-axis servo output enable request accepted."
                    : "Ten-axis servo output enable rejected; inspect the Console.";
                statusType = accepted
                    ? MessageType.Info
                    : MessageType.Error;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Enable Neck Servo Output (IDs 0-1)"))
            {
                bool accepted = controller.EnableNeckServoOutputs();
                status = accepted
                    ? "Neck servo output enable request accepted."
                    : "Neck servo output enable rejected; inspect the Console.";
                statusType = accepted
                    ? MessageType.Info
                    : MessageType.Error;
            }

            if (GUILayout.Button("Disable Neck Servo Output"))
            {
                controller.DisableNeckServoOutputs(ServoOutputDisableReason.UserRequest);
                status = "Neck servo output disabled.";
                statusType = MessageType.Info;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Enable Body Servo Output (IDs 2-9)"))
            {
                bool accepted = controller.EnableArmServoOutputs();
                status = accepted
                    ? "Eight-axis servo output enable request accepted."
                    : "Eight-axis servo output enable rejected; inspect the Console.";
                statusType = accepted
                    ? MessageType.Info
                    : MessageType.Error;
            }

            if (GUILayout.Button("Disable All Servo Outputs"))
            {
                controller.DisableAllServoOutputs(ServoOutputDisableReason.UserRequest);
                status = "All configured servo outputs disabled.";
                statusType = MessageType.Info;
            }
            EditorGUILayout.EndHorizontal();
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "Runtime Servo Output controls are available only in Play Mode.",
                MessageType.Info
            );
        }

        if (!string.IsNullOrEmpty(status))
        {
            EditorGUILayout.HelpBox(status, statusType);
        }

        if (Application.isPlaying)
        {
            Repaint();
        }
    }

    private static string FormatOutputState(ServoOutputState state)
    {
        switch (state)
        {
            case ServoOutputState.Armed:
                return "ENABLED";
            case ServoOutputState.Disarmed:
                return "DISABLED";
            case ServoOutputState.Arming:
                return "ENABLING";
            case ServoOutputState.Fault:
                return "FAULT / DISABLED";
            default:
                return state.ToString().ToUpperInvariant();
        }
    }
}
