# CapchunScreen インフォグラフィック

この画像は目的・背景の見直し前の機能紹介です。現行の紹介画像は[目的と活用のインフォグラフィック](capchunscreen-purpose-20261024.md)を参照してください。

2026年10月24日作成。READMEの機能を紹介するイラストで、実画面のスクリーンショットではありません。2026年11月16日に、組み込み画像編集でタイトルをCapchunScreenに変更しました。

- 完成版: [16:9 SVG（1920×1080）](capchunscreen-infographic-16x9-20261024.svg)
- 画像生成出力: [PNG](capchunscreen-infographic-20261024.png)（1672×941）。生成ツールが指定寸法を丸めるため、SVGの16:9キャンバス内に縦横比を保って埋め込んだ。PNGの内容自体は加工していない。
- 方式: imagegenスキル、組み込み画像生成ツール。外部API・CLIは不使用。
- 確認: 日本語表記、機能と前提条件、画像の欠け、SVGの寸法と埋め込みデータを確認。製品コードの変更はないためビルド・GUIテストは対象外。
- アイコン案の採用判断は含まない。

## 生成時のプロンプト（製品名は現行表記）

```text
Use case: infographic-diagram
Create ONE polished Japanese product infographic for the Windows desktop application CapchunScreen.
Canvas must be exactly 16:9 landscape, 2560 x 1440 pixels. Entire composition has comfortable safe margins.
Visual style: crisp premium editorial infographic, light ivory background, dark navy typography, cyan and teal interface accents, small coral-red recording dots, refined flat vector-style illustrations rendered as a finished raster artwork. Restrained shadows, strong hierarchy, beautiful legible Japanese sans-serif type. Plenty of whitespace. Professional software feature overview; no photorealistic laptop or people.
Main title at top left, exact: "CapchunScreen"
Large subtitle below, exact: "画面を録る。操作を残す。映像を並べる。"
Small category label: "Windows画面録画ツール"

Design a visually rich and clear 3-stage horizontal story across the center:
"1 選ぶ" with monitor/window thumbnails and cursor selecting a thumbnail,
"2 録る" with a large conceptual desktop app window showing a stylized landscape scene, small red recording dot and timeline,
"3 活用する" with a TSV table, virtual camera broadcast and tiled video playback screens.
Connect these stages with thin directional arrows. This is a conceptual illustration, not an exact app screenshot. Do not invent app UI controls with tiny unreadable labels.

Below the visual story place six spacious feature cards in a 3-column x 2-row grid. Each card has a distinctive simple icon, the EXACT heading and one supporting line:
1. Heading "サムネイルで対象選択"
   Line "モニター・ウィンドウを選ぶと自動プレビュー"
2. Heading "対象ウィンドウだけを録画"
   Line "MP4 / MKV・15 / 30 / 60 FPS"
3. Heading "操作履歴をTSVへ保存"
   Line "クリック・ホイール・ショートカットを個別設定"
4. Heading "独立プレビュー"
   Line "20px単位で移動・ダブルクリックで全画面"
5. Heading "仮想カメラへ出力"
   Line "Unity Captureで配信アプリへ"
6. Heading "最大16本を同時再生"
   Line "各動画の現在位置から再生して比較"

At bottom, a slim accent strip with keyboard keycaps and a folder icon, exact text:
"録画開始・停止  Ctrl + Shift + F9"
"保存後はフォルダーをすぐ開ける"
Small but readable footer, exact:
"Windows 11 x64 ｜ FFmpeg別途 ｜ 仮想カメラにはUnity Captureが必要"
"音声録音・動画編集は対象外"

All Japanese copy must be rendered accurately and fully readable, no filler text, no repeated feature cards, no extraneous claims or badges. Use only specified text. No official app logo, no bird mascot, no KotorinToys icon, no YouTube logo, no watermark. Prioritize clear Japanese typography and elegant coherent composition.
```

## 寸法修正依頼のプロンプト

ツールには下記の修正も依頼したが、出力寸法は1672×941だったため、完成版はSVGキャンバスで16:9を保証した。

```text
Edit only the canvas dimensions of this infographic: output an EXACT 16:9 raster image, specifically 1536 pixels wide and 864 pixels high. The source is 1672 x 941 and is slightly off 16:9. Preserve all composition, illustrations, Japanese text, colors and layout without any content change. Rescale uniformly as needed and adjust the tiny outer ivory margin to reach the EXACT 1536 x 864 dimensions. This is a technical size correction only. Do not reword, add, remove or redraw any feature.
```

