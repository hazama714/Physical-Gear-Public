// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using UnityEngine;

/// <summary>
/// AibouMaker2 Game-view target dragger, retained for Face/Body/Feet. The
/// visible handle is separate from the canonical pose target transform.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class DraggableTarget : MonoBehaviour
{
    [SerializeField] private Transform controlledTarget;
    [SerializeField] private IKPosePlayer posePlayer;
    [SerializeField] private PoseSequencePlayer sequencePlayer;

    private Camera mainCamera;
    private Vector3 offset;
    private float screenDepth;
    private bool dragging;

    private void Awake() => mainCamera = Camera.main;

    private void OnMouseDown()
    {
        if (IsPlaybackActive) return;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null || controlledTarget == null) return;

        screenDepth = mainCamera.WorldToScreenPoint(controlledTarget.position).z;
        offset = controlledTarget.position - GetMouseWorldPosition();
        dragging = true;
    }

    private void OnMouseDrag()
    {
        if (!dragging) return;
        if (IsPlaybackActive)
        {
            dragging = false;
            return;
        }
        controlledTarget.position = GetMouseWorldPosition() + offset;
    }

    private void OnMouseUp() => dragging = false;
    private void OnDisable() => dragging = false;

    private bool IsPlaybackActive =>
        (posePlayer != null && posePlayer.IsPlaying) ||
        (sequencePlayer != null && sequencePlayer.IsPlaying);

    private Vector3 GetMouseWorldPosition()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = screenDepth;
        return mainCamera.ScreenToWorldPoint(mouse);
    }
}
