// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public - isolated fake sender for editor regression.

using System;
using System.Collections.Generic;
using SalieriAI.Body.Command;
using UnityEngine;

namespace PhysicalGearPublic.Runtime
{
    public sealed class TenAxisFakeBodySender :
        MonoBehaviour,
        IBodyCommandSender,
        IServoPulseWidthSender,
        IConnectionStateProvider,
        IServoStartupReadinessProvider,
        IManualSerialConnection
    {
        private readonly Dictionary<int, int> angleCounts =
            new Dictionary<int, int>();
        private readonly Dictionary<int, int> pulseCounts =
            new Dictionary<int, int>();
        private readonly Dictionary<int, int> lastPulseValues =
            new Dictionary<int, int>();

        [SerializeField] private bool connected = true;
        [SerializeField] private bool servoStartupReady = true;
        private string[] availablePortNames = { "COM3", "COM7", "COM12" };
        private string selectedPortName = string.Empty;
        private string lastConnectionError = string.Empty;
        private bool failNextConnect;

        public bool IsConnected => connected;
        public bool IsServoStartupReady => connected && servoStartupReady;
        public string ServoStartupReadinessDetail => !connected
            ? "transport_disconnected"
            : servoStartupReady
                ? "fake_sender_ready"
                : "fake_sender_not_ready";
        public ManualSerialConnectionState ManualConnectionState => connected
            ? servoStartupReady
                ? ManualSerialConnectionState.Ready
                : ManualSerialConnectionState.WaitingForFirmware
            : string.IsNullOrEmpty(lastConnectionError)
                ? ManualSerialConnectionState.Disconnected
                : ManualSerialConnectionState.Failed;
        public string SelectedPortName => selectedPortName;
        public int SelectedBaudRate => 115200;
        public string LastConnectionError => lastConnectionError;
        public event Action<bool> ConnectionStateChanged;

        public int TotalAngleCount { get; private set; }
        public int TotalPulseCount { get; private set; }

        public int GetAngleCount(int id) =>
            angleCounts.TryGetValue(id, out int value) ? value : 0;

        public int GetPulseCount(int id) =>
            pulseCounts.TryGetValue(id, out int value) ? value : 0;

        public bool TryGetLastPulse(int id, out int pulse) =>
            lastPulseValues.TryGetValue(id, out pulse);

        public void SetConnected(bool value)
        {
            if (connected == value)
            {
                return;
            }
            connected = value;
            ConnectionStateChanged?.Invoke(value);
        }

        public void SetServoStartupReady(bool value)
        {
            servoStartupReady = value;
        }

        public void SetAvailablePortNames(params string[] values)
        {
            availablePortNames = values == null
                ? Array.Empty<string>()
                : (string[])values.Clone();
        }

        public void SetFailNextConnect(bool value)
        {
            failNextConnect = value;
        }

        public bool TryGetAvailablePortNames(
            out string[] portNames,
            out string error)
        {
            portNames = (string[])availablePortNames.Clone();
            error = string.Empty;
            return true;
        }

        public bool TryConnectManual(
            string requestedPortName,
            int selectedBaudRate,
            out string error)
        {
            if (failNextConnect)
            {
                failNextConnect = false;
                error = "fake_connect_failure";
                lastConnectionError = error;
                SetConnected(false);
                return false;
            }

            bool exists = false;
            for (int i = 0; i < availablePortNames.Length; i++)
            {
                if (string.Equals(
                        availablePortNames[i],
                        requestedPortName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    requestedPortName = availablePortNames[i];
                    exists = true;
                    break;
                }
            }

            if (!exists || selectedBaudRate != 115200)
            {
                error = !exists
                    ? "fake_port_not_found"
                    : "fake_invalid_baud";
                lastConnectionError = error;
                SetConnected(false);
                return false;
            }

            selectedPortName = requestedPortName;
            lastConnectionError = string.Empty;
            servoStartupReady = false;
            SetConnected(true);
            error = string.Empty;
            return true;
        }

        public void DisconnectManual()
        {
            lastConnectionError = string.Empty;
            servoStartupReady = false;
            SetConnected(false);
        }

        public void SendServo(int servoIndex, int angle)
        {
            TotalAngleCount++;
            angleCounts[servoIndex] = GetAngleCount(servoIndex) + 1;
        }

        public void SendServoPulseWidth(
            int servoIndex,
            int pulseWidthMicroseconds)
        {
            TotalPulseCount++;
            pulseCounts[servoIndex] = GetPulseCount(servoIndex) + 1;
            lastPulseValues[servoIndex] = pulseWidthMicroseconds;
        }

        public void SendRawCommand(string command)
        {
        }
    }
}
