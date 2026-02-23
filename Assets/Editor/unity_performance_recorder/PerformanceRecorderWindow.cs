using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

namespace PerformanceRecorder
{
    /// <summary>
    /// パフォーマンスレコーダーのエディタウィンドウ
    /// </summary>
    public class PerformanceRecorderWindow : EditorWindow
    {
        private PerformanceRecorder recorder;
        private PerformanceVisualizer visualizer;

        // UI状態
        private float recordingInterval = 0.1f;
        private string loadedFilePath = "";
        private Vector2 scrollPosition;
        private bool showStatistics = true;
        private bool showGraph = true;

        // グラフ描画用
        private Texture2D graphTexture;
        private int graphWidth = 600;
        private int graphHeight = 200;

        [MenuItem("Window/Performance Recorder")]
        public static void ShowWindow()
        {
            PerformanceRecorderWindow window = GetWindow<PerformanceRecorderWindow>("Performance Recorder");
            window.minSize = new Vector2(650, 500);
        }

        private void OnEnable()
        {
            recorder = new PerformanceRecorder();
            visualizer = new PerformanceVisualizer();

            // エディタ更新イベントに登録
            EditorApplication.update += OnEditorUpdate;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            // イベント登録解除
            EditorApplication.update -= OnEditorUpdate;
            SceneView.duringSceneGui -= OnSceneGUI;

            // テクスチャ解放
            if (graphTexture != null)
            {
                DestroyImmediate(graphTexture);
            }
        }

        private void OnEditorUpdate()
        {
            // レコーダーの更新
            if (recorder != null && recorder.IsRecording)
            {
                recorder.Update();
                Repaint();
            }

            // ビジュアライザーの更新
            if (visualizer != null && visualizer.IsPlaying)
            {
                visualizer.UpdatePlayback(Time.deltaTime);
                SceneView.RepaintAll();
                Repaint();
            }
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (visualizer != null)
            {
                visualizer.DrawSceneGUI(sceneView);
            }
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            DrawRecordingSection();
            EditorGUILayout.Space(10);

            DrawVisualizationSection();
            EditorGUILayout.Space(10);

            if (visualizer.IsVisualizationEnabled)
            {
                DrawPlaybackSection();
                EditorGUILayout.Space(10);

                DrawStatisticsSection();
                EditorGUILayout.Space(10);

                DrawGraphSection();
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// 記録セクションのUI
        /// </summary>
        private void DrawRecordingSection()
        {
            EditorGUILayout.LabelField("Recording", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(recorder.IsRecording))
            {
                recordingInterval = EditorGUILayout.Slider("Recording Interval (s)", recordingInterval, 0.01f, 1f);
            }

            EditorGUILayout.BeginHorizontal();

            if (!recorder.IsRecording)
            {
                if (GUILayout.Button("Start Recording", GUILayout.Height(30)))
                {
                    recorder.RecordingInterval = recordingInterval;
                    recorder.StartRecording();
                }
            }
            else
            {
                if (GUILayout.Button("Stop Recording", GUILayout.Height(30)))
                {
                    recorder.StopRecording();
                }
            }

            using (new EditorGUI.DisabledScope(recorder.IsRecording || recorder.CurrentData == null || recorder.CurrentData.Count == 0))
            {
                if (GUILayout.Button("Save Data", GUILayout.Height(30)))
                {
                    string filepath = recorder.SaveToFile();
                    if (!string.IsNullOrEmpty(filepath))
                    {
                        EditorUtility.DisplayDialog("Success", $"Data saved to:\n{filepath}", "OK");
                    }
                }
            }

            EditorGUILayout.EndHorizontal();

            // 記録状態表示
            if (recorder.IsRecording)
            {
                EditorGUILayout.HelpBox($"Recording... ({recorder.CurrentData.Count} snapshots)", MessageType.Info);
            }
            else if (recorder.CurrentData != null && recorder.CurrentData.Count > 0)
            {
                EditorGUILayout.HelpBox($"Recording stopped. {recorder.CurrentData.Count} snapshots recorded.", MessageType.None);
            }
        }

        /// <summary>
        /// 可視化セクションのUI
        /// </summary>
        private void DrawVisualizationSection()
        {
            EditorGUILayout.LabelField("Visualization", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Load Data File", GUILayout.Height(30)))
            {
                string path = EditorUtility.OpenFilePanel("Load Performance Data", Path.Combine(Application.dataPath, "PerformanceData"), "json");
                if (!string.IsNullOrEmpty(path))
                {
                    PerformanceRecordingData data = PerformanceRecorder.LoadFromFile(path);
                    if (data != null)
                    {
                        visualizer.LoadData(data);
                        loadedFilePath = path;
                        SceneView.RepaintAll();
                    }
                }
            }

            using (new EditorGUI.DisabledScope(!visualizer.IsVisualizationEnabled))
            {
                if (GUILayout.Button("Clear Visualization", GUILayout.Height(30)))
                {
                    visualizer.ClearVisualization();
                    loadedFilePath = "";
                    SceneView.RepaintAll();
                }
            }

            EditorGUILayout.EndHorizontal();

            if (visualizer.IsVisualizationEnabled)
            {
                EditorGUILayout.HelpBox($"Loaded: {Path.GetFileName(loadedFilePath)}\nSnapshots: {visualizer.LoadedData.Count}", MessageType.Info);
                
                // 可視化メトリクスの選択
                EditorGUILayout.LabelField("Visualization Metric", EditorStyles.boldLabel);
                VisualizationMetric newMetric = (VisualizationMetric)EditorGUILayout.EnumPopup("Color by", visualizer.CurrentMetric);
                if (newMetric != visualizer.CurrentMetric)
                {
                    visualizer.CurrentMetric = newMetric;
                    SceneView.RepaintAll();
                }
                
                // 選択中のメトリクスに応じた閾値スライダー
                EditorGUILayout.Space(5);
                DrawThresholdSliders();
            }
            else
            {
                EditorGUILayout.HelpBox("No data loaded. Load a data file to visualize.", MessageType.None);
            }
        }

        /// <summary>
        /// 再生コントロールセクションのUI
        /// </summary>
        private void DrawPlaybackSection()
        {
            EditorGUILayout.LabelField("Playback Control", EditorStyles.boldLabel);

            // 再生/一時停止ボタン
            EditorGUILayout.BeginHorizontal();

            if (!visualizer.IsPlaying)
            {
                if (GUILayout.Button("▶ Play", GUILayout.Height(25)))
                {
                    visualizer.IsPlaying = true;
                }
            }
            else
            {
                if (GUILayout.Button("⏸ Pause", GUILayout.Height(25)))
                {
                    visualizer.IsPlaying = false;
                }
            }

            if (GUILayout.Button("⏹ Stop", GUILayout.Height(25)))
            {
                visualizer.IsPlaying = false;
                visualizer.PlaybackTime = 0f;
                SceneView.RepaintAll();
            }

            EditorGUILayout.EndHorizontal();

            // タイムラインスライダー
            float duration = visualizer.LoadedData.Duration;
            float newTime = EditorGUILayout.Slider("Time", visualizer.PlaybackTime, 0f, duration);
            if (newTime != visualizer.PlaybackTime)
            {
                visualizer.PlaybackTime = newTime;
                SceneView.RepaintAll();
            }

            // 現在のスナップショット情報
            PerformanceSnapshot currentSnapshot = visualizer.GetCurrentSnapshot();
            if (currentSnapshot != null)
            {
                EditorGUILayout.LabelField($"Current Snapshot: {visualizer.CurrentSnapshotIndex + 1} / {visualizer.LoadedData.Count}");
                EditorGUILayout.LabelField($"FPS: {currentSnapshot.fps:F1}");
                EditorGUILayout.LabelField($"SetPass Calls: {currentSnapshot.setPassCalls}");
                EditorGUILayout.LabelField($"Batches: {currentSnapshot.batches}");
            }
        }

        /// <summary>
        /// 統計情報セクションのUI
        /// </summary>
        private void DrawStatisticsSection()
        {
            showStatistics = EditorGUILayout.Foldout(showStatistics, "Statistics", true);
            if (!showStatistics) return;

            visualizer.GetStatistics(out float avgFps, out float minFps, out float maxFps,
                                     out float avgSetPass, out float avgBatches);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("FPS Statistics", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Average: {avgFps:F2}");
            EditorGUILayout.LabelField($"Min: {minFps:F2}");
            EditorGUILayout.LabelField($"Max: {maxFps:F2}");
            EditorGUILayout.Space(5);

            EditorGUILayout.LabelField("Rendering Statistics", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Avg SetPass Calls: {avgSetPass:F1}");
            EditorGUILayout.LabelField($"Avg Batches: {avgBatches:F1}");
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// グラフセクションのUI
        /// </summary>
        private void DrawGraphSection()
        {
            showGraph = EditorGUILayout.Foldout(showGraph, "Performance Graph", true);
            if (!showGraph) return;

            if (visualizer.LoadedData == null || visualizer.LoadedData.Count == 0)
                return;

            // グラフを描画
            DrawPerformanceGraph();

            if (graphTexture != null)
            {
                Rect graphRect = GUILayoutUtility.GetRect(graphWidth, graphHeight);
                GUI.DrawTexture(graphRect, graphTexture);
            }
        }

        /// <summary>
        /// パフォーマンスグラフを描画
        /// </summary>
        private void DrawPerformanceGraph()
        {
            if (visualizer.LoadedData == null || visualizer.LoadedData.Count < 2)
                return;

            // テクスチャ初期化
            if (graphTexture == null || graphTexture.width != graphWidth || graphTexture.height != graphHeight)
            {
                if (graphTexture != null)
                    DestroyImmediate(graphTexture);

                graphTexture = new Texture2D(graphWidth, graphHeight);
            }

            // 背景をクリア
            Color[] pixels = new Color[graphWidth * graphHeight];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color(0.2f, 0.2f, 0.2f);
            }
            graphTexture.SetPixels(pixels);

            // FPSグラフを描画
            DrawGraphLine(visualizer.LoadedData.snapshots, s => s.fps, Color.green, 0f, 120f);
            
            // 現在の再生位置に縦線を描画
            DrawPlaybackIndicator();

            graphTexture.Apply();
        }

        /// <summary>
        /// グラフに線を描画
        /// </summary>
        private void DrawGraphLine(List<PerformanceSnapshot> snapshots, System.Func<PerformanceSnapshot, float> valueSelector, Color color, float minValue, float maxValue)
        {
            if (snapshots.Count < 2) return;

            for (int i = 0; i < snapshots.Count - 1; i++)
            {
                float x1 = (float)i / (snapshots.Count - 1) * graphWidth;
                float x2 = (float)(i + 1) / (snapshots.Count - 1) * graphWidth;

                float value1 = valueSelector(snapshots[i]);
                float value2 = valueSelector(snapshots[i + 1]);

                float y1 = Mathf.Clamp01((value1 - minValue) / (maxValue - minValue)) * graphHeight;
                float y2 = Mathf.Clamp01((value2 - minValue) / (maxValue - minValue)) * graphHeight;

                DrawLine((int)x1, (int)y1, (int)x2, (int)y2, color);
            }
        }

        /// <summary>
        /// テクスチャに線を描画
        /// </summary>
        private void DrawLine(int x0, int y0, int x1, int y1, Color color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                if (x0 >= 0 && x0 < graphWidth && y0 >= 0 && y0 < graphHeight)
                {
                    graphTexture.SetPixel(x0, y0, color);
                }

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }
        
        /// <summary>
        /// グラフに再生位置のインジケーター（縦線）を描画
        /// </summary>
        private void DrawPlaybackIndicator()
        {
            if (visualizer.LoadedData == null || visualizer.LoadedData.Count == 0)
                return;
                
            float duration = visualizer.LoadedData.Duration;
            if (duration <= 0f)
                return;
                
            // 現在の再生時間からX座標を計算
            float normalizedTime = visualizer.PlaybackTime / duration;
            int x = (int)(normalizedTime * graphWidth);
            
            // 縦線を描画（白色）
            Color indicatorColor = new Color(1f, 1f, 1f, 0.8f);
            for (int y = 0; y < graphHeight; y++)
            {
                if (x >= 0 && x < graphWidth)
                {
                    graphTexture.SetPixel(x, y, indicatorColor);
                    
                    // 少し太めにするために隣接ピクセルも描画
                    if (x + 1 < graphWidth)
                    {
                        graphTexture.SetPixel(x + 1, y, new Color(1f, 1f, 1f, 0.4f));
                    }
                    if (x - 1 >= 0)
                    {
                        graphTexture.SetPixel(x - 1, y, new Color(1f, 1f, 1f, 0.4f));
                    }
                }
            }
        }
        
        /// <summary>
        /// 選択中のメトリクスに応じた閾値スライダーを描画
        /// </summary>
        private void DrawThresholdSliders()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Gradient Thresholds", EditorStyles.boldLabel);
            
            bool thresholdChanged = false;
            
            switch (visualizer.CurrentMetric)
            {
                case VisualizationMetric.FPS:
                    EditorGUILayout.LabelField("FPS Range (Green → Red)");
                    float newMinFps = EditorGUILayout.Slider("Min (Red)", visualizer.minFpsThreshold, 0f, 120f);
                    float newMaxFps = EditorGUILayout.Slider("Max (Green)", visualizer.maxFpsThreshold, 0f, 120f);
                    
                    if (newMinFps != visualizer.minFpsThreshold || newMaxFps != visualizer.maxFpsThreshold)
                    {
                        visualizer.minFpsThreshold = newMinFps;
                        visualizer.maxFpsThreshold = Mathf.Max(newMaxFps, newMinFps + 1f);
                        thresholdChanged = true;
                    }
                    break;
                    
                case VisualizationMetric.BatchCalls:
                    EditorGUILayout.LabelField("Batch Calls Range (Green → Red)");
                    float newMinBatch = EditorGUILayout.Slider("Min (Green)", visualizer.minBatchThreshold, 0f, 500f);
                    float newMaxBatch = EditorGUILayout.Slider("Max (Red)", visualizer.maxBatchThreshold, 0f, 500f);
                    
                    if (newMinBatch != visualizer.minBatchThreshold || newMaxBatch != visualizer.maxBatchThreshold)
                    {
                        visualizer.minBatchThreshold = newMinBatch;
                        visualizer.maxBatchThreshold = Mathf.Max(newMaxBatch, newMinBatch + 1f);
                        thresholdChanged = true;
                    }
                    break;
                    
                case VisualizationMetric.SetPassCalls:
                    EditorGUILayout.LabelField("SetPass Calls Range (Green → Red)");
                    float newMinSetPass = EditorGUILayout.Slider("Min (Green)", visualizer.minSetPassThreshold, 0f, 500f);
                    float newMaxSetPass = EditorGUILayout.Slider("Max (Red)", visualizer.maxSetPassThreshold, 0f, 500f);
                    
                    if (newMinSetPass != visualizer.minSetPassThreshold || newMaxSetPass != visualizer.maxSetPassThreshold)
                    {
                        visualizer.minSetPassThreshold = newMinSetPass;
                        visualizer.maxSetPassThreshold = Mathf.Max(newMaxSetPass, newMinSetPass + 1f);
                        thresholdChanged = true;
                    }
                    break;
            }
            
            if (thresholdChanged)
            {
                SceneView.RepaintAll();
            }
            
            EditorGUILayout.EndVertical();
        }
    }
}
