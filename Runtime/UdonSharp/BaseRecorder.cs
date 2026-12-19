#if UDONSHARP
using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace DrSakuu.Humr
{
    public enum RecordingSpace
    {
        World,
        Local,
        RecordingStart
    }

    public class BaseRecorder : UdonSharpBehaviour
    {
        [SerializeField] [Tooltip("Target name for recording.")]
        protected string targetName = "Target";

        [SerializeField] [Tooltip("Frames per second for recording.")]
        protected float recordFramerate = 30;

        [SerializeField] [Tooltip("Start recording immediately on scene load.")]
        protected bool recordOnStart = true;

        [SerializeField] [Tooltip("Reference frame for position and rotation. Local follows the object's parent or the player recorder. Recording Start uses a fixed starting pose (player root position and heading for players). Object scale is always recorded as localScale.")]
        protected RecordingSpace recordingSpace = RecordingSpace.Local;

        protected object[] RecordingObjects;
        protected FrameType FrameType = FrameType.ObjectV2;
        protected RecorderType RecorderType = RecorderType.Object;
        protected bool IsRecording;
        protected bool RecordIsReady = true;
        protected Vector3 RecordingStartPosition;
        protected Quaternion RecordingStartInverseRotation;
        protected float TakeTime;
        protected long TakeTimestamp;

        private RecorderListener[] _listeners = new RecorderListener[0];
        private float _nextRecordTime;
        private VRCPickup _pickup;
        private float _recordInterval;
        private int _frameCount;
        private bool _metadataLogged;
        private bool _takeEnded;

        public virtual void Start()
        {
            _pickup = GetComponent<VRCPickup>();
            if (_pickup != null) _pickup.UseText = "Record";

            // Field layout is static, so log it once per session instead of per take.
            LogHeaderV2();

            if (recordOnStart) StartRecording();
            else SendRecordingState();
        }

        private void Update()
        {
            if (!IsRecording) return;

            if (!RecordIsReady)
            {
                StopRecording();
                return;
            }

            TakeTime += Time.deltaTime;
            OnRecordingUpdated();

            if (_recordInterval == 0)
            {
                RecordObjects();
                return;
            }

            if (TakeTime >= _nextRecordTime)
            {
                RecordObjects();
            }

            while (TakeTime >= _nextRecordTime)
            {
                _nextRecordTime += _recordInterval;
            }
        }

        private void OnDestroy()
        {
            if (IsRecording) StopRecording();
        }

        public virtual void StartRecording()
        {
            if (!RecordIsReady) return;

            if (recordingSpace == RecordingSpace.RecordingStart) CaptureRecordingStart();

            TakeTime = 0f;
            _frameCount = 0;
            _metadataLogged = false;
            _takeEnded = false;
            _recordInterval = float.IsInfinity(recordFramerate)
                ? 0f
                : (recordFramerate <= 0 ? Mathf.Infinity : 1f / recordFramerate);
            _nextRecordTime = _recordInterval;
            TakeTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            IsRecording = true;
            RecordObjects();
            SendRecordingState();
        }

        public virtual void StopRecording()
        {
            if (!IsRecording) return;
            if (RecordIsReady) RecordObjects();
            EndTake(HumrLogger.EndReasonManualStopped);
            SendRecordingState();
        }

        protected void EndTake(string endReason)
        {
            if (_takeEnded) return;

            OnTakeEnding();
            HumrLogger.LogFields(
                HumrLogger.LineTypeEndV2,
                HumrLogger.FormatRecorderTypeField(RecorderType),
                HumrLogger.FormatTargetNameField(targetName),
                HumrLogger.FormatTakeTimestampField(TakeTimestamp),
                HumrLogger.FormatFloatField(HumrLogger.FieldDuration, TakeTime),
                HumrLogger.FormatField(HumrLogger.FieldFrames, _frameCount.ToString()),
                HumrLogger.FormatField(HumrLogger.FieldEndReason, endReason));
            _takeEnded = true;
            IsRecording = false;
        }

        public RecorderListener[] EventListeners
        {
            get => _listeners;
            set => _listeners = value;
        }

        public void AddListener(RecorderListener listener)
        {
            if (!Utilities.IsValid(listener) || Array.IndexOf(_listeners, listener) >= 0) return;
            
            _listeners = _listeners.Add(listener);
        }

        private void SendRecordingState()
        {
            var len = _listeners.Length;
            for (var i = 0; i < len; i++)
            {
                var listener = _listeners[i];
                if (Utilities.IsValid(listener))
                    listener.AfterRecordingStateChanged(IsRecording, RecordIsReady);
            }
        }

        protected virtual void CaptureRecordingStart()
        {
            RecordingStartPosition = transform.position;
            RecordingStartInverseRotation = Quaternion.Inverse(transform.rotation);
        }

        protected virtual void UpdateRecordingObjects()
        {
        }

        protected virtual string GetMetadataFields()
        {
            return HumrLogger.FormatField(HumrLogger.FieldBones, string.Empty);
        }

        protected virtual float GetEyeHeight()
        {
            return 0f;
        }

        protected virtual void OnMetadataLogged()
        {
        }

        protected virtual void OnRecordingUpdated()
        {
        }

        protected virtual void OnTakeEnding()
        {
        }

        private void LogHeaderV2()
        {
            var headerFields = RecorderType == RecorderType.BoneRotations
                ? new[]
                {
                    HumrLogger.FieldRecorderType,
                    HumrLogger.FieldTargetName,
                    HumrLogger.FieldTakeTimestamp,
                    HumrLogger.FieldTakeTime,
                    HumrLogger.FieldHipPosition,
                    HumrLogger.FieldBoneRotations
                }
                : new[]
                {
                    HumrLogger.FieldRecorderType,
                    HumrLogger.FieldTargetName,
                    HumrLogger.FieldTakeTimestamp,
                    HumrLogger.FieldTakeTime,
                    HumrLogger.FieldPosition,
                    HumrLogger.FieldRotation,
                    HumrLogger.FieldScale
                };
            HumrLogger.LogFields(HumrLogger.LineTypeHeaderV2, headerFields);
        }

        private void LogMetadataV2()
        {
            var targetFramerate = float.IsInfinity(recordFramerate)
                ? 0f
                : recordFramerate;
            HumrLogger.LogFields(
                HumrLogger.LineTypeMetadataV2,
                HumrLogger.FormatField(HumrLogger.FieldFrameIdentifier, HumrLogger.FrameV2Tag),
                HumrLogger.FormatRecorderTypeField(RecorderType),
                HumrLogger.FormatTargetNameField(targetName),
                HumrLogger.FormatTakeTimestampField(TakeTimestamp),
                HumrLogger.FormatFloatField(HumrLogger.FieldTargetFramerate, targetFramerate),
                HumrLogger.FormatField(HumrLogger.FieldSpace, recordingSpace.ToString()),
                GetMetadataFields());
        }

        public override void Interact()
        {
            if (_pickup != null) return;

            ToggleRecording();
        }

        public override void OnPickupUseDown()
        {
            ToggleRecording();
        }

        private void ToggleRecording()
        {
            if (IsRecording) StopRecording();
            else StartRecording();
        }

        private void RecordObjects()
        {
            var recorderType = RecorderType;
            var frameType = FrameType;
            UpdateRecordingObjects();
            if (!_metadataLogged)
            {
                LogMetadataV2();
                _metadataLogged = true;
                OnMetadataLogged();
            }
            var outputString = HumrLogger.InitializeFrame(recorderType, frameType, targetName, TakeTimestamp, TakeTime);
            foreach (var recObj in RecordingObjects) outputString = HumrLogger.AppendObject(outputString, recObj);
            HumrLogger.Log(outputString);
            _frameCount++;
        }
    }
}
#endif
