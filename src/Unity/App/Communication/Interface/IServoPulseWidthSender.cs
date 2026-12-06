// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Project Salieri AI / Physical Gear Public
// Development-first direct pulse-width transport for servo calibration.

/// <summary>
/// Optional sender capability for a direct PCA9685 pulse-width command.
/// The value is already expressed in microseconds and must not pass through
/// the normal angle, inversion, offset, or clamp pipeline.
/// </summary>
public interface IServoPulseWidthSender
{
    void SendServoPulseWidth(
        int servoIndex,
        int pulseWidthMicroseconds
    );
}
