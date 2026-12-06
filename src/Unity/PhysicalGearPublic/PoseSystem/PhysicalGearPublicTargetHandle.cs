// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using UnityEngine;

namespace PhysicalGearPublic.PoseSystem
{
    /// <summary>
    /// Colours a Game-view IK target handle without creating per-target
    /// material assets. The controlled target is the parent transform; this
    /// visual child may be hidden without disabling pose recording/playback.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class PhysicalGearPublicTargetHandle : MonoBehaviour
    {
        [SerializeField] private string targetLabel;
        [SerializeField] private Color color = Color.cyan;

        private Renderer targetRenderer;
        private MaterialPropertyBlock propertyBlock;

        public string TargetLabel => targetLabel;
        public Color Color => color;

        private void OnEnable()
        {
            ApplyColor();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplyColor();
        }
#endif

        private void ApplyColor()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<Renderer>();
            }

            if (targetRenderer == null)
            {
                return;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_Color", color);
            propertyBlock.SetColor("_BaseColor", color);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
