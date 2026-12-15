#if UDONSHARP
using UnityEngine;
using VRC.SDKBase;

namespace DrSakuu.Humr
{
    public class PlayerRecorder : BaseRecorder
    {
        private VRCPlayerApi _player;
        private int _lastTakeStartFrame = -1;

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
            if (!Utilities.IsValid(_player))
                return HumrLogger.FormatField(HumrLogger.FieldBones, "0");

            var bonePositions = string.Empty;
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                if (i > 0) bonePositions += "|";
                var bonePosition = _player.GetBonePosition((HumanBodyBones)i);
                bonePositions += HumrLogger.FormatVector3Components(bonePosition);
            }

            return HumrLogger.FormatField(HumrLogger.FieldBones, HumanTrait.BoneCount.ToString()) +
                   HumrLogger.FieldDelimiter +
                   HumrLogger.FormatField(HumrLogger.FieldBonePositions, bonePositions);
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
        
            var hipsPosition = _player.GetBonePosition(HumanBodyBones.Hips);
            var inverseRotation = Quaternion.identity;
            switch (recordingSpace)
            {
                case RecordingSpace.Local:
                    hipsPosition = transform.InverseTransformPoint(hipsPosition);
                    inverseRotation = Quaternion.Inverse(transform.rotation);
                    break;
                case RecordingSpace.RecordingStart:
                    hipsPosition = RecordingStartInverseRotation * (hipsPosition - RecordingStartPosition);
                    inverseRotation = RecordingStartInverseRotation;
                    break;
                case RecordingSpace.World:
                default:
                    break;
            }
            RecordingObjects[0] = hipsPosition;
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                var boneRotation = _player.GetBoneRotation((HumanBodyBones)i);
                RecordingObjects[i + 1] = inverseRotation * boneRotation;
            }
        }
    }
}
#endif
