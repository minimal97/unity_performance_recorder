using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace PerformanceRecorder
{
    /// <summary>
    /// 可視化のカラーグラデーションに使用するメトリクス
    /// </summary>
    public enum VisualizationMetric
    {
        FPS,
        BatchCalls,
        SetPassCalls
    }

    /// <summary>
    /// パフォーマンスデータの可視化を管理するクラス
    /// </summary>
    public class PerformanceVisualizer
    {
        private PerformanceRecordingData loadedData;
        private bool isVisualizationEnabled = false;
        private float playbackTime = 0f;
        private bool isPlaying = false;
        private int currentSnapshotIndex = 0;

        // 可視化設定
        private Color pathColor = Color.cyan;
        private float pathLineWidth = 2f;
        private float pointSize = 0.3f;
        
        // 可視化設定
        private VisualizationMetric currentMetric = VisualizationMetric.FPS;
        
        // FPSグラデーション設定
        public float minFpsThreshold = 30f;  // 赤色になる最低FPS
        public float maxFpsThreshold = 60f;  // 緑色になる最高FPS
        
        // Batch Callsグラデーション設定
        public float minBatchThreshold = 50f;   // 緑色になる最低Batch
        public float maxBatchThreshold = 200f;  // 赤色になる最高Batch
        
        // SetPass Callsグラデーション設定
        public float minSetPassThreshold = 50f;   // 緑色になる最低SetPass
        public float maxSetPassThreshold = 200f;  // 赤色になる最高SetPass

        public bool IsVisualizationEnabled
        {
            get => isVisualizationEnabled;
            set => isVisualizationEnabled = value;
        }

        public bool IsPlaying
        {
            get => isPlaying;
            set => isPlaying = value;
        }

        public float PlaybackTime
        {
            get => playbackTime;
            set => playbackTime = Mathf.Clamp(value, 0f, loadedData != null ? loadedData.Duration : 0f);
        }

        public PerformanceRecordingData LoadedData => loadedData;

        public int CurrentSnapshotIndex => currentSnapshotIndex;
        
        public VisualizationMetric CurrentMetric
        {
            get => currentMetric;
            set => currentMetric = value;
        }

        /// <summary>
        /// データを読み込んで可視化を有効化
        /// </summary>
        public void LoadData(PerformanceRecordingData data)
        {
            loadedData = data;
            isVisualizationEnabled = data != null;
            playbackTime = 0f;
            isPlaying = false;
            currentSnapshotIndex = 0;

            if (data != null)
            {
                Debug.Log($"[Performance Visualizer] Loaded {data.Count} snapshots for visualization");
            }
        }

        /// <summary>
        /// 可視化をクリア
        /// </summary>
        public void ClearVisualization()
        {
            loadedData = null;
            isVisualizationEnabled = false;
            playbackTime = 0f;
            isPlaying = false;
            currentSnapshotIndex = 0;
        }

        /// <summary>
        /// Scene Viewに描画
        /// </summary>
        public void DrawSceneGUI(SceneView sceneView)
        {
            if (!isVisualizationEnabled || loadedData == null || loadedData.Count == 0)
                return;

            // カメラパスを描画
            DrawCameraPath();

            // 現在の再生位置のカメラを描画
            DrawCurrentCamera();
        }

        /// <summary>
        /// カメラの移動パスを描画
        /// </summary>
        private void DrawCameraPath()
        {
            if (loadedData.Count < 2) return;

            Handles.color = pathColor;

            // パス全体を線で描画
            for (int i = 0; i < loadedData.Count - 1; i++)
            {
                Vector3 start = loadedData.snapshots[i].cameraPosition;
                Vector3 end = loadedData.snapshots[i + 1].cameraPosition;
                Handles.DrawLine(start, end, pathLineWidth);
            }

            // 各ポイントに小さな球を描画（選択されたメトリクスに応じた色）
            for (int i = 0; i < loadedData.Count; i++)
            {
                Vector3 pos = loadedData.snapshots[i].cameraPosition;
                PerformanceSnapshot snapshot = loadedData.snapshots[i];
                
                // 選択されたメトリクスに応じた色を計算
                Color pointColor = GetMetricColor(snapshot);
                Handles.color = pointColor;
                
                Handles.SphereHandleCap(0, pos, Quaternion.identity, pointSize, EventType.Repaint);
            }
        }
        
        /// <summary>
        /// 選択されたメトリクスに応じた色を取得
        /// </summary>
        private Color GetMetricColor(PerformanceSnapshot snapshot)
        {
            switch (currentMetric)
            {
                case VisualizationMetric.FPS:
                    return GetGradientColor(snapshot.fps, minFpsThreshold, maxFpsThreshold, false);
                    
                case VisualizationMetric.BatchCalls:
                    return GetGradientColor(snapshot.batches, minBatchThreshold, maxBatchThreshold, true);
                    
                case VisualizationMetric.SetPassCalls:
                    return GetGradientColor(snapshot.setPassCalls, minSetPassThreshold, maxSetPassThreshold, true);
                    
                default:
                    return Color.yellow;
            }
        }
        
        /// <summary>
        /// 値に応じたグラデーションカラーを取得（赤→黄→緑）
        /// </summary>
        /// <param name="value">評価する値</param>
        /// <param name="minThreshold">最小閾値</param>
        /// <param name="maxThreshold">最大閾値</param>
        /// <param name="inverse">逆転フラグ（trueの場合、値が大きいほど赤くなる）</param>
        private Color GetGradientColor(float value, float minThreshold, float maxThreshold, bool inverse)
        {
            // 値を0-1の範囲に正規化
            float normalized = Mathf.Clamp01((value - minThreshold) / (maxThreshold - minThreshold));
            
            // inverseがtrueの場合は逆転（Batch/SetPassは値が大きいほど悪い）
            if (inverse)
            {
                normalized = 1f - normalized;
            }
            
            // 0.0 (悪い) → 赤
            // 0.5 (中程度) → 黄
            // 1.0 (良い) → 緑
            Color color;
            if (normalized < 0.5f)
            {
                // 赤から黄色へ
                color = Color.Lerp(Color.red, Color.yellow, normalized * 2f);
            }
            else
            {
                // 黄色から緑へ
                color = Color.Lerp(Color.yellow, Color.green, (normalized - 0.5f) * 2f);
            }
            
            return color;
        }

        /// <summary>
        /// 現在の再生位置のカメラを描画
        /// </summary>
        private void DrawCurrentCamera()
        {
            if (loadedData.Count == 0) return;

            // 現在の時間に最も近いスナップショットを取得
            currentSnapshotIndex = GetSnapshotIndexAtTime(playbackTime);
            if (currentSnapshotIndex < 0 || currentSnapshotIndex >= loadedData.Count)
                return;

            PerformanceSnapshot snapshot = loadedData.snapshots[currentSnapshotIndex];

            // カメラの位置と向きを描画
            Handles.color = Color.red;
            Vector3 pos = snapshot.cameraPosition;
            Quaternion rot = snapshot.cameraRotation;

            // カメラの向きを矢印で表示
            Vector3 forward = rot * Vector3.forward;
            Vector3 up = rot * Vector3.up;
            Vector3 right = rot * Vector3.right;

            Handles.ArrowHandleCap(0, pos, rot, 2f, EventType.Repaint);

            // カメラのフラスタムを簡易的に描画
            Handles.color = new Color(1f, 0f, 0f, 0.3f);
            Vector3 frustumEnd = pos + forward * 3f;
            Vector3 frustumTopLeft = frustumEnd + up * 1.5f - right * 2f;
            Vector3 frustumTopRight = frustumEnd + up * 1.5f + right * 2f;
            Vector3 frustumBottomLeft = frustumEnd - up * 1.5f - right * 2f;
            Vector3 frustumBottomRight = frustumEnd - up * 1.5f + right * 2f;

            Handles.DrawLine(pos, frustumTopLeft);
            Handles.DrawLine(pos, frustumTopRight);
            Handles.DrawLine(pos, frustumBottomLeft);
            Handles.DrawLine(pos, frustumBottomRight);

            Handles.DrawLine(frustumTopLeft, frustumTopRight);
            Handles.DrawLine(frustumTopRight, frustumBottomRight);
            Handles.DrawLine(frustumBottomRight, frustumBottomLeft);
            Handles.DrawLine(frustumBottomLeft, frustumTopLeft);
        }

        /// <summary>
        /// 指定時間に対応するスナップショットのインデックスを取得
        /// </summary>
        private int GetSnapshotIndexAtTime(float time)
        {
            if (loadedData == null || loadedData.Count == 0)
                return -1;

            for (int i = 0; i < loadedData.Count; i++)
            {
                if (loadedData.snapshots[i].timestamp >= time)
                    return i;
            }

            return loadedData.Count - 1;
        }

        /// <summary>
        /// 再生を更新
        /// </summary>
        public void UpdatePlayback(float deltaTime)
        {
            if (!isPlaying || loadedData == null || loadedData.Count == 0)
                return;

            playbackTime += deltaTime;

            // 終端に達したらループ
            if (playbackTime > loadedData.Duration)
            {
                playbackTime = 0f;
            }
        }

        /// <summary>
        /// 現在のスナップショットを取得
        /// </summary>
        public PerformanceSnapshot GetCurrentSnapshot()
        {
            if (loadedData == null || loadedData.Count == 0)
                return null;

            int index = GetSnapshotIndexAtTime(playbackTime);
            if (index >= 0 && index < loadedData.Count)
                return loadedData.snapshots[index];

            return null;
        }

        /// <summary>
        /// 統計情報を取得
        /// </summary>
        public void GetStatistics(out float avgFps, out float minFps, out float maxFps,
                                  out float avgSetPass, out float avgBatches)
        {
            avgFps = minFps = maxFps = avgSetPass = avgBatches = 0f;

            if (loadedData == null || loadedData.Count == 0)
                return;

            float totalFps = 0f;
            float totalSetPass = 0f;
            float totalBatches = 0f;
            minFps = float.MaxValue;
            maxFps = float.MinValue;

            foreach (var snapshot in loadedData.snapshots)
            {
                totalFps += snapshot.fps;
                totalSetPass += snapshot.setPassCalls;
                totalBatches += snapshot.batches;

                if (snapshot.fps < minFps) minFps = snapshot.fps;
                if (snapshot.fps > maxFps) maxFps = snapshot.fps;
            }

            int count = loadedData.Count;
            avgFps = totalFps / count;
            avgSetPass = totalSetPass / count;
            avgBatches = totalBatches / count;
        }
    }
}
