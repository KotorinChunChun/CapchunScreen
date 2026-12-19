# CapchunWindow v0.1.3 (beta)

録画対象が一覧から消えたときに別のウィンドウを誤って録画するのを防ぎ、保存直後に動画を確認できるようになりました。画面上の名称はCapchunScreenです。旧版と同じCapchunWindowの名前で配布します。[README](https://github.com/KotorinChunChun/CapchunScreen/blob/v0.1.3/README.md)

## ダウンロード

- `CapchunWindow-0.1.3-setup.exe` はWindows 11 x64用のインストーラーです。.NET 10ランタイムを同梱しています。録画と動画再生には別途、libx264対応のFFmpegが必要です。
- `CapchunWindow-SHA256SUMS.txt` でインストーラーのSHA-256を照合できます。
- `CapchunWindow-packages.json` はKotorinToysの管理用台帳です。

## インストール・更新

インストーラーを実行します。0.1.2をお使いの場合は録画を保存して終了し、同じ場所に上書きしてください。製品ID、EXE名、設定と録画の保存先を引き継ぎます。KotorinToysでは開発版の更新対象に表示されたときに更新できます。

[Microsoft Edgeでのダウンロード手順](https://github.com/KotorinChunChun/KotorinToys/blob/main/docs/github-release-download-edge.md)

## 署名と確認範囲

開発版（Pre-release）です。インストーラーは未署名です。公式配布元とSHA-256を確認してください。

マイク録音は初期状態でOFFです。合成音声で同期と異常時の処理を検証しました。実マイクの権限や切断時の挙動は未確認です。パスワード欄のキー記録を抑制しますが、画面の映像は保護されません。機密情報が映らない状態で録画してください。

## 主な変更

- 選んだ対象が消えた場合は、選び直すまで録画開始を無効にします。
- 保存先ボタンの左に「▶ 再生」を追加しました。保存した動画をその場で再生できます。
- Ctrl+Shift+F9が使えない場合は画面の停止ボタンを案内します。
- パスワード欄と保護の判定ができない欄ではキー名を記録・表示しないようにしました。
- 操作記録の設定一覧で、支援ツールからの照会による応答停止を改善しました。
- MP4／MKVに既定のマイク音声を付けられるようになりました。

[使い方](https://github.com/KotorinChunChun/CapchunScreen/blob/v0.1.3/docs/users-guide.md) · [不具合の報告](https://github.com/KotorinChunChun/CapchunScreen/issues)
