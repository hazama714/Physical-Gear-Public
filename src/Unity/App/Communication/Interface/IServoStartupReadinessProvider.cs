// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Project Salieri AI / Physical Gear Public
// Runtime-only readiness contract for the initial servo synchronization.

/// <summary>
/// Distinguishes an open transport from evidence that the device firmware is
/// actually running and able to participate in startup synchronization.
/// </summary>
public interface IServoStartupReadinessProvider
{
    bool IsServoStartupReady { get; }
    string ServoStartupReadinessDetail { get; }
}
