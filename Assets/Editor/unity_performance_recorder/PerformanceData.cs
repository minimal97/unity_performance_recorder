using System;
using System.Collections.Generic;
using UnityEngine;

namespace PerformanceRecorder
{
    /// <summary>
    /// 単一フレームのパフォーマンススナップショット
    /// </summary>
    [Serializable]
    public class PerformanceSnapshot
    {
        public float timestamp;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
        public float fps;
        public int setPassCalls;
        public int batches;

        public PerformanceSnapshot(float time, Vector3 pos, Quaternion rot, float frameRate, int setPasses, int batchCount)
        {
            timestamp = time;
            cameraPosition = pos;
            cameraRotation = rot;
            fps = frameRate;
            setPassCalls = setPasses;
            batches = batchCount;
        }
    }

    /// <summary>
    /// 記録セッション全体のデータ
    /// </summary>
    [Serializable]
    public class PerformanceRecordingData
    {
        public List<PerformanceSnapshot> snapshots = new List<PerformanceSnapshot>();
        public string recordingDate;
        public string sceneName;
        public float recordingInterval;

        public PerformanceRecordingData()
        {
            snapshots = new List<PerformanceSnapshot>();
            recordingDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        public void AddSnapshot(PerformanceSnapshot snapshot)
        {
            snapshots.Add(snapshot);
        }

        public void Clear()
        {
            snapshots.Clear();
        }

        public int Count => snapshots.Count;

        public float Duration => snapshots.Count > 0 ? snapshots[snapshots.Count - 1].timestamp : 0f;
    }
}
