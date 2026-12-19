using System;
using System.Globalization;
using UnityEngine;

namespace DrSakuu.Humr
{
    public enum RecorderType
    {
        Unknown,
        BoneRotations,
        Object
    }

    public enum FrameType
    {
        Unknown,
        BoneRotationsV1,
        BoneRotationsV2,
        ObjectV2
    }

    public static class HumrLogger
    {
        public const string HumrTag = "[HUMR]";
        public const string FrameV1Tag = "HUMR:";
        public const string FrameV2Tag = "RECORDING";

        public const char FieldDelimiter = ';';
        public const char VariableDelimiter = ',';
        public const char ListDelimiter = '|';

        public const string LineTypeMetadataV1 = "METADATAv1";
        public const string LineTypeMetadataV2 = "METADATAv2";
        public const string LineTypeMetadataV3 = "METADATAv3";
        public const string LineTypeCalibrationV1 = "CALIBRATIONv1";
        public const string LineTypeCalibrationV2 = "CALIBRATIONv2";
        public const string LineTypeCalibrationV3 = "CALIBRATIONv3";
        public const string LineTypeHeaderV1 = "HEADERv1";
        public const string LineTypeHeaderV2 = "HEADERv2";
        public const string LineTypeHeaderV3 = "HEADERv3";
        public const string LineTypeFrameV3 = "FRAMEv3";
        public const string LineTypeEndV1 = "ENDv1";
        public const string LineTypeEndV2 = "ENDv2";
        public const string LineTypeEndV3 = "ENDv3";

        public const string FieldFrameIdentifier = "FrameIdentifier";
        public const string FieldRecorderType = "RecorderType";
        public const string FieldFrameType = "FrameType";
        public const string FieldTargetName = "TargetName";
        public const string FieldLineType = "LineType";
        public const string FieldTakeId = "TakeId";
        public const string FieldStartedAt = "StartedAt";
        public const string FieldTakeTimestamp = "TakeTimestamp";
        public const string FieldTargetFramerate = "TargetFramerate";
        public const string FieldSpace = "Space";
        public const string FieldOriginPosition = "OriginPosition";
        public const string FieldOriginRotation = "OriginRotation";
        public const string FieldEyeHeight = "EyeHeight";
        public const string FieldRootPosition = "RootPosition";
        public const string FieldBones = "Bones";
        public const string FieldBonePositions = "BonePositions";
        public const string FieldTakeTime = "TakeTime";
        public const string FieldTimeDuration = "TimeDuration";
        public const string FieldFrameData = "FrameData";
        public const string FieldHipPosition = "HipPosition";
        public const string FieldBoneRotations = "BoneRotations";
        public const string FieldPosition = "Position";
        public const string FieldRotation = "Rotation";
        public const string FieldScale = "Scale";
        public const string FieldDuration = "Duration";
        public const string FieldFrames = "Frames";
        public const string FieldEndReason = "EndReason";

        public const string EndReasonManualStopped = "ManualStopped";
        public const string EndReasonAvatarChanged = "AvatarChanged";
        public const string EndReasonEyeHeightChanged = "EyeHeightChanged";
        public const string EndReasonUserStopped = "UserStopped";
        public const string EndReasonError = "Error";
        public const string EndReasonUnknown = "Unknown";

        private const string ReservedCharacters = "\\;|=\r\n";
        private const string FloatFormat = "F6";
        private const string UnsupportedType = "Unsupported";
        public const string FrameV2Prefix = HumrTag + " " + FrameV2Tag;
        public const string FrameV1Prefix = FrameV1Tag;

        public static void LogFields(string lineType, params string[] fields)
        {
            Log(lineType + FieldDelimiter + string.Join(FieldDelimiter, fields));
        }

        public static string FormatField(string fieldName, string fieldValue)
        {
            return $"{fieldName}={fieldValue}";
        }

        public static string FormatRecorderTypeField(RecorderType recorderType)
        {
            return FormatField(FieldRecorderType, RecorderTypeToString(recorderType));
        }

        public static string FormatTargetNameField(string targetName)
        {
            return FormatField(FieldTargetName, EscapeField(targetName));
        }

        public static string FormatTakeTimestampField(long takeTimestamp)
        {
            return FormatField(FieldTakeTimestamp, takeTimestamp.ToString());
        }

        public static string FormatFloatField(string fieldName, float value)
        {
            return FormatField(fieldName, FormatFloat(value));
        }

        public static void Log(object message)
        {
            Debug.Log($"{HumrTag} {message}");
        }

        public static void Warning(object message)
        {
            Debug.LogWarning($"{HumrTag} {message}");
        }

        public static void Error(object message)
        {
            Debug.LogError($"{HumrTag} {message}");
        }

        public static void Assertion(object message)
        {
            Debug.LogAssertion($"{HumrTag} {message}");
        }

        public static string InitializeFrame(
            RecorderType recorderType,
            FrameType frameType,
            string targetName,
            long takeTimestamp,
            float time)
        {
            var recorderText = RecorderTypeToString(recorderType);
            var timeText = FormatFloat(time);
            var escapedTargetName = EscapeField(targetName);

            return string.Join(FieldDelimiter, FrameV2Tag, recorderText, escapedTargetName, takeTimestamp, timeText);
        }

        public static string EscapeField(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var result = new System.Text.StringBuilder(value.Length);
            foreach (var character in value)
            {
                if (ReservedCharacters.IndexOf(character) < 0)
                {
                    result.Append(character);
                    continue;
                }

                switch (character)
                {
                    case '\\':
                        result.Append("\\\\");
                        break;
                    case ';':
                        result.Append("\\;");
                        break;
                    case '|':
                        result.Append("\\|");
                        break;
                    case '=':
                        result.Append("\\=");
                        break;
                    case '\r':
                        result.Append("\\r");
                        break;
                    case '\n':
                        result.Append("\\n");
                        break;
                }
            }

            return result.ToString();
        }

        public static string FilterReservedCharacters(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var result = new System.Text.StringBuilder(value.Length);
            foreach (var character in value)
                if (ReservedCharacters.IndexOf(character) < 0)
                    result.Append(character);

            return result.ToString();
        }

        public static string UnescapeField(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var result = new System.Text.StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] != '\\' || i + 1 >= value.Length)
                {
                    result.Append(value[i]);
                    continue;
                }

                var escaped = value[++i];
                switch (escaped)
                {
                    case '\\':
                        result.Append('\\');
                        break;
                    case ';':
                        result.Append(';');
                        break;
                    case '|':
                        result.Append('|');
                        break;
                    case '=':
                        result.Append('=');
                        break;
                    case 'r':
                        result.Append('\r');
                        break;
                    case 'n':
                        result.Append('\n');
                        break;
                    default:
                        result.Append('\\');
                        result.Append(escaped);
                        break;
                }
            }

            return result.ToString();
        }

        public static string AppendObject(string outputString, object recordedObject)
        {
            string valueText;
            switch (recordedObject.GetType().Name)
            {
                case "Vector3":
                    valueText = FormatVector3Components((Vector3)recordedObject);
                    break;
                case "Quaternion":
                    valueText = FormatQuaternionComponents((Quaternion)recordedObject);
                    break;
                default:
                    valueText = recordedObject.ToString();
                    break;
            }
            
            return string.Join(FieldDelimiter, outputString, valueText);
        }

        public static string JoinComponents(params object[] components)
        {
            return string.Join(VariableDelimiter, components);
        }

        public static int AnyFrameStartIndex(string line)
        {
            var frameStartIndex = FrameV2StartIndex(line);
            return frameStartIndex >= 0 ? frameStartIndex : FrameV1StartIndex(line);
        }

        public static int FrameV2StartIndex(string line)
        {
            if (!line.StartsWith(FrameV2Prefix, StringComparison.Ordinal)) return -1;

            var delimiterIndex = FrameV2Prefix.Length;
            return line.Length > delimiterIndex && line[delimiterIndex] == FieldDelimiter
                ? delimiterIndex + 1
                : -1;
        }

        public static int FrameV1StartIndex(string line)
        {
            return line.StartsWith(FrameV1Prefix, StringComparison.Ordinal)
                ? FrameV1Prefix.Length
                : -1;
        }

        public static string SplitNextVariable(string line, out string remaining)
        {
            remaining = line;

            var delimiterIndex = -1;
            var escaped = false;
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] == '\\')
                {
                    escaped = !escaped;
                    continue;
                }

                if (line[i] == FieldDelimiter && !escaped)
                {
                    delimiterIndex = i;
                    break;
                }

                escaped = false;
            }

            if (delimiterIndex < 0) return null;

            remaining = line.Substring(delimiterIndex + 1);
            return line.Substring(0, delimiterIndex);
        }

        public static string SplitFrameV1Line(string line, string targetName)
        {
            var targetPrefix = $"{FrameV1Prefix}{targetName}";
            return line.StartsWith(targetPrefix, StringComparison.Ordinal)
                ? line.Substring(targetPrefix.Length)
                : null;
        }

        public static string[] SplitFrameV1(string frame)
        {
            return frame.Split(VariableDelimiter);
        }

        public static string JoinLogPrefixToFrame(string frame)
        {
            return $"{HumrTag} {frame}";
        }

        public static int TargetFrameStartIndex(
            string line,
            RecorderType recorderType,
            FrameType frameType,
            string targetName)
        {
            var targetPrefix = string.Join(
                FieldDelimiter,
                FrameV2Prefix,
                RecorderTypeToString(recorderType),
                EscapeField(targetName),
                string.Empty);

            return line.StartsWith(targetPrefix, StringComparison.Ordinal) ? targetPrefix.Length : -1;
        }

        public static string[] SplitFrame(string frame)
        {
            return frame.Split(FieldDelimiter);
        }

        public static bool TryParseVector3(string vector3String, out Vector3 vector)
        {
            vector = default;

            var components = vector3String.Split(VariableDelimiter);
            if (components.Length != 3) return false;

            if (!TryParseFloat(components[0], out var x)) return false;
            if (!TryParseFloat(components[1], out var y)) return false;
            if (!TryParseFloat(components[2], out var z)) return false;

            vector = new Vector3(x, y, z);
            return true;
        }

        public static bool TryParseQuaternion(string quaternionString, out Quaternion quaternion)
        {
            quaternion = default;

            var components = quaternionString.Split(VariableDelimiter);
            if (components.Length != 4) return false;

            if (!TryParseFloat(components[0], out var x)) return false;
            if (!TryParseFloat(components[1], out var y)) return false;
            if (!TryParseFloat(components[2], out var z)) return false;
            if (!TryParseFloat(components[3], out var w)) return false;

            quaternion = new Quaternion(x, y, z, w);
            return true;
        }

        public static string RecorderTypeToString(RecorderType recorderType)
        {
            switch (recorderType)
            {
                case RecorderType.BoneRotations:
                    return nameof(RecorderType.BoneRotations);
                case RecorderType.Object:
                    return nameof(RecorderType.Object);
                default:
                    return UnsupportedType;
            }
        }

        internal static string FormatVector3Components(Vector3 vector)
        {
            return JoinComponents(
                FormatFloat(vector.x),
                FormatFloat(vector.y),
                FormatFloat(vector.z));
        }

        internal static string FormatQuaternionComponents(Quaternion quaternion)
        {
            return JoinComponents(
                FormatFloat(quaternion.x),
                FormatFloat(quaternion.y),
                FormatFloat(quaternion.z),
                FormatFloat(quaternion.w));
        }

        internal static string FormatFloat(float value)
        {
            return value.ToString(FloatFormat, CultureInfo.InvariantCulture);
        }

        private static bool TryParseFloat(string floatString, out float floatValue)
        {
            return float.TryParse(floatString, NumberStyles.Float, CultureInfo.InvariantCulture, out floatValue);
        }
    }
}
