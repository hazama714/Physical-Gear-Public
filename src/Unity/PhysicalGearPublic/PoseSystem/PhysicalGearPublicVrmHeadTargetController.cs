// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using UnityEngine;

namespace PhysicalGearPublic.PoseSystem
{
    /// <summary>
    /// Minimal public-build adapter from the legacy Face_Setting target to
    /// Unity Humanoid LookAt. It intentionally has no attention/AI dependency.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PhysicalGearPublicVrmHeadTargetController : MonoBehaviour
    {
        [SerializeField] private Transform faceTarget;
        [SerializeField, Range(0f, 1f)] private float weight = 1f;
        [SerializeField, Range(0f, 1f)] private float headWeight = 0.9f;
        [SerializeField, Range(0f, 1f)] private float clampWeight = 0.2f;

        [Header("Control Source")]
        [Tooltip(
            "ON: Face target owns the final head LookAt pose. " +
            "OFF: Animator motion remains the final head pose for VBody retargeting."
        )]
        [SerializeField]
        private bool targetLookEnabled = true;

        public Transform FaceTarget => faceTarget;
        public bool TargetLookEnabled => targetLookEnabled;

        private Animator animator;

        public void SetTargetLookEnabled(bool enabled)
        {
            targetLookEnabled = enabled;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null || !animator.isHuman || faceTarget == null)
            {
                return;
            }

            if (!targetLookEnabled)
            {
                animator.SetLookAtWeight(0f);
                return;
            }

            // Unity's clampWeight approaches a fully clamped pose at 1.0.
            // The former hard-coded 0.6 substantially suppressed horizontal
            // head travel.  Keep a small natural clamp without changing the
            // target, VBody or mechanical sign conventions.
            animator.SetLookAtWeight(
                weight,
                0f,
                headWeight,
                0f,
                clampWeight
            );
            animator.SetLookAtPosition(faceTarget.position);
        }
    }
}
