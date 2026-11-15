# CapchunScreenの目的と活用：インフォグラフィック

2026年10月24日作成。ユーザーから説明された目的・背景・用途を基準とした紹介画像です。2026年11月16日に、組み込み画像編集でタイトルをCapchunScreenに変更しました。READMEから参照しています。

- [16:9完成版SVG（1920×1080）](capchunscreen-purpose-16x9-20261024.svg)
- [生成PNG](capchunscreen-purpose-20261024.png)
- 組み込み画像生成ツールを使用（imagegenスキル）。PNGは1672×941のため、画像自体を加工せず、縦横比を保って16:9のSVGキャンバス内に埋め込んでいます。
- 中心テーマ：操作風景・時間軸に同期する入力イベント・記録の選別・手順の振り返り・動画マニュアル・AI向けコンテキスト。
- 仮想カメラと移植経緯は掲載していません。
- 字幕・再生速度・補足コメント・追加音声は、ChulipVideo側の編集・視聴機能として記載しています。
- 説明用の概念図であり、実際の画面やTSVの列構成を再現した画像ではありません。アプリ別の記録設定自動切替、操作の自動再実行、最適手順の自動判定は表していません。
- 日本語の表記、各テーマ、役割の帰属、画像の欠けを目視確認。SVGの寸法・埋め込み画像、READMEと比較資料のローカルリンク、差分も検査しました。文書・画像のみの変更で、製品ビルドやGUIテストは実施していません。

## 生成時のプロンプト（製品名は現行表記）

```text
Use case: infographic-diagram.
Create a completely new, polished JAPANESE product-purpose infographic for CapchunScreen. It must communicate WHY the tool exists and its workflow, not a generic list of screen-recording features.
Canvas: landscape EXACT 16:9, requested 1920 x 1080 pixels. Clean margins, all text legible.
Style: beautifully designed editorial technology infographic, warm white background, deep navy Japanese sans-serif type, teal/cyan arrows and highlights, warm amber accents for selected useful information. Crisp professional illustrated desktop UI diagrams, thin clean lines, rounded panels, generous whitespace, no photography, no people, no mascot, no invented official logo.

All on-image text must be Japanese verbatim from the copy below. The title at top is:
"CapchunScreen"
Large main message:
"操作を、再利用できる知識へ。"
Subtitle:
"操作風景と入力イベントを、同じ時間軸で記録する"

Main visual: one continuous logical horizontal workflow of THREE illustrated stages, large and immediately understandable:
1. Left stage heading "1 記録を選別"
   supporting exact copy "アプリ別のキー・マウス操作"
   second line "残す情報を事前に定義"
   Illustration: a clear settings checklist with some checked rows and some unchecked rows, keyboard keycaps and a mouse, filtering meaningful events. Not a list of files.
2. Center stage heading "2 操作風景を記録"
   supporting exact copy "設定作業・アプリ操作・サーバー設定"
   Illustration: a conceptual desktop app settings window and server terminal, a red recording dot, under them TWO parallel timeline tracks perfectly aligned by a vertical playhead: upper video filmstrip and lower clickable-event markers; label tracks exactly "動画" and "入力イベント". Add small labels "クリック" and "Ctrl + S" next to two event markers. Make synchronized time explicit.
3. Right stage heading "3 手順を振り返る"
   supporting exact copy "繰り返して比較・改善"
   second line "最適な手順を正として残す"
   Illustration: two playback windows with different procedure paths feeding into one selected approved checklist. No claims of automatic optimization or OS input replay.

Below main visual, two wide outcome panels with rich small illustrations, clearly branching from recorded data:
LEFT heading "動画マニュアル・手順書へ"
Text exact two lines:
"録画した映像を、そのまま説明に活用"
"ChulipVideoで編集・共有"
Small pill labels inside this panel:
"字幕" "再生速度" "補足コメント" "追加音声"
Illustrate a video manual player with caption band and a document. Beneath these labels write the small attribution:
"編集・視聴の機能はChulipVideo側"
RIGHT heading "AIへ正確なコンテキストを"
Text exact two lines:
"画面の変化と操作の対応を蓄積"
"操作ログを学習・分析・他ソフトへ再利用"
Illustrate a structured table headed "TSV", time-stamped event rows, reusable knowledge cards and a simple AI network, avoiding sci-fi robots.

Small footer with a folder/storage icon and exact copy:
"記録から活用までを効率化"
"動画は容量が大きくなりやすいため、範囲・時間・画質を選ぶ"

Strong priority hierarchy: purpose > event filtering > video/event time alignment > review and optimal procedure > video manual and AI reuse.
Never mention virtual camera, streaming, Unity Capture, Python, migration history, screen FPS/codec, product version, or other companion capture products.
Do not claim direct JSON/subtitle export or automatic whole-OS replay. Subtitle/voice/comment features must be visually attributed to ChulipVideo.
Do not write extra text or tiny filler labels. Japanese text must be spelled correctly and fit in its panel. No watermarks.
```
