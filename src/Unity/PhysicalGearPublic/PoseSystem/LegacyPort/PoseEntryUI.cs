// Copyright (c) 2026 Studio Hazama 714
// Derived from AibouMaker2 by Studio Hazama 714.
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
// PoseEntryUI.cs
// バージョン: v1.0.0
// 作成日: 2025-06-16T
// コメント: プレハブUI用エントリー。ファイル名表示と再生ボタンの動作を提供。

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PoseEntryUI : MonoBehaviour
{
    [Header("UI参照")]
    public TMP_Text fileNameText;   // ファイル名を表示するテキスト
    public Button playButton;       // 再生ボタン

    private string fullPath;                         // 実ファイルパス
    private System.Action<string> onPlay;            // 再生処理のコールバック

    /// <summary>
    /// 外部からエントリ内容と動作を設定する
    /// </summary>
    /// <param name="fileName">表示用ファイル名</param>
    /// <param name="fullPath">実ファイルパス</param>
    /// <param name="onPlayCallback">再生処理のコールバック</param>
    public void Setup(string fileName, string fullPath, System.Action<string> onPlayCallback)
    {
        this.fileNameText.text = fileName;
        this.fullPath = fullPath;
        this.onPlay = onPlayCallback;

        playButton.onClick.RemoveAllListeners();
        playButton.onClick.AddListener(() => onPlay?.Invoke(fullPath));
    }
}
