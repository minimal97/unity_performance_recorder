# Unity Performance Recorder Plugin 設計仕様

## 概要
Unity 2022エディタ用のパフォーマンス記録・可視化プラグイン

## 主要機能

### 1. データ記録機能
- **記録タイミング**: エディタ再生中のみ
- **記録間隔**: 設定可能（デフォルト: 0.1秒）
- **記録データ**:
  - カメラ位置 (Vector3)
  - カメラ回転 (Quaternion)
  - FPS (Frame Per Second)
  - SetPass Call数
  - Batch Call数
  - タイムスタンプ

### 2. データ保存形式
- **フォーマット**: JSON
- **保存先**: Assets/PerformanceData/
- **ファイル命名**: performance_YYYYMMDD_HHMMSS.json

### 3. データ可視化機能
- **表示モード**: ファイル読み込み時のみ
- **可視化要素**:
  - Scene Viewにカメラパスを3D線で表示
  - 各記録ポイントにギズモ表示
  - エディタウィンドウにグラフ表示（FPS、SetPass、Batch）
  - タイムライン再生機能

### 4. エディタUI
- **メインウィンドウ**: Window > Performance Recorder
- **機能**:
  - 記録開始/停止ボタン
  - データファイル読み込み
  - 可視化ON/OFF切り替え
  - タイムライン再生コントロール
  - グラフ表示エリア

## ファイル構成

```
Assets/
  Editor/
    PerformanceRecorder/
      PerformanceRecorderWindow.cs    # メインエディタウィンドウ
      PerformanceRecorder.cs          # データ記録システム
      PerformanceVisualizer.cs        # データ可視化システム
      PerformanceData.cs              # データ構造定義
  PerformanceData/                    # 記録データ保存先
```

## 技術仕様

### データ構造
```csharp
[Serializable]
public class PerformanceSnapshot
{
    public float timestamp;
    public Vector3 cameraPosition;
    public Quaternion cameraRotation;
    public float fps;
    public int setPassCalls;
    public int batches;
}

[Serializable]
public class PerformanceRecordingData
{
    public List<PerformanceSnapshot> snapshots;
    public string recordingDate;
    public string sceneName;
}
```

### 記録システム
- EditorApplication.update でフレーム更新をフック
- UnityStats API でパフォーマンスデータ取得
- メインカメラまたはScene Viewカメラから位置情報取得

### 可視化システム
- SceneView.duringSceneGui でScene View描画
- Handles API でカメラパス描画
- EditorGUILayout でグラフ描画
