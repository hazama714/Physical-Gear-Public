// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public
// Minimal compatibility gate used to keep the collected physical-body sources
// independent from Project Salieri AI VRM, AI, and production runtime classes.
namespace SalieriAI.Runtime
{
    public static class PCEditorModeController
    {
        public static bool IsOptionalRuntimeLogEnabled(bool localEnabled)
        {
            return localEnabled;
        }
    }
}