// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using PhysicalGearPublic.Runtime;
using SalieriAI.Body.Joint;
using SalieriAI.Body.Servo.Safety;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BodyJointConstraint))]
public sealed class BodyJointConstraintEditor : Editor
{
    private BodyJointConstraint jointUnderTest;
    private float startRelativeAngle;
    private string testStatus = "Test OFF";
    private MessageType testStatusType = MessageType.Info;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        Draw("jointId", "Joint ID");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("VBody Joint Specification", EditorStyles.boldLabel);
        Draw("servoType", "Servo Type");
        Draw("rotationAxis", "Rotation Axis");
        Draw("rotationSign", "Rotation Sign");
        Draw("pathDirection", "Path Direction");
        Draw("minAngle", "Min Angle");
        Draw("centerAngle", "Center Angle");
        Draw("maxAngle", "Max Angle");
        serializedObject.ApplyModifiedProperties();

        BodyJointConstraint joint = (BodyJointConstraint)target;
        bool diagnosticValid = joint.TryGetAnglePathDiagnostic(
            out BodyJointAnglePath.Diagnostic diagnostic,
            out string diagnosticError
        );
        bool pathValid = joint.TryGetAnglePath(
            out BodyJointAnglePath.Solution path,
            out string pathError
        );
        DrawPathDiagnostic(
            joint,
            diagnosticValid,
            diagnostic,
            diagnosticError,
            pathValid,
            path,
            pathError
        );

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.FloatField("Runtime Target Angle", joint.TargetAngle);
            EditorGUILayout.FloatField("Runtime Applied Angle", joint.AppliedAngle);
        }

        DrawJointRotationTest(joint, pathValid, path);
        EditorGUILayout.HelpBox(
            "Path Direction chooses the Min -> Center -> Max route. Rotation Sign " +
            "independently controls the visible Transform-axis inversion. A mismatch " +
            "is therefore a warning, not an automatic correction. Physical servo " +
            "direction, offset and pulse limits remain on BodyJointServoBridge.",
            MessageType.Info
        );
    }

    private static void DrawPathDiagnostic(
        BodyJointConstraint joint,
        bool diagnosticValid,
        BodyJointAnglePath.Diagnostic diagnostic,
        string diagnosticError,
        bool pathValid,
        BodyJointAnglePath.Solution path,
        string pathError)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Rotation Path Diagnostic", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "Auto Path Direction",
            diagnosticValid ? diagnostic.AutoDirection.ToString() : "Invalid"
        );
        EditorGUILayout.LabelField(
            "Rotation Sign",
            joint.ConfiguredRotationSign.ToString()
        );
        EditorGUILayout.LabelField(
            "Configured Path Direction",
            joint.ConfiguredPathDirection.ToString()
        );

        if (!diagnosticValid)
        {
            EditorGUILayout.HelpBox(
                "Invalid rotation path input: " + diagnosticError +
                ". Existing Inspector values are preserved and no automatic " +
                "normalization or correction is performed.",
                MessageType.Error
            );
            return;
        }

        if (diagnostic.IsAmbiguous)
        {
            string candidateText =
                $"Positive valid={diagnostic.PositivePathValid}, " +
                $"Negative valid={diagnostic.NegativePathValid}.";
            EditorGUILayout.HelpBox(
                "Auto Path Direction is Ambiguous (" +
                diagnostic.AmbiguityReason + "). " + candidateText + " " +
                (joint.ConfiguredPathDirection ==
                    BodyJointAnglePath.PathDirectionSelection.Auto
                    ? "Choose an explicit Positive or Negative Path Direction " +
                      "before moving this joint."
                    : "The configured explicit direction is used; Inspector " +
                      "Min / Center / Max remain unchanged."),
                MessageType.Warning
            );
        }

        if (!pathValid)
        {
            if (!diagnostic.IsAmbiguous)
            {
                EditorGUILayout.HelpBox(
                    "Rotation path cannot be constructed: " + pathError +
                    ". Existing settings are preserved.",
                    MessageType.Error
                );
            }
            return;
        }

        EditorGUILayout.HelpBox(
            "Path: " + path.MinInspector.ToString("0.###") + "° -> " +
            path.CenterInspector.ToString("0.###") + "° -> " +
            path.MaxInspector.ToString("0.###") + "°  (" +
            path.Direction + ")\n" +
            "Bridge-relative range: " +
            path.MinRelative.ToString("0.###") + "° .. " +
            path.MaxRelative.ToString("0.###") + "°\n" +
            "Shifted internal 720°: " +
            path.MinInternal.ToString("0.###") + " -> " +
            path.CenterInternal.ToString("0.###") + " -> " +
            path.MaxInternal.ToString("0.###"),
            MessageType.Info
        );

        if (!joint.IsRotationSignAligned(path.Direction))
        {
            EditorGUILayout.HelpBox(
                "Rotation path direction (" + path.Direction +
                ") and Rotation Sign (" + joint.ConfiguredRotationSign +
                ") do not match. This can be an intentional visual-axis " +
                "inversion; verify the VBody motion. No value was changed.",
                MessageType.Warning
            );
        }
    }

    private void OnDisable()
    {
        EndJointRotationTest(restoreStartPose: true);
    }

    private void DrawJointRotationTest(
        BodyJointConstraint joint,
        bool pathValid,
        BodyJointAnglePath.Solution path)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Joint Rotation Test", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Temporary single-joint preview using BodyJointAnglePath. It does not " +
            "change Min / Center / Max. Play Mode IK/Pose writes to this joint " +
            "are rejected while the test owns it, and physical output is disabled.",
            MessageType.Warning
        );

        bool isTesting = ReferenceEquals(jointUnderTest, joint);
        using (new EditorGUI.DisabledScope(!pathValid || targets.Length != 1))
        {
            bool requested = EditorGUILayout.Toggle("Test", isTesting);
            if (requested != isTesting)
            {
                if (requested) BeginJointRotationTest(joint);
                else EndJointRotationTest(restoreStartPose: true);
            }
        }

        EditorGUILayout.LabelField(
            "Min / Center / Max",
            pathValid
                ? $"{path.MinInspector:0.###}° / {path.CenterInspector:0.###}° / " +
                  $"{path.MaxInspector:0.###}°"
                : "Invalid"
        );
        EditorGUILayout.LabelField(
            "Test angle",
            pathValid
                ? $"{path.RelativeToInspector(joint.AppliedAngle):0.###}° " +
                  $"(Center relative {joint.AppliedAngle:+0.###;-0.###;0}°)"
                : "—"
        );

        using (new EditorGUI.DisabledScope(!isTesting || !pathValid))
        {
            float currentPath = pathValid
                ? path.RelativeToPathPosition(joint.AppliedAngle)
                : 0f;
            EditorGUI.BeginChangeCheck();
            float requestedPath = EditorGUILayout.Slider(
                "Min -> Center -> Max",
                currentPath,
                0f,
                pathValid ? path.PathLength : 0f
            );
            if (EditorGUI.EndChangeCheck())
            {
                if (!joint.TrySetJointTestPathPosition(
                        this,
                        Mathf.Round(requestedPath),
                        out string reason))
                {
                    SetTestStatus("Angle rejected: " + reason, MessageType.Error);
                }
                else
                {
                    SetTestStatus("Temporary joint preview updated.", MessageType.Info);
                    RepaintPreview();
                }
            }
            if (GUILayout.Button("Center"))
            {
                if (!joint.TryMoveJointTestToCenter(this, out string reason))
                {
                    SetTestStatus("Center rejected: " + reason, MessageType.Error);
                }
                else
                {
                    SetTestStatus("Temporary joint preview moved to Center.", MessageType.Info);
                    RepaintPreview();
                }
            }
        }
        EditorGUILayout.HelpBox(testStatus, testStatusType);
    }

    private void BeginJointRotationTest(BodyJointConstraint joint)
    {
        if (!PhysicalGearPublicTestModeCoordinator.TryAcquire(
                this,
                PhysicalGearPublicTestModeKind.VBodyJoint,
                out string reason))
        {
            SetTestStatus("Test rejected: " + reason, MessageType.Error);
            return;
        }
        if (Application.isPlaying)
        {
            ServoOutputController output =
                Object.FindObjectOfType<ServoOutputController>();
            if (output != null)
            {
                output.DisableAllServoOutputs(
                    ServoOutputDisableReason.UserRequest
                );
                if (output.IsAnyArmed)
                {
                    PhysicalGearPublicTestModeCoordinator.Release(this, out _);
                    SetTestStatus(
                        "Test rejected: physical servo output is still enabled.",
                        MessageType.Error
                    );
                    return;
                }
            }
        }
        if (!joint.TryBeginJointTest(this, out reason))
        {
            PhysicalGearPublicTestModeCoordinator.Release(this, out _);
            SetTestStatus("Test rejected: " + reason, MessageType.Error);
            return;
        }

        jointUnderTest = joint;
        startRelativeAngle = joint.AppliedAngle;
        SetTestStatus(
            "Test ON. The start pose will be restored when Test is turned OFF.",
            MessageType.Info
        );
    }

    private void EndJointRotationTest(bool restoreStartPose)
    {
        if (jointUnderTest == null)
        {
            PhysicalGearPublicTestModeCoordinator.Release(this, out _);
            return;
        }

        BodyJointConstraint joint = jointUnderTest;
        if (restoreStartPose && joint.TryGetAnglePath(
                out BodyJointAnglePath.Solution path,
                out _))
        {
            joint.TrySetJointTestPathPosition(
                this,
                path.RelativeToPathPosition(startRelativeAngle),
                out _
            );
        }
        joint.TryEndJointTest(this, out _);
        jointUnderTest = null;
        PhysicalGearPublicTestModeCoordinator.Release(this, out _);
        SetTestStatus("Test OFF. Start pose restored.", MessageType.Info);
        RepaintPreview();
    }

    private void SetTestStatus(string message, MessageType type)
    {
        testStatus = message;
        testStatusType = type;
        Repaint();
    }

    private static void RepaintPreview()
    {
        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private void Draw(string propertyName, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            EditorGUILayout.PropertyField(property, new GUIContent(label));
        }
    }
}
