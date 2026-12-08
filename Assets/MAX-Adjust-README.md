# MAX + Adjust UnityPackage

## 使い方

1. Unityの **Assets > Import Package > Custom Package...** から `MAX-8.6.5_Adjust-5.6.0-fixed2.unitypackage` を選び、すべてImportします。
2. AndroidのPackage Name／iOSのBundle Identifierを、自分のアプリの値に設定します。
3. Androidでは **Player > Other Settings > Application Entry Point** を **Activity** にしてビルドします。

MAX SDK KeyとAdjust App Tokenは、元プロジェクトの値を設定済みです。実機での起動時に両SDKを初期化します。
別アプリ用の値に変える場合は、**AppLovin > Integration Manager** と **Adjust > Settings** で変更してください。AdjustはProduction環境で動作します。

## 補足

- `fixed2`版は、`.meta`書式ミスと、Unity側とのAndroidXライブラリ重複を修正したものです。
- 旧版をImport済みの場合も、このパッケージをすべて選択して再Importしてください。旧同梱の共通ライブラリはビルド対象から外す設定で上書きします。Key／Tokenは元プロジェクトの値で上書きされます。更新後のビルドにはClean Buildを使ってください。
- Mac／Windows共通のインポート用ファイルです。iOSの最終ビルドにはMacとXcodeが必要です。
- Android／iOSのMAX・Adjust本体は同梱済みです。AndroidX・Google Play servicesなどの共通ライブラリはGradleが自動取得します。初回ビルドはインターネット接続が必要です。EDM4Uの別途インストールは不要です。
- 広告表示には、広告ユニットIDと表示処理の実装が別途必要です。Mediation AdapterとGoogle CMPは含めていません。
- すでにMAX／Adjustを導入済みの場合は、新規プロジェクトで試してください。SDK・ライブラリ・初期化処理の重複に注意してください。
- WindowsでのImport、Unityでのコンパイル、Android／iOS実機ビルドは未確認です。
