// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Legacy AibouMaker2 IK-target pose format, retained intentionally.
using System;
using UnityEngine;

[Serializable]
public sealed class BonePose
{
    public string name;
    public Vector3 position;
    public Quaternion rotation;
}

[Serializable]
public sealed class PoseWrapper
{
    public BonePose[] poses = Array.Empty<BonePose>();
}
