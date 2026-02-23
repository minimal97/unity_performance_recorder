# Performance Recorder for Unity

## 概要

`Performance Recorder` は、Unity 2022エディタの再生中にパフォーマンスデータを記録し、その結果を視覚的に分析するためのエディタ拡張機能です。

エディタ上でのカメラワークやパフォーマンスのボトルネックを特定し、最適化プロセスを支援することを目的としています。

## 主な機能

- **パフォーマンスデータの記録**: エディタの再生中に、以下のデータを定期的にキャプチャします。
  - カメラの位置と向き
  - FPS (Frames Per Second)
  - SetPass Calls
  - Batches
- **データのエクスポートとインポート**: 記録したデータをJSONファイルとして保存し、後から読み込んで分析できます。
- **Scene Viewでの可視化**: 読み込んだデータに基づき、カメラの移動パスや各記録ポイントをScene View上に3Dで表示します。
- **インタラクティブな再生**: タイムラインを操作して、記録したセッション中の任意の時点でのカメラの状態やパフォーマンス情報を確認できます。
- **統計とグラフ表示**: 記録データ全体の平均/最小/最大FPSや、レンダリング統計を分かりやすく表示します。

## インストール方法

1.  このリポジトリ（または提供されたファイル）をダウンロードします。
2.  Unityプロジェクトの `Assets` フォルダ内に `Editor` という名前のフォルダを作成します（既に存在する場合は不要です）。
3.  `Editor` フォルダの中に `PerformanceRecorder` というフォルダを作成します。
4.  以下のスクリプトファイルを、作成した `Assets/Editor/PerformanceRecorder` フォルダにコピーします。
    - `PerformanceRecorderWindow.cs`
    - `PerformanceRecorder.cs`
    - `PerformanceVisualizer.cs`
    - `PerformanceData.cs`

Unityエディタが自動的にスクリプトをコンパイルし、メニューに機能が追加されます。

## 使用方法

### 1. ウィンドウを開く

Unityエディタの上部メニューから `Window > Performance Recorder` を選択して、プラグインのウィンドウを開きます。

### 2. パフォーマンスを記録する

1.  **Recording Interval**: データを記録する間隔を秒単位で設定します（例: 0.1秒ごと）。
2.  Unityエディタを再生モードにします。
3.  `Start Recording` ボタンをクリックすると、データの記録が開始されます。
4.  記録を終了するには `Stop Recording` ボタンをクリックします。
5.  記録が終了したら `Save Data` ボタンをクリックし、記録データをJSONファイルとして保存します。ファイルはデフォルトで `Assets/PerformanceData` フォルダに保存されます。

### 3. 記録データを可視化する

1.  `Load Data File` ボタンをクリックし、分析したいJSONファイルを選択します。
2.  データが読み込まれると、Scene Viewにカメラの移動パスが自動的に表示されます。
3.  **可視化は、このデータ読み込みモードの時のみ有効になります。**

### 4. データを分析する

- **Playback Control**: タイムラインスライダーを動かして、特定の時点のカメラの状態（Scene View上の赤いカメラモデル）とパフォーマンス情報（ウィンドウ内の数値）を確認できます。`Play` ボタンでセッションを自動再生することも可能です。
- **Statistics**: 記録セッション全体のFPSやレンダリングに関する統計情報を確認できます。
- **Performance Graph**: FPSの推移をグラフで視覚的に確認できます。
- **Clear Visualization**: `Clear Visualization` ボタンを押すと、現在の可視化データがクリアされ、Scene Viewの表示も通常の状態に戻ります。

## ファイル構成

```
Assets/
  └─ Editor/
     └─ PerformanceRecorder/
        ├─ PerformanceRecorderWindow.cs  # メインのエディタウィンドウUI
        ├─ PerformanceRecorder.cs        # データの記録とファイルI/Oを管理
        ├─ PerformanceVisualizer.cs      # Scene Viewでの描画とデータ可視化を管理
        └─ PerformanceData.cs            # データ構造の定義
  └─ PerformanceData/                     # (自動生成) 記録されたJSONデータが保存される場所
```

## 注意事項

- このプラグインは **Unity 2022** のエディタ環境専用です。
- パフォーマンスの一部（SetPass Calls, Batches）は `UnityEditor.UnityStats` APIに依存しているため、ビルド後のアプリケーションでは動作しません。
- 大量のデータを長時間記録すると、エディタのパフォーマンスに影響を与える可能性があります。
