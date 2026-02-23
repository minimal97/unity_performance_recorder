using System;
using System.IO;
using UnityEngine;
using UnityEditor;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace PerformanceRecorder
{
    /// <summary>
    /// パフォーマンスデータの記録を管理するクラス
    /// </summary>
    public class PerformanceRecorder
    {
        private PerformanceRecordingData recordingData;
        private bool isRecording = false;
        private float recordingInterval = 0.1f;
        private float lastRecordTime = 0f;
        private float sessionStartTime = 0f;
        private Camera targetCamera;

        public bool IsRecording => isRecording;
        public PerformanceRecordingData CurrentData => recordingData;
        public float RecordingInterval
        {
            get => recordingInterval;
            set => recordingInterval = Mathf.Max(0.01f, value);
        }

        public PerformanceRecorder()
        {
            recordingData = new PerformanceRecordingData();
        }

        /// <summary>
        /// 記録を開始
        /// </summary>
        public void StartRecording()
        {
            if (isRecording) return;

            recordingData = new PerformanceRecordingData();
            recordingData.recordingInterval = recordingInterval;
            
#if UNITY_EDITOR
            recordingData.sceneName = EditorSceneManager.GetActiveScene().name;
#endif

            // メインカメラを取得
            targetCamera = Camera.main;
            if (targetCamera == null)
            {
                targetCamera = GameObject.FindObjectOfType<Camera>();
            }

            isRecording = true;
            sessionStartTime = Time.realtimeSinceStartup;
            lastRecordTime = 0f;

            Debug.Log("[Performance Recorder] Recording started");
        }

        /// <summary>
        /// 記録を停止
        /// </summary>
        public void StopRecording()
        {
            if (!isRecording) return;

            isRecording = false;
            Debug.Log($"[Performance Recorder] Recording stopped. Total snapshots: {recordingData.Count}");
        }

        /// <summary>
        /// フレーム更新時に呼び出される
        /// </summary>
        public void Update()
        {
            if (!isRecording) return;
            if (!EditorApplication.isPlaying) return;

            float currentTime = Time.realtimeSinceStartup - sessionStartTime;

            // 記録間隔に達したかチェック
            if (currentTime - lastRecordTime >= recordingInterval)
            {
                RecordSnapshot(currentTime);
                lastRecordTime = currentTime;
            }
        }

        /// <summary>
        /// 現在のフレームのスナップショットを記録
        /// </summary>
        private void RecordSnapshot(float timestamp)
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            // カメラ情報取得
            Vector3 cameraPos = targetCamera.transform.position;
            Quaternion cameraRot = targetCamera.transform.rotation;

            // パフォーマンス情報取得
            float fps = 1.0f / Time.deltaTime;
            
#if UNITY_EDITOR
            int setPassCalls = UnityEditor.UnityStats.setPassCalls;
            int batches = UnityEditor.UnityStats.batches;
#else
            int setPassCalls = 0;
            int batches = 0;
#endif

            // スナップショット作成
            PerformanceSnapshot snapshot = new PerformanceSnapshot(
                timestamp,
                cameraPos,
                cameraRot,
                fps,
                setPassCalls,
                batches
            );

            recordingData.AddSnapshot(snapshot);
        }

        /// <summary>
        /// データをJSONファイルに保存
        /// </summary>
        public string SaveToFile()
        {
            if (recordingData == null || recordingData.Count == 0)
            {
                Debug.LogWarning("[Performance Recorder] No data to save");
                return null;
            }

            // 保存先ディレクトリ作成
            string directory = Path.Combine(Application.dataPath, "PerformanceData");
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // ファイル名生成
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"performance_{timestamp}.json";
            string filepath = Path.Combine(directory, filename);

            // JSON変換して保存
            string json = JsonUtility.ToJson(recordingData, true);
            File.WriteAllText(filepath, json);

#if UNITY_EDITOR
            AssetDatabase.Refresh();
#endif

            Debug.Log($"[Performance Recorder] Data saved to: {filepath}");
            return filepath;
        }

        /// <summary>
        /// JSONファイルからデータを読み込み
        /// </summary>
        public static PerformanceRecordingData LoadFromFile(string filepath)
        {
            if (!File.Exists(filepath))
            {
                Debug.LogError($"[Performance Recorder] File not found: {filepath}");
                return null;
            }

            try
            {
                string json = File.ReadAllText(filepath);
                PerformanceRecordingData data = JsonUtility.FromJson<PerformanceRecordingData>(json);
                Debug.Log($"[Performance Recorder] Loaded {data.Count} snapshots from: {filepath}");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Performance Recorder] Failed to load file: {e.Message}");
                return null;
            }
        }
    }
}
