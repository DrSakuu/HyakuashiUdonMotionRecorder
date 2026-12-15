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
        private const string HumrTag = "[HUMR]";
        private const string LegacyHumrTag = "HUMR:";
        private const string RecordingTag = "RECORDING";
        private const char FieldDelimiter = ';';
        private const char VariableDelimiter = ',';
        private const string ReservedCharacters = "\\;|=\r\n";
        private const string FloatFormat = "F6";
        private const string UnsupportedType = "Unsupported";
        public const string HumrRecordingPrefix = HumrTag + " " + RecordingTag;
        public const string LegacyHumrPrefix = LegacyHumrTag;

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

            return string.Join(FieldDelimiter, RecordingTag, recorderText, escapedTargetName, takeTimestamp, timeText);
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

        public static int AnyHumrFrameStartIndex(string line)
        {
            var frameStartIndex = HumrFrameStartIndex(line);
            return frameStartIndex >= 0 ? frameStartIndex : LegacyHumrFrameStartIndex(line);
        }

        public static int HumrFrameStartIndex(string line)
        {
            if (!line.StartsWith(HumrRecordingPrefix, StringComparison.Ordinal)) return -1;

            var delimiterIndex = HumrRecordingPrefix.Length;
            return line.Length > delimiterIndex && line[delimiterIndex] == FieldDelimiter
                ? delimiterIndex + 1
                : -1;
        }

        public static int LegacyHumrFrameStartIndex(string line)
        {
            return line.StartsWith(LegacyHumrPrefix, StringComparison.Ordinal)
                ? LegacyHumrPrefix.Length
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

        public static string SplitLegacyLine(string line, string targetName)
        {
            var targetPrefix = $"{LegacyHumrPrefix}{targetName}";
            return line.StartsWith(targetPrefix, StringComparison.Ordinal)
                ? line.Substring(targetPrefix.Length)
                : null;
        }

        public static string[] SplitLegacyFrame(string frame)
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
                HumrRecordingPrefix,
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

        private static string FormatVector3Components(Vector3 vector)
        {
            return JoinComponents(
                FormatFloat(vector.x),
                FormatFloat(vector.y),
                FormatFloat(vector.z));
        }

        private static string FormatQuaternionComponents(Quaternion quaternion)
        {
            return JoinComponents(
                FormatFloat(quaternion.x),
                FormatFloat(quaternion.y),
                FormatFloat(quaternion.z),
                FormatFloat(quaternion.w));
        }

        private static string FormatFloat(float value)
        {
            return value.ToString(FloatFormat, CultureInfo.InvariantCulture);
        }

        private static bool TryParseFloat(string floatString, out float floatValue)
        {
            return float.TryParse(floatString, NumberStyles.Float, CultureInfo.InvariantCulture, out floatValue);
        }
    }
}
