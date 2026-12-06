# Physical Gear Public source

この src/ は、既存のBOOTH無料版とPhysical Gear Public開発フォルダから監査済みのソースだけを収録します。Unityプロジェクト一式や第三者アセットは含みません。

## Firmware

- Firmware/Arduino/Unified-U-P/ — PhysicalGear_Public作業フォルダにあった統合版です。#<ID> U<µs>の直接パルス幅コマンドと、後方互換の#<ID> P<degree>を実装します。受信範囲はUが500–2500 µs、Pが0–180°から600–2400 µsです。
- Firmware/Arduino/Legacy-P-v0.1.0-beta/ — BOOTH無料版v0.1.0-betaに同梱されたP方式スナップショットを無変更で収録しています。

共通ハードウェアはArduino Uno、PCA9685（I2C 0x40、50 Hz）、USB Serial 115200 bpsです。サーボIDとチャンネルは0→8、1→9、2→4、3→5、4→6、5→7、6→0、7→1、8→2、9→3です。ID 4と8は270°サーボ、他の8軸は180°です。

Arduino IDEでスケッチを開き、Arduino Unoを選択してビルド・書き込みます。必要なライブラリはAdafruit PWM Servo Driver Library 3.0.3とAdafruit BusIO 1.17.4です（Arduino IDE Library Managerから別途導入。ライブラリ本体は同梱しません）。

## Unity C# source

Unity/Assets/以下の27ファイルは、BOOTH無料版v0.1.0-betaのUnityPackageから抽出したPhysical Gear Public License対象ソースです。各ファイルはSOURCE_LICENSE_REPORT.csvの監査SHA-256と一致することを確認しています。現行開発フォルダの同名ソースとは内容が異なる場合があるため、このスナップショットをv0.1.0-beta時点のソースとして扱ってください。

## License and scope

各ファイルの著作権表示・SPDX表示を維持しています。ライセンスはファイル単位で異なります。Licenses/内の原文と各ソースのヘッダーを確認してください。ライセンス本文はこの公開に合わせて変更していません。

第三者素材・第三者ライブラリ、支援版限定STL（Hand.stl）、Unityプロジェクト全体、モデル・ビルド成果物はこのソース配置に含めません。既存のBOOTH無料版配布ZIPは変更していません。

## Validation status

SHA-256、ソース範囲、プロトコル記述を静的に確認しています。Arduino CLI/IDEによるコンパイル、Unityコンパイル、シリアル接続および実機サーボ動作は今回実施していません。
