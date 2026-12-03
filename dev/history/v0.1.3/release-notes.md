# CapchunWindow v0.1.3 (beta) 公開本文案

準備用の下書き。以下は本体v0.1.26と互換性のある未署名候補を選ぶ場合の案。実setupによる旧版からの上書きと公開経由の更新は未確認。署名検証用コピーは公開対象に含めていない。公開前に[実装報告](v0.1.3-imp.md)の残件を確認する。

---

操作記録でパスワード入力欄のキーを除外し、操作記録の設定一覧が支援ツールの探索で応答しなくなる問題を修正しました。必要なときだけマイク音声も録画できます。

[アプリの概要・使い方（README）](https://github.com/KotorinChunChun/CapchunScreen#readme)

## ダウンロード

Windows 11 x64向けのベータ版です。.NET 10.0.15を同梱します。録画・動画再生には別途、libx264対応のFFmpegが必要です。

- `CapchunWindow-0.1.3-setup.exe` — 新規導入・更新用のインストーラー
- `CapchunWindow-SHA256SUMS.txt` — ダウンロードしたファイルのSHA-256照合用
- `CapchunWindow-packages.json` — KotorinToysの配布照合用。通常の利用では開く必要はありません。

この互換候補のインストーラーは未署名です。GitHubのSource codeは開発者向けで、実行用パッケージではありません。

[Microsoft Edgeでのダウンロード手順（未署名のインストーラーを含む）](https://github.com/KotorinChunChun/KotorinToys/blob/main/docs/github-release-download-edge.md)

## インストール・更新

- 新規導入はsetupを実行します。
- v0.1.2から更新するときは録画や配信を停止してアプリを終了し、従来の導入先へ上書きします。設定・録画・TSVの保存先を変更する必要はありません。
- 配布名・EXE名・導入フォルダー名は、旧版とKotorinToysの識別互換性のためCapchunWindowを維持します。画面のアプリ名はCapchunScreenです。AppIdも引き継ぎます。
- KotorinToys v0.1.26の製品検出と管理IPC、隔離した更新調停を確認しています。公開配布物のオンライン更新確認は公開後の確認事項です。

## 確認範囲・制限

- 回帰377件、版の専用試験9件、専用窓のWGC録画とMP4・TSVの同期、実画面での開始・手動停止・保存・一覧・再生を確認しました。
- 架空のパスワード入力を使い、TSVと入力テストにキー名が残らないことを確認しました。入力欄が適切に識別されないアプリでは、録画前に入力の記録範囲を確認してください。画面に表示された文字や映像全体を自動匿名化する機能ではありません。
- 公式旧版EXEから候補EXEへの隔離更新試験を行いました。実setupによる正式導入の上書きと自動起動予約の保持は、現時点では未確認です。
- マイクは初期状態でOFFです。合成音の同期と異常系は自動試験済みですが、実マイクの権限・切断は未確認です。

## 主な変更

- パスワード欄と入力保護の判定ができない場合に、キー名を記録・表示しないようにしました。
- 約1900件の操作記録設定で、画面に表示中の行を支援ツールへ公開するようにしました。
- 対象の選択・プレビュー、サムネイル選択、録画と同名TSVの保存、動画再生を維持しています。
- マイク音声付きMP4／MKV録画を追加しました。映像・音声・TSVは同じ開始時刻を使います。
- 同梱ランタイムを.NET 10.0.15へ揃え、MIT LICENSEを同梱しました。

[使い方](https://github.com/KotorinChunChun/CapchunScreen/blob/main/docs/users-guide.md) · [不具合を報告](https://github.com/KotorinChunChun/CapchunScreen/issues)
