// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using System;
using SalieriAI.Body.Command;
using SalieriAI.Body.Joint;
using SalieriAI.Body.Servo.Bridge;
using SalieriAI.Body.Servo.Safety;
using UnityEngine;

namespace PhysicalGearPublic.Runtime
{
    public enum PhysicalGearPublicPanelSide
    {
        Pose,
        Servo
    }

    /// <summary>
    /// Shared IMGUI layout policy. Wide Game Views show both 430 px panels;
    /// narrow views show one panel plus a compact tab for the other so the
    /// panels never overlap the centered model area.
    /// </summary>
    public static class PhysicalGearPublicPanelLayout
    {
        public struct VerticalLayout
        {
            public float PanelHeight;
            public float HeaderHeight;
            public float BodyHeight;
            public float FooterHeight;
            public bool Compact;
            public bool ScrollFallback;
        }

        public const float EdgeMargin = 16f;
        public const float PreferredPanelWidth = 430f;
        public const float PreferredPanelHeight = 960f;
        private const float MinimumCenterGap = 120f;
        private const float NarrowTabWidth = 120f;
        private const float CompactHeightThreshold = 650f;
        private const float ScrollFallbackHeightThreshold = 500f;

        private static PhysicalGearPublicPanelSide activeNarrowPanel =
            PhysicalGearPublicPanelSide.Pose;

        public static bool CanShowBothExpanded =>
            CanShowBothExpandedAt(Screen.width);

        public static bool CanShowBothExpandedAt(float screenWidth) =>
            screenWidth >=
            PreferredPanelWidth * 2f + EdgeMargin * 2f + MinimumCenterGap;

        public static bool IsContentVisible(
            PhysicalGearPublicPanelSide side,
            bool expanded)
        {
            return expanded &&
                (CanShowBothExpanded || activeNarrowPanel == side);
        }

        public static void Activate(PhysicalGearPublicPanelSide side)
        {
            activeNarrowPanel = side;
        }

        public static float ResolveAreaWidth(
            bool contentVisible,
            float configuredWidth)
        {
            return ResolveAreaWidthAt(
                contentVisible,
                configuredWidth,
                Screen.width
            );
        }

        public static float ResolveAreaWidthAt(
            bool contentVisible,
            float configuredWidth,
            float screenWidth)
        {
            float preferred = Mathf.Clamp(configuredWidth, 400f, 440f);
            if (CanShowBothExpandedAt(screenWidth))
            {
                return preferred;
            }

            float availableForExpanded = Mathf.Max(
                120f,
                screenWidth - EdgeMargin * 3f - NarrowTabWidth
            );
            float expandedWidth = Mathf.Min(preferred, availableForExpanded);
            if (contentVisible)
            {
                return expandedWidth;
            }

            return Mathf.Max(
                80f,
                Mathf.Min(
                    NarrowTabWidth,
                    screenWidth - EdgeMargin * 3f - expandedWidth
                )
            );
        }

        public static float ResolveX(
            PhysicalGearPublicPanelSide side,
            float width)
        {
            return ResolveXAt(side, width, Screen.width);
        }

        public static float ResolveXAt(
            PhysicalGearPublicPanelSide side,
            float width,
            float screenWidth)
        {
            return side == PhysicalGearPublicPanelSide.Pose
                ? EdgeMargin
                : Mathf.Max(EdgeMargin, screenWidth - EdgeMargin - width);
        }

        public static float ResolveHeight(float preferredHeight)
        {
            return ResolveHeightAt(preferredHeight, Screen.height);
        }

        public static float ResolveHeightAt(
            float preferredHeight,
            float screenHeight)
        {
            return Mathf.Max(
                44f,
                Mathf.Min(preferredHeight, screenHeight - EdgeMargin * 2f)
            );
        }

        public static Vector2 BeginListScrollView(
            Vector2 scrollPosition,
            float height)
        {
            GUIStyle verticalScrollbar = new GUIStyle(
                GUI.skin.verticalScrollbar
            )
            {
                fixedWidth = 20f,
                margin = new RectOffset(4, 0, 0, 0)
            };
            return GUILayout.BeginScrollView(
                scrollPosition,
                false,
                true,
                GUIStyle.none,
                verticalScrollbar,
                GUILayout.Height(height)
            );
        }

        public static VerticalLayout ResolvePoseVerticalLayoutAt(
            float screenHeight)
        {
            float panelHeight = ResolveHeightAt(
                PreferredPanelHeight,
                screenHeight
            );
            bool compact = panelHeight < CompactHeightThreshold;
            bool fallback = panelHeight < ScrollFallbackHeightThreshold;
            float header = compact ? 144f : 224f;
            float footer = compact ? 128f : 136f;
            if (fallback)
            {
                header = 44f;
                footer = 0f;
            }

            return new VerticalLayout
            {
                PanelHeight = panelHeight,
                HeaderHeight = header,
                BodyHeight = Mathf.Max(0f, panelHeight - header - footer),
                FooterHeight = footer,
                Compact = compact,
                ScrollFallback = fallback
            };
        }

        public static VerticalLayout ResolveServoVerticalLayoutAt(
            float screenHeight)
        {
            float panelHeight = ResolveHeightAt(
                PreferredPanelHeight,
                screenHeight
            );
            bool compact = panelHeight < CompactHeightThreshold;
            bool fallback = panelHeight < ScrollFallbackHeightThreshold;
            float header = compact ? 190f : 210f;
            float footer = compact ? 64f : 72f;
            if (fallback)
            {
                header = 44f;
                footer = 0f;
            }

            return new VerticalLayout
            {
                PanelHeight = panelHeight,
                HeaderHeight = header,
                BodyHeight = Mathf.Max(0f, panelHeight - header - footer),
                FooterHeight = footer,
                Compact = compact,
                ScrollFallback = fallback
            };
        }

        public static VerticalLayout ApplyRequiredHeaderHeight(
            VerticalLayout layout,
            float requiredHeaderHeight,
            float minimumBodyHeight = 80f)
        {
            if (layout.ScrollFallback)
            {
                return layout;
            }

            float availableHeaderHeight = Mathf.Max(
                0f,
                layout.PanelHeight - layout.FooterHeight - minimumBodyHeight
            );
            if (requiredHeaderHeight > availableHeaderHeight)
            {
                layout.ScrollFallback = true;
                layout.HeaderHeight = 44f;
                layout.FooterHeight = 0f;
                layout.BodyHeight = Mathf.Max(
                    0f,
                    layout.PanelHeight - layout.HeaderHeight
                );
                return layout;
            }

            layout.HeaderHeight = Mathf.Max(
                layout.HeaderHeight,
                requiredHeaderHeight
            );
            layout.BodyHeight = Mathf.Max(
                0f,
                layout.PanelHeight - layout.HeaderHeight -
                layout.FooterHeight
            );
            return layout;
        }
    }

    /// <summary>
    /// Read-only ten-axis diagnostics plus thin controls for the existing
    /// ServoOutputController lifecycle. This component never converts or
    /// sends a servo command itself.
    /// </summary>
    public sealed class PhysicalGearPublicServoMonitorPanel : MonoBehaviour
    {
        public struct AxisSnapshot
        {
            public int ServoId;
            public string JointName;
            public float AppliedAngle;
            public float ServoCommandAngleDegrees;
            public int PlannedPulseMicroseconds;
            public bool IsPulseClamped;
            public bool HasLastDispatchedPulse;
            public int LastDispatchedPulseMicroseconds;
            public float LastDispatchTime;
            public string OutputState;
            public bool HasError;
            public string Error;
        }

        private static readonly string[] JointNames =
        {
            "Neck Yaw",
            "Neck Pitch",
            "Right Twist",
            "Right Open",
            "Right Lift",
            "Right Elbow",
            "Left Twist",
            "Left Open",
            "Left Lift",
            "Left Elbow"
        };

        [SerializeField] private ServoOutputController outputController;
        [SerializeField] private BodyCommandCoordinator commandCoordinator;
        [SerializeField] private SerialSender_PC_Body serialSender;
        [SerializeField] private BodyJointServoBridge[] bridges;
        [SerializeField] private bool expanded = true;
        [SerializeField] private float panelWidth =
            PhysicalGearPublicPanelLayout.PreferredPanelWidth;

        private Vector2 scroll;
        private Vector2 fallbackScroll;
        private string operationStatus = "Ready";
        private GUIStyle wrappedLabelStyle;
        private IManualSerialConnection manualSerialConnection;
        private string[] availableComPorts = Array.Empty<string>();
        private int selectedComPortIndex = -1;
        private bool showComPortList;
        private bool userDisconnected;
        private string comPortListStatus = string.Empty;
        private ManualSerialConnectionState observedManualConnectionState =
            ManualSerialConnectionState.Disconnected;

        public ServoOutputController OutputController => outputController;
        public BodyCommandCoordinator CommandCoordinator => commandCoordinator;
        public BodyJointServoBridge[] Bridges => bridges;
        public string OperationStatus => operationStatus;
        public string[] AvailableComPorts =>
            (string[])availableComPorts.Clone();
        public string SelectedComPort => selectedComPortIndex >= 0 &&
            selectedComPortIndex < availableComPorts.Length
                ? availableComPorts[selectedComPortIndex]
                : string.Empty;
        public ManualSerialConnectionState ManualConnectionState =>
            manualSerialConnection != null
                ? manualSerialConnection.ManualConnectionState
                : ManualSerialConnectionState.Disconnected;

        public void Configure(
            ServoOutputController controller,
            BodyCommandCoordinator coordinator,
            BodyJointServoBridge[] configuredBridges)
        {
            outputController = controller;
            commandCoordinator = coordinator;
            bridges = configuredBridges;
        }

        private void Awake()
        {
            if (serialSender == null)
            {
                serialSender = FindObjectOfType<SerialSender_PC_Body>(true);
            }

            if (serialSender != null)
            {
                ConfigureManualSerialConnection(serialSender);
            }
        }

        public void ConfigureManualSerialConnection(
            IManualSerialConnection connection)
        {
            manualSerialConnection = connection;
            showComPortList = false;
            userDisconnected = false;
            selectedComPortIndex = -1;
            observedManualConnectionState = connection != null
                ? connection.ManualConnectionState
                : ManualSerialConnectionState.Disconnected;

            if (outputController != null)
            {
                outputController.RequireManualOutputEnableForSession();
            }

            RefreshComPorts();
        }

        private void Update()
        {
            if (outputController != null &&
                outputController.AutoEnableAllOnStartup &&
                !outputController.IsManualConnectionSession &&
                outputController.LastOperationMessage != operationStatus)
            {
                operationStatus = outputController.LastOperationMessage;
            }

            if (manualSerialConnection != null &&
                manualSerialConnection.ManualConnectionState !=
                    observedManualConnectionState)
            {
                observedManualConnectionState =
                    manualSerialConnection.ManualConnectionState;
                if (observedManualConnectionState ==
                    ManualSerialConnectionState.Failed)
                {
                    operationStatus = "接続失敗: " +
                        manualSerialConnection.LastConnectionError;
                }
            }
        }

        public bool RefreshComPorts()
        {
            showComPortList = false;
            string previousSelection = SelectedComPort;

            if (manualSerialConnection == null)
            {
                availableComPorts = Array.Empty<string>();
                selectedComPortIndex = -1;
                comPortListStatus =
                    "Windows Serial接続コンポーネントがありません。";
                return false;
            }

            if (!manualSerialConnection.TryGetAvailablePortNames(
                    out string[] ports,
                    out string error))
            {
                availableComPorts = Array.Empty<string>();
                selectedComPortIndex = -1;
                comPortListStatus = "COMポート一覧取得失敗: " + error;
                return false;
            }

            availableComPorts = ports ?? Array.Empty<string>();
            Array.Sort(availableComPorts, CompareComPortNames);
            selectedComPortIndex = -1;
            for (int i = 0; i < availableComPorts.Length; i++)
            {
                if (string.Equals(
                        availableComPorts[i],
                        previousSelection,
                        StringComparison.OrdinalIgnoreCase))
                {
                    selectedComPortIndex = i;
                    break;
                }
            }

            comPortListStatus = availableComPorts.Length == 0
                ? "利用可能なCOMポートがありません。"
                : "COMポートを選択してください。";
            return true;
        }

        private static int CompareComPortNames(string left, string right)
        {
            int leftNumber = ParseComPortNumber(left);
            int rightNumber = ParseComPortNumber(right);
            if (leftNumber >= 0 && rightNumber >= 0 &&
                leftNumber != rightNumber)
            {
                return leftNumber.CompareTo(rightNumber);
            }
            if (leftNumber >= 0 && rightNumber < 0)
            {
                return -1;
            }
            if (leftNumber < 0 && rightNumber >= 0)
            {
                return 1;
            }
            return string.Compare(
                left,
                right,
                StringComparison.OrdinalIgnoreCase
            );
        }

        private static int ParseComPortNumber(string value)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                !value.StartsWith("COM", StringComparison.OrdinalIgnoreCase))
            {
                return -1;
            }
            return int.TryParse(value.Substring(3), out int number)
                ? number
                : -1;
        }

        public bool SelectComPort(string portName)
        {
            if (manualSerialConnection != null &&
                manualSerialConnection.ManualConnectionState !=
                    ManualSerialConnectionState.Disconnected &&
                manualSerialConnection.ManualConnectionState !=
                    ManualSerialConnectionState.Failed)
            {
                operationStatus =
                    "接続中はCOMポートを変更できません。先に切断してください。";
                return false;
            }

            for (int i = 0; i < availableComPorts.Length; i++)
            {
                if (!string.Equals(
                        availableComPorts[i],
                        portName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                selectedComPortIndex = i;
                showComPortList = false;
                comPortListStatus = "選択中: " + availableComPorts[i];
                return true;
            }

            operationStatus = "COMポートが一覧に存在しません: " + portName;
            return false;
        }

        public bool RequestSerialConnect()
        {
            if (manualSerialConnection == null || outputController == null)
            {
                operationStatus =
                    "接続失敗: Serial接続または出力Controllerがありません。";
                return false;
            }

            string selectedPort = SelectedComPort;
            if (string.IsNullOrEmpty(selectedPort))
            {
                operationStatus = "接続失敗: COMポートを選択してください。";
                return false;
            }

            outputController.RequireManualOutputEnableForSession();
            userDisconnected = false;
            bool accepted = manualSerialConnection.TryConnectManual(
                selectedPort,
                115200,
                out string error
            );
            observedManualConnectionState =
                manualSerialConnection.ManualConnectionState;
            operationStatus = accepted
                ? selectedPort +
                  "へ接続しました。Arduinoの通信準備を待っています。"
                : "接続失敗: " + error;
            return accepted;
        }

        public void RequestSerialDisconnect()
        {
            if (outputController != null)
            {
                outputController.DisableAllServoOutputs(
                    ServoOutputDisableReason.UserRequest
                );
                outputController.RequireManualOutputEnableForSession();
            }

            manualSerialConnection?.DisconnectManual();
            userDisconnected = true;
            observedManualConnectionState =
                ManualSerialConnectionState.Disconnected;
            operationStatus =
                "切断しました。サーボ出力と未送信コマンドは停止済みです。";
        }

        public bool RequestEnableAll()
        {
            if (outputController == null)
            {
                operationStatus = "全軸送信 ON rejected: controller missing.";
                return false;
            }

            bool accepted = outputController.EnableAllServoOutputs();
            operationStatus = outputController.LastOperationMessage;
            return accepted;
        }

        public void RequestDisableAll()
        {
            if (outputController == null)
            {
                operationStatus = "全軸送信 OFF rejected: controller missing.";
                return;
            }

            outputController.DisableAllServoOutputs(
                ServoOutputDisableReason.UserRequest
            );
            operationStatus = outputController.LastOperationMessage;
        }

        public void RequestEmergencyStop()
        {
            if (outputController == null)
            {
                operationStatus = "Emergency Stop rejected: controller missing.";
                return;
            }

            outputController.SetEmergencyActive(true);
            operationStatus =
                "Emergency Stop ACTIVE. This panel does not clear it.";
        }

        public bool TryGetAxisSnapshot(int servoId, out AxisSnapshot snapshot)
        {
            snapshot = new AxisSnapshot
            {
                ServoId = servoId,
                JointName = servoId >= 0 && servoId < JointNames.Length
                    ? JointNames[servoId]
                    : "Unknown",
                OutputState = "ERROR",
                HasError = true,
                Error = "Bridge missing"
            };

            BodyJointServoBridge bridge = FindBridge(servoId);
            if (bridge == null)
            {
                return false;
            }

            BodyJointConstraint joint = bridge.JointConstraint;
            if (joint == null)
            {
                snapshot.Error = "Constraint missing";
                return false;
            }

            float appliedAngle = joint.AppliedAngle;
            BodyJointServoBridge.PulseConversionPreview preview =
                bridge.GetPulseConversionPreview(appliedAngle);
            int lastPulse = 0;
            float dispatchTime = 0f;
            bool hasDispatch = commandCoordinator != null &&
                commandCoordinator.TryGetLastServoDispatch(
                    servoId,
                    out lastPulse,
                    out dispatchTime
                );

            bool valid = bridge.ValidateNormalConversionConfiguration(
                out string validationError
            );
            string outputState;
            if (!valid)
            {
                outputState = "ERROR";
            }
            else if (bridge.ServoTestMode || bridge.IsServoTestOutputArmed)
            {
                outputState = "TEST / NORMAL STOP";
            }
            else if (bridge.IsOutputReady)
            {
                outputState = "ENABLED";
            }
            else if (bridge.IsOutputArmed)
            {
                outputState = "STARTUP SYNC";
            }
            else
            {
                outputState = "STOPPED";
            }

            snapshot = new AxisSnapshot
            {
                ServoId = servoId,
                JointName = JointNames[servoId],
                AppliedAngle = appliedAngle,
                ServoCommandAngleDegrees =
                    preview.ServoCommandAngleDegrees,
                PlannedPulseMicroseconds = preview.FinalPulse,
                IsPulseClamped = Mathf.RoundToInt(preview.OffsetPulse) !=
                    preview.FinalPulse,
                HasLastDispatchedPulse = hasDispatch,
                LastDispatchedPulseMicroseconds = hasDispatch
                    ? lastPulse
                    : 0,
                LastDispatchTime = hasDispatch ? dispatchTime : 0f,
                OutputState = outputState,
                HasError = !valid,
                Error = valid ? string.Empty : validationError
            };
            return valid;
        }

        public bool HasExactlyTenConfiguredBridges(out string reason)
        {
            if (bridges == null || bridges.Length != 10)
            {
                reason = "Bridge array must contain exactly ten entries.";
                return false;
            }

            var seen = new bool[10];
            for (int i = 0; i < bridges.Length; i++)
            {
                BodyJointServoBridge bridge = bridges[i];
                if (bridge == null || bridge.ServoId < 0 || bridge.ServoId > 9)
                {
                    reason = "Bridge reference or Servo ID is invalid.";
                    return false;
                }
                if (seen[bridge.ServoId])
                {
                    reason = "Duplicate Servo ID " + bridge.ServoId;
                    return false;
                }
                seen[bridge.ServoId] = true;
            }

            reason = string.Empty;
            return true;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            bool contentVisible =
                PhysicalGearPublicPanelLayout.IsContentVisible(
                    PhysicalGearPublicPanelSide.Servo,
                    expanded
                );
            float width = PhysicalGearPublicPanelLayout.ResolveAreaWidth(
                contentVisible,
                panelWidth
            );
            float x = PhysicalGearPublicPanelLayout.ResolveX(
                PhysicalGearPublicPanelSide.Servo,
                width
            );
            PhysicalGearPublicPanelLayout.VerticalLayout layout =
                PhysicalGearPublicPanelLayout.ResolveServoVerticalLayoutAt(
                    Screen.height
                );
            layout = PhysicalGearPublicPanelLayout.ApplyRequiredHeaderHeight(
                layout,
                CalculateRequiredHeaderHeight(width - 16f)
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
                DrawOverallState();
                DrawControls();
                DrawAxisTable(Mathf.Max(220f, Screen.height));
                DrawMonitorFooter();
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
            DrawOverallState();
            DrawControls();
            GUILayout.EndArea();

            GUILayout.BeginArea(bodyRect);
            DrawAxisTable(layout.BodyHeight);
            GUILayout.EndArea();

            GUILayout.BeginArea(footerRect);
            DrawMonitorFooter();
            GUILayout.EndArea();
        }

        private void DrawPanelToggle(bool contentVisible)
        {
            if (!GUILayout.Button(
                    (contentVisible ? "▼ " : "▶ ") + "Servo Monitor",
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
                    PhysicalGearPublicPanelSide.Servo
                );
            }
        }

        private void DrawOverallState()
        {
            DrawSerialConnectionControls();

            bool connected = commandCoordinator != null &&
                commandCoordinator.IsConnected;
            string outputState = GetUnifiedOutputState();
            string testState = outputController != null &&
                outputController.SingleServoTestBridge != null
                    ? "ACTIVE ID=" +
                      outputController.SingleServoTestBridge.ServoId
                    : "OFF";

            GUIStyle style = GetWrappedLabelStyle();
            GUILayout.Label(BuildConnectionStatusText(connected, outputState), style);
            if (outputController != null)
            {
                GUILayout.Label(BuildStartupSynchronizationText(), style);
                GUILayout.Label(
                    "Auto startup: " +
                    FormatStartupAutoEnableState(
                        outputController.StartupAutoEnableState
                    ),
                    style
                );
            }
            GUILayout.Label("Servo Test Mode: " + testState, style);

            string errors = BuildErrorSummary();
            GUILayout.Label(string.IsNullOrEmpty(errors)
                ? "Configuration: OK"
                : "Configuration ERROR: " + errors, style);
            GUILayout.Label("Operation: " + operationStatus, style);
        }

        private void DrawSerialConnectionControls()
        {
            GUIStyle style = GetWrappedLabelStyle();
            GUILayout.Label("Physical Gear - Serial Connection");

            bool connectionActive = manualSerialConnection != null &&
                manualSerialConnection.ManualConnectionState !=
                    ManualSerialConnectionState.Disconnected &&
                manualSerialConnection.ManualConnectionState !=
                    ManualSerialConnectionState.Failed;

            GUILayout.BeginHorizontal();
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && !connectionActive &&
                availableComPorts.Length > 0;
            string selectionText = string.IsNullOrEmpty(SelectedComPort)
                ? "COM Port: 選択してください ▼"
                : "COM Port: " + SelectedComPort + " ▼";
            if (GUILayout.Button(selectionText, GUILayout.Height(26f)))
            {
                showComPortList = !showComPortList;
            }
            GUI.enabled = previousEnabled && !connectionActive;
            if (GUILayout.Button("更新", GUILayout.Width(64f), GUILayout.Height(26f)))
            {
                RefreshComPorts();
            }
            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();

            if (showComPortList)
            {
                for (int i = 0; i < availableComPorts.Length; i++)
                {
                    string port = availableComPorts[i];
                    if (GUILayout.Button(port, GUILayout.Height(24f)))
                    {
                        SelectComPort(port);
                    }
                }
            }

            GUILayout.Label("Baud Rate: 115200", style);
            GUILayout.BeginHorizontal();
            GUI.enabled = previousEnabled && !connectionActive &&
                !string.IsNullOrEmpty(SelectedComPort);
            if (GUILayout.Button("接続", GUILayout.Height(28f)))
            {
                RequestSerialConnect();
            }
            GUI.enabled = previousEnabled && connectionActive;
            if (GUILayout.Button("切断", GUILayout.Height(28f)))
            {
                RequestSerialDisconnect();
            }
            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();

            GUILayout.Label(
                "状態: " + BuildManualConnectionStatusText(),
                style
            );
            if (!string.IsNullOrEmpty(comPortListStatus))
            {
                GUILayout.Label(comPortListStatus, style);
            }
        }

        private void DrawControls()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("全軸送信 ON", GUILayout.Height(30f)))
            {
                RequestEnableAll();
            }
            if (GUILayout.Button("全軸送信 OFF", GUILayout.Height(30f)))
            {
                RequestDisableAll();
            }
            if (GUILayout.Button("Emergency Stop", GUILayout.Height(30f)))
            {
                RequestEmergencyStop();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(
                "OFFは通常送信の停止です。サーボ電源OFFではありません。" +
                " EmergencyはこのUIから解除しません。",
                GetWrappedLabelStyle()
            );
        }

        public float CalculateRequiredHeaderHeight(
            float contentWidth,
            string operationOverride = null)
        {
            float width = Mathf.Max(120f, contentWidth);
            GUIStyle style = GetWrappedLabelStyle();
            float height = 28f + 4f;
            height += CalculateSerialConnectionHeight(width, style);
            string outputState = GetUnifiedOutputState();
            bool connected = commandCoordinator != null &&
                commandCoordinator.IsConnected;

            height += style.CalcHeight(
                new GUIContent(BuildConnectionStatusText(connected, outputState)),
                width
            );
            if (outputController != null)
            {
                height += style.CalcHeight(
                    new GUIContent(BuildStartupSynchronizationText()),
                    width
                );
                height += style.CalcHeight(
                    new GUIContent(
                        "Auto startup: " +
                        FormatStartupAutoEnableState(
                            outputController.StartupAutoEnableState
                        )
                    ),
                    width
                );
            }
            height += style.CalcHeight(
                new GUIContent("Servo Test Mode: " + GetServoTestState()),
                width
            );

            string errors = BuildErrorSummary();
            height += style.CalcHeight(
                new GUIContent(string.IsNullOrEmpty(errors)
                    ? "Configuration: OK"
                    : "Configuration ERROR: " + errors),
                width
            );
            height += style.CalcHeight(
                new GUIContent(
                    "Operation: " +
                    (operationOverride ?? operationStatus)
                ),
                width
            );
            height += 34f;
            height += style.CalcHeight(
                new GUIContent(
                    "OFFは通常送信の停止です。サーボ電源OFFではありません。" +
                    " EmergencyはこのUIから解除しません。"
                ),
                width
            );
            return height + 12f;
        }

        private float CalculateSerialConnectionHeight(
            float width,
            GUIStyle style)
        {
            float height = 22f + 30f + 20f + 32f;
            height += style.CalcHeight(
                new GUIContent(
                    "状態: " + BuildManualConnectionStatusText()
                ),
                width
            );
            if (!string.IsNullOrEmpty(comPortListStatus))
            {
                height += style.CalcHeight(
                    new GUIContent(comPortListStatus),
                    width
                );
            }
            if (showComPortList)
            {
                height += availableComPorts.Length * 26f;
            }
            return height + 8f;
        }

        private string BuildManualConnectionStatusText()
        {
            if (manualSerialConnection == null)
            {
                return "未接続（Serial接続コンポーネントなし）";
            }

            switch (manualSerialConnection.ManualConnectionState)
            {
                case ManualSerialConnectionState.Connecting:
                    return "接続中";
                case ManualSerialConnectionState.WaitingForFirmware:
                    return "通信準備待ち";
                case ManualSerialConnectionState.Ready:
                    if (outputController != null &&
                        (outputController.State == ServoOutputState.Arming ||
                         outputController.NeckState == ServoOutputState.Arming))
                    {
                        return "初期同期中";
                    }
                    if (outputController != null &&
                        outputController.State == ServoOutputState.Armed &&
                        outputController.NeckState == ServoOutputState.Armed)
                    {
                        return "接続完了・サーボ出力ON";
                    }
                    return "接続完了・サーボ出力OFF";
                case ManualSerialConnectionState.Failed:
                    return "接続失敗: " +
                        manualSerialConnection.LastConnectionError;
                default:
                    return userDisconnected ? "切断" : "未接続";
            }
        }

        private GUIStyle GetWrappedLabelStyle()
        {
            if (wrappedLabelStyle == null)
            {
                wrappedLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    wordWrap = true,
                    clipping = TextClipping.Overflow
                };
            }
            return wrappedLabelStyle;
        }

        private string BuildConnectionStatusText(
            bool connected,
            string outputState)
        {
            return
                $"COM: {(connected ? "CONNECTED" : "DISCONNECTED")}   " +
                $"All normal output: {outputState}   " +
                $"Emergency: {(outputController != null && outputController.IsEmergencyActive ? "ACTIVE" : "CLEAR")}";
        }

        private string BuildStartupSynchronizationText()
        {
            return outputController == null
                ? "Startup sync: controller missing"
                : "Startup readiness: " +
                  (outputController.IsStartupCommunicationReady
                      ? "READY"
                      : "WAITING") +
                  " (" +
                  outputController.StartupCommunicationReadinessDetail +
                  ")\nStartup sync: Body=" +
                  outputController.StartupSynchronizationPhase + " " +
                  outputController.StartupSynchronizationDispatchedCount +
                  "/" + outputController.StartupSynchronizationRequiredCount +
                  "  Neck=" +
                  outputController.NeckStartupSynchronizationPhase + " " +
                  outputController.NeckStartupSynchronizationDispatchedCount +
                  "/" + outputController.NeckStartupSynchronizationRequiredCount +
                  " (command dispatch / estimated settle only; physical " +
                  "angle feedback unavailable)";
        }

        private string GetServoTestState()
        {
            return outputController != null &&
                outputController.SingleServoTestBridge != null
                    ? "ACTIVE ID=" +
                      outputController.SingleServoTestBridge.ServoId
                    : "OFF";
        }

        private static string FormatStartupAutoEnableState(
            ServoStartupAutoEnableState state)
        {
            switch (state)
            {
                case ServoStartupAutoEnableState.WaitingForConnection:
                    return "接続／ファームウェア準備待ち";
                case ServoStartupAutoEnableState.StartupSynchronizing:
                    return "起動同期中";
                case ServoStartupAutoEnableState.OutputOn:
                    return "出力ON";
                case ServoStartupAutoEnableState.OutputOff:
                    return "出力OFF";
                case ServoStartupAutoEnableState.Suppressed:
                    return "自動復帰停止";
                case ServoStartupAutoEnableState.Fault:
                    return "異常";
                default:
                    return "自動有効化OFF";
            }
        }

        private void DrawAxisTable(float availableHeight)
        {
            GUILayout.Space(4f);
            scroll = PhysicalGearPublicPanelLayout.BeginListScrollView(
                scroll,
                Mathf.Max(60f, availableHeight - 4f)
            );
            for (int id = 0; id < 10; id++)
            {
                TryGetAxisSnapshot(id, out AxisSnapshot value);
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    $"ID {id}  {value.JointName}",
                    GUILayout.Width(150f)
                );
                GUILayout.FlexibleSpace();
                GUILayout.Label(value.HasError
                    ? value.OutputState + ": " + value.Error
                    : value.OutputState);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    "VBody " +
                    value.AppliedAngle.ToString("+0.0;-0.0;0.0") + "°"
                );
                GUILayout.Label(
                    "Cmd " +
                    value.ServoCommandAngleDegrees.ToString("0.0") +
                    "° (換算)"
                );
                GUILayout.Label(
                    "PWM " + value.PlannedPulseMicroseconds + " µs" +
                    (value.IsPulseClamped ? " CLAMP" : string.Empty)
                );
                GUILayout.Label(
                    "Sent " +
                    (value.HasLastDispatchedPulse
                        ? value.LastDispatchedPulseMicroseconds + " µs"
                        : "—")
                );
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
        }

        private static void DrawMonitorFooter()
        {
            GUILayout.Label(
                "Servo angle is a pulse-equivalent command angle; it is not measured motion. " +
                "Last dispatched means the existing coordinator called its selected sender."
            );
        }

        private string GetUnifiedOutputState()
        {
            if (outputController == null)
            {
                return "ERROR";
            }
            if (outputController.State == ServoOutputState.Fault ||
                outputController.NeckState == ServoOutputState.Fault)
            {
                return "FAULT / OFF";
            }
            if (outputController.State == ServoOutputState.Arming ||
                outputController.NeckState == ServoOutputState.Arming)
            {
                return "ENABLING";
            }
            return outputController.IsUnifiedTenAxisOutputMode &&
                   outputController.State == ServoOutputState.Armed &&
                   outputController.NeckState == ServoOutputState.Armed
                ? "ON"
                : "OFF";
        }

        private string BuildErrorSummary()
        {
            if (outputController == null || commandCoordinator == null)
            {
                return "monitor references missing";
            }
            if (!HasExactlyTenConfiguredBridges(out string bridgeError))
            {
                return bridgeError;
            }

            for (int id = 0; id < 10; id++)
            {
                BodyJointServoBridge bridge = FindBridge(id);
                if (!bridge.ValidateNormalConversionConfiguration(
                        out string reason))
                {
                    return "ID" + id + " " + reason;
                }
            }
            return string.Empty;
        }

        private BodyJointServoBridge FindBridge(int servoId)
        {
            if (bridges == null)
            {
                return null;
            }
            for (int i = 0; i < bridges.Length; i++)
            {
                BodyJointServoBridge bridge = bridges[i];
                if (bridge != null && bridge.ServoId == servoId)
                {
                    return bridge;
                }
            }
            return null;
        }
    }
}
