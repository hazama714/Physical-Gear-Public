// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// PoseFrameEntryUI.cs v1.1.0
// 2025-06-16T - 操作ボタン連携と値取得対応

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PoseFrameEntryUI : MonoBehaviour
{
    public TMP_Text fileNameText;
    public TMP_InputField durationInput;
    public Button btnUp;
    public Button btnDown;
    public Button btnRemove;

    private PoseSequenceBuilder builder;

    public void Setup(string fileName, PoseSequenceBuilder builder)
    {
        fileNameText.text = fileName;
        durationInput.text = "1.0";
        this.builder = builder;

        btnUp.onClick.AddListener(() => builder.MoveUp(this));
        btnDown.onClick.AddListener(() => builder.MoveDown(this));
        btnRemove.onClick.AddListener(() => builder.Remove(this));
    }

    public string GetFileName()
    {
        return fileNameText.text;
    }

    public float GetDuration()
    {
        if (float.TryParse(durationInput.text, out float val))
            return val;
        return 1.0f;
    }
}
