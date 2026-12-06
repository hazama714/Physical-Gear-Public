// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// Physical Gear Public
// Connects two VBody logical joint constraints to the existing NeckController.
// It performs no servo conversion and is disabled by default through outputEnabled.
using SalieriAI.Body.Joint;
using UnityEngine;

namespace PhysicalGearPublic.Runtime
{
    [DefaultExecutionOrder(150)]
    public sealed class PhysicalGearPublicNeckJointBridge : MonoBehaviour
    {
        [SerializeField] private BodyJointConstraint yawJoint;
        [SerializeField] private BodyJointConstraint pitchJoint;
        [SerializeField] private NeckController neckController;
        [SerializeField] private bool outputEnabled;

        public bool OutputEnabled => outputEnabled;

        private void LateUpdate()
        {
            if (!outputEnabled || yawJoint == null || pitchJoint == null || neckController == null)
            {
                return;
            }

            neckController.LookAt(
                yawJoint.AppliedAngle,
                pitchJoint.AppliedAngle);
        }
    }
}