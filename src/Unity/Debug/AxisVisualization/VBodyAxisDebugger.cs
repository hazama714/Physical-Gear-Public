// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// VBodyAxisDebugger.cs
// Physical Gear Public - VBody関節の軸・角度を確認するための可視化ツール
// 制御用スクリプトではありません。Constraint / IK / Bridge / Servoには書き込みません。

using UnityEngine;
using SalieriAI.Body.Joint;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public sealed class VBodyAxisDebugger : MonoBehaviour
{
    [Header("1. 監視するVBody関節")]
    [Tooltip("Vbody_03の回転軸にあたるAxis Emptyを登録します。複数指定できます。")]
    [SerializeField, InspectorName("関節（Axis Empty）一覧")]
    private Transform[] targetAxes = new Transform[0];

    [Header("2. 表示モード")]
    [Tooltip("通常のUnity編集作業中、Sceneビューに軸を表示します。")]
    [SerializeField, InspectorName("編集時に表示")]
    private bool showInEditMode = true;

    [Tooltip("Play Modeで調整するときだけONにします。通常稼働時はOFFのままにしてください。")]
    [SerializeField, InspectorName("Play中に表示（調整用）")]
    private bool showInPlayMode = false;

    [Header("3. 回転軸の表示")]
    [Tooltip("表示する軸線の長さ。Unityのワールド座標単位です。")]
    [SerializeField, Min(0.001f), InspectorName("軸線の長さ（Unity単位）")]
    private float axisLength = 0.10f;

    [SerializeField, InspectorName("X軸：赤")]
    private bool showXAxis = true;

    [SerializeField, InspectorName("Y軸：緑")]
    private bool showYAxis = true;

    [SerializeField, InspectorName("Z軸：青")]
    private bool showZAxis = true;

    [Header("4. 角度ラベル")]
    [Tooltip("Axis Emptyの名前と、Constraintの回転軸・現在角度・使用範囲を表示します。")]
    [SerializeField, InspectorName("関節の角度・可動範囲を表示")]
    private bool showJointAngleLabels = true;

    [Tooltip("必要な場合だけTransformのLocal Euler角も併記します。これはConstraintの関節角度とは別の値です。")]
    [SerializeField, InspectorName("Local Euler角も表示（補助）")]
    private bool showLocalEulerAngles = false;

    private bool ShouldDraw()
    {
        return Application.isPlaying ? showInPlayMode : showInEditMode;
    }

    private void OnDrawGizmos()
    {
        if (!ShouldDraw() || targetAxes == null)
        {
            return;
        }

        foreach (Transform axis in targetAxes)
        {
            if (axis == null)
            {
                continue;
            }

            if (showXAxis) DrawAxis(axis, Vector3.right, Color.red);
            if (showYAxis) DrawAxis(axis, Vector3.up, Color.green);
            if (showZAxis) DrawAxis(axis, Vector3.forward, Color.blue);

#if UNITY_EDITOR
            if (showJointAngleLabels)
            {
                Handles.Label(
                    axis.position + Vector3.up * (axisLength * 0.25f),
                    BuildJointLabel(axis)
                );
            }
#endif
        }
    }

    private void DrawAxis(Transform axis, Vector3 localDirection, Color color)
    {
        Vector3 start = axis.position;
        Vector3 direction = axis.TransformDirection(localDirection).normalized;
        Vector3 end = start + direction * axisLength;

        Gizmos.color = color;
        Gizmos.DrawLine(start, end);
        // 小さい球が各ローカル軸のプラス方向を示します。
        Gizmos.DrawSphere(end, axisLength * 0.055f);
    }

    private string BuildJointLabel(Transform axis)
    {
        BodyJointConstraint joint = axis.GetComponent<BodyJointConstraint>();
        string label = axis.name;

        if (joint != null)
        {
            label += $"\n使用軸: {joint.RotationAxis}";
            label += $"\n関節角度: {joint.AppliedAngle:+0.0;-0.0;0.0}°";
            label += $"\nVBody回転経路: {joint.MinAngle:0.0} → " +
                $"{joint.CenterAngle:0.0} → {joint.MaxAngle:0.0}°";
            label += $"\nCenter相対範囲: {joint.MinRelativeAngle:0.0} ～ " +
                $"{joint.MaxRelativeAngle:0.0}°";
        }
        else
        {
            label += "\nBodyJointConstraint: 未設定";
        }

        if (showLocalEulerAngles)
        {
            Vector3 euler = axis.localEulerAngles;
            label += $"\nLocal Euler（0～360）: X {euler.x:0.0} / Y {euler.y:0.0} / Z {euler.z:0.0}°";
        }

        return label;
    }

    [ContextMenu("現在のVBody関節角度をConsoleへ1回出力")]
    private void LogCurrentJointAngles()
    {
        if (targetAxes == null || targetAxes.Length == 0)
        {
            Debug.Log("[VBodyAxisDebugger] 監視する関節が登録されていません。", this);
            return;
        }

        foreach (Transform axis in targetAxes)
        {
            if (axis == null) continue;
            Debug.Log("[VBodyAxisDebugger] " + BuildJointLabel(axis).Replace("\n", " | "), axis);
        }
    }
}
