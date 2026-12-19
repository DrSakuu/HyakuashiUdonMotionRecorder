#if UDONSHARP
using UnityEngine;
using VRC.SDKBase;

namespace DrSakuu.Humr
{
    public class PlayerRecorder : BaseRecorder
    {
        private const float CalibrationDelay = 5f;

        private VRCPlayerApi _player;
        private int _lastTakeStartFrame = -1;
        private float _nextCalibrationTime = -1f;

        public override void Start()
        {
            _player = Networking.LocalPlayer;
            FrameType = FrameType.BoneRotationsV2;
            RecorderType = RecorderType.BoneRotations;
            if (Utilities.IsValid(_player)) targetName = _player.displayName;
            RecordingObjects = new object[1 + HumanTrait.BoneCount];

            RecordIsReady = false;
            base.Start();
        }

        public override void OnAvatarChanged(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;

            if (RecordIsReady)
            {
                RestartTake(HumrLogger.EndReasonAvatarChanged);
                return;
            }

            RecordIsReady = true;
            if (recordOnStart && !IsRecording) StartRecording();
        }

        public override void OnAvatarEyeHeightChanged(VRCPlayerApi player, float prevEyeHeightAsMeters)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;

            RestartTake(HumrLogger.EndReasonEyeHeightChanged);
        }

        public override void StartRecording()
        {
            if (!RecordIsReady) return;

            _lastTakeStartFrame = Time.frameCount;
            base.StartRecording();
        }

        private void RestartTake(string endReason)
        {
            if (!IsRecording || !RecordIsReady || _lastTakeStartFrame == Time.frameCount) return;

            // Start directly so the changed avatar's pose is not appended to the old take.
            EndTake(endReason);
            StartRecording();
            HumrLogger.Log($"PlayerRecorder: restarted take after avatar or height change frame={Time.frameCount}");
        }

        protected override float GetEyeHeight()
        {
            return Utilities.IsValid(_player)
                ? _player.GetAvatarEyeHeightAsMeters()
                : 0f;
        }

        protected override string GetMetadataFields()
        {
            var boneNames = string.Empty;
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                if (i > 0) boneNames += HumrLogger.ListDelimiter;
                boneNames += ((HumanBodyBones)i).ToString();
            }

            return HumrLogger.FormatField(HumrLogger.FieldBones, boneNames);
        }

        protected override void OnMetadataLogged()
        {
            LogCalibrationV2();
            _nextCalibrationTime = CalibrationDelay;
        }

        protected override void OnRecordingUpdated()
        {
            if (_nextCalibrationTime < 0f || TakeTime < _nextCalibrationTime) return;

            LogCalibrationV2();
            _nextCalibrationTime = -1f;
        }

        protected override void OnTakeEnding()
        {
            LogCalibrationV2();
            _nextCalibrationTime = -1f;
        }

        private void LogCalibrationV2()
        {
            if (!Utilities.IsValid(_player)) return;

            var bonePositions = string.Empty;
            var boneRotations = string.Empty;
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                if (i > 0)
                {
                    bonePositions += HumrLogger.ListDelimiter;
                    boneRotations += HumrLogger.ListDelimiter;
                }

                var bone = (HumanBodyBones)i;
                var bonePosition = ToRecordingSpacePosition(_player.GetBonePosition(bone));
                var boneRotation = ToRecordingSpaceRotation(_player.GetBoneRotation(bone));
                bonePositions += HumrLogger.FormatVector3Components(bonePosition);
                boneRotations += HumrLogger.FormatQuaternionComponents(boneRotation);
            }

            var rootPosition = ToRecordingSpacePosition(_player.GetPosition());
            HumrLogger.LogFields(
                HumrLogger.LineTypeCalibrationV2,
                HumrLogger.FormatRecorderTypeField(RecorderType),
                HumrLogger.FormatTargetNameField(targetName),
                HumrLogger.FormatTakeTimestampField(TakeTimestamp),
                HumrLogger.FormatFloatField(HumrLogger.FieldTakeTime, TakeTime),
                HumrLogger.FormatFloatField(HumrLogger.FieldEyeHeight, GetEyeHeight()),
                HumrLogger.FormatField(HumrLogger.FieldRootPosition, HumrLogger.FormatVector3Components(rootPosition)),
                HumrLogger.FormatField(HumrLogger.FieldBonePositions, bonePositions),
                HumrLogger.FormatField(HumrLogger.FieldBoneRotations, boneRotations));
        }

        private Vector3 ToRecordingSpacePosition(Vector3 position)
        {
            switch (recordingSpace)
            {
                case RecordingSpace.Local:
                    return transform.InverseTransformPoint(position);
                case RecordingSpace.RecordingStart:
                    return RecordingStartInverseRotation * (position - RecordingStartPosition);
                case RecordingSpace.World:
                default:
                    return position;
            }
        }

        private Quaternion ToRecordingSpaceRotation(Quaternion rotation)
        {
            switch (recordingSpace)
            {
                case RecordingSpace.Local:
                    return Quaternion.Inverse(transform.rotation) * rotation;
                case RecordingSpace.RecordingStart:
                    return RecordingStartInverseRotation * rotation;
                case RecordingSpace.World:
                default:
                    return rotation;
            }
        }

        protected override void CaptureRecordingStart()
        {
            RecordingStartPosition = _player.GetPosition();
            var heading = Quaternion.Euler(0f, _player.GetRotation().eulerAngles.y, 0f);
            RecordingStartInverseRotation = Quaternion.Inverse(heading);
        }

        protected override void UpdateRecordingObjects()
        {
            if (!Utilities.IsValid(_player)) return;

            RecordingObjects[0] = ToRecordingSpacePosition(_player.GetBonePosition(HumanBodyBones.Hips));
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                var boneRotation = _player.GetBoneRotation((HumanBodyBones)i);
                RecordingObjects[i + 1] = ToRecordingSpaceRotation(boneRotation);
            }
        }
    }
}
#endif
