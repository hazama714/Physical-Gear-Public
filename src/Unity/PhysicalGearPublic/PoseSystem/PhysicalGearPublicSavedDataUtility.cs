// Copyright (c) 2026 Studio Hazama 714
// Licensed under Physical Gear Public License v1.0
// SPDX-License-Identifier: LicenseRef-Physical-Gear-Public-1.0
// See Licenses/Physical-Gear-Public-License-1.0-JA.txt in the distribution.
using System;
using System.Collections.Generic;
using System.IO;

namespace PhysicalGearPublic.PoseSystem
{
    /// <summary>
    /// Shared filename and managed-path policy for public Pose/Motion JSON.
    /// Japanese names are preserved. Invalid, reserved, empty and duplicate
    /// names are rejected rather than silently rewritten or overwritten.
    /// </summary>
    public static class PhysicalGearPublicSavedDataUtility
    {
        private static readonly HashSet<string> ReservedWindowsNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CON", "PRN", "AUX", "NUL",
                "COM1", "COM2", "COM3", "COM4", "COM5",
                "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5",
                "LPT6", "LPT7", "LPT8", "LPT9"
            };

        public static bool TryCreateNamedJsonPath(
            string managedFolder,
            string requestedName,
            out string fullPath,
            out string error)
        {
            fullPath = string.Empty;
            if (!TryValidateDisplayName(requestedName, out string name, out error))
            {
                return false;
            }

            Directory.CreateDirectory(managedFolder);
            fullPath = Path.Combine(managedFolder, name + ".json");
            if (!TryValidateManagedJsonPath(
                    managedFolder,
                    Path.GetFileName(fullPath),
                    requireExisting: false,
                    out fullPath,
                    out error))
            {
                return false;
            }
            if (File.Exists(fullPath))
            {
                error = "同じ名前のデータが既に存在します: " + name;
                return false;
            }

            error = string.Empty;
            return true;
        }

        public static bool TryValidateDisplayName(
            string requestedName,
            out string normalizedName,
            out string error)
        {
            normalizedName = (requestedName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                error = "名前を入力してください。";
                return false;
            }
            if (normalizedName == "." || normalizedName == ".." ||
                normalizedName.EndsWith(".", StringComparison.Ordinal) ||
                normalizedName.EndsWith(" ", StringComparison.Ordinal))
            {
                error = "名前の末尾にピリオドまたは空白は使用できません。";
                return false;
            }
            if (normalizedName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                normalizedName.IndexOf(Path.DirectorySeparatorChar) >= 0 ||
                normalizedName.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
            {
                error = "名前にファイル名として使用できない文字が含まれています。";
                return false;
            }

            string reservedStem = normalizedName.Split('.')[0];
            if (ReservedWindowsNames.Contains(reservedStem))
            {
                error = "Windowsで予約された名前は使用できません: " +
                    normalizedName;
                return false;
            }
            if (normalizedName.Length > 100)
            {
                error = "名前は100文字以内にしてください。";
                return false;
            }

            error = string.Empty;
            return true;
        }

        public static bool TryValidateManagedJsonPath(
            string managedFolder,
            string fileName,
            bool requireExisting,
            out string fullPath,
            out string error)
        {
            fullPath = string.Empty;
            string safeFileName = Path.GetFileName(fileName ?? string.Empty);
            if (string.IsNullOrWhiteSpace(safeFileName) ||
                !safeFileName.Equals(fileName, StringComparison.Ordinal) ||
                !string.Equals(
                    Path.GetExtension(safeFileName),
                    ".json",
                    StringComparison.OrdinalIgnoreCase))
            {
                error = "管理対象のJSONファイル名ではありません。";
                return false;
            }

            string root = Path.GetFullPath(managedFolder)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            string candidate = Path.GetFullPath(Path.Combine(root, safeFileName));
            if (!candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                error = "管理フォルダ外のファイルは操作できません。";
                return false;
            }
            if (requireExisting && !File.Exists(candidate))
            {
                error = "ファイルが見つかりません: " + safeFileName;
                return false;
            }

            fullPath = candidate;
            error = string.Empty;
            return true;
        }

        public static string GetDisplayName(string fileName)
        {
            return Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
        }
    }
}
