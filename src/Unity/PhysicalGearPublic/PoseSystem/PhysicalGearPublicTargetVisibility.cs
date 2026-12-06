// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using System;
using UnityEngine;

namespace PhysicalGearPublic.PoseSystem
{
    /// <summary>
    /// Shows or hides only the six visual/interaction handles. The canonical
    /// IK target transforms remain active for Recorder, Player and Sequence.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhysicalGearPublicTargetVisibility : MonoBehaviour
    {
        [SerializeField] private GameObject[] handles = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] disabledHandles = Array.Empty<GameObject>();
        [SerializeField] private bool visible = true;

        public bool Visible => visible;
        public int HandleCount => handles != null ? handles.Length : 0;
        public int DisabledHandleCount => disabledHandles != null ? disabledHandles.Length : 0;

        private void Awake()
        {
            Apply();
        }

        public void SetVisible(bool value)
        {
            visible = value;
            Apply();
        }

        public void Toggle()
        {
            SetVisible(!visible);
        }

        private void Apply()
        {
            if (handles == null)
            {
                return;
            }

            foreach (GameObject handle in handles)
            {
                if (handle != null)
                {
                    handle.SetActive(visible);
                }
            }

            if (disabledHandles == null)
            {
                return;
            }

            foreach (GameObject handle in disabledHandles)
            {
                if (handle != null)
                {
                    // Body/RF/LF remain as future-compatible pose transforms,
                    // but their visual/interaction handles are never active.
                    handle.SetActive(false);
                }
            }
        }
    }
}
