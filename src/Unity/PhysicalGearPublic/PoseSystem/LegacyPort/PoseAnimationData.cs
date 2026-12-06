// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Legacy AibouMaker2 sequence format.
using System;

[Serializable]
public sealed class PoseFrame
{
    public string poseFile;
    public float duration = 1f;
}

[Serializable]
public sealed class PoseAnimationData
{
    public bool loop = true;
    public PoseFrame[] sequence = Array.Empty<PoseFrame>();
}
