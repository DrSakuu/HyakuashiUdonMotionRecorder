using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using static DrSakuu.Humr.Editor.ExportAssetPaths;
using UnityEngine;

namespace DrSakuu.Humr.Editor
{
    [CustomEditor(typeof(HumrRecordingLoader))]
    public class HumrRecordingLoaderEditor : UnityEditor.Editor
    {
        [Serializable]
        private sealed class SeenRecordingState
        {
            public string folder;
            public string[] paths;
        }

        private const string VrcLogPathSuffix = @"\AppData\LocalLow\VRChat\VRChat";
        private const string NoLogsOption = "No logs found";
        private const string LogPathKey = "DrSakuu.Humr.LogPath";
        private const string ShowAdvancedKey = "DrSakuu.Humr.ShowAdvanced";
        private const string ShowFrameInfoKey = "DrSakuu.Humr.ShowFrameInfo";
        private const string AnimFpsKey = "DrSakuu.Humr.AnimFps";
        private const string AnimRigTypeKey = "DrSakuu.Humr.AnimRigType";

        private enum AnimRigType { Humanoid, Generic }

        private static AnimRigType AnimType
        {
            get => (AnimRigType)EditorPrefs.GetInt(AnimRigTypeKey, (int)AnimRigType.Humanoid);
            set => EditorPrefs.SetInt(AnimRigTypeKey, (int)value);
        }

        private sealed class RecordingCacheEntry
        {
            public (DateTime lastWriteTimeUtc, long length) Version;
            public RecordingFile File;
            public readonly Dictionary<
                (RecorderType recorderType, FrameType frameType, string name),
                RecordingTake[]> Takes = new();
        }

        private static readonly Dictionary<string, RecordingCacheEntry> RecordingFileCache =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly string[] _fpsOptions = { "24", "25", "30", "50", "60", "Custom" };
        private readonly float[] _fpsValues = { 24f, 25f, 30f, 50f, 60f };

        private RecordingFile _currentFile;
        private RecordingTake[] _currentTakes = Array.Empty<RecordingTake>();
        private int _fpsPopupIndex = 3;
        private HumrRecordingLoader _loader;
        private string[] _recordingFileNames = { NoLogsOption };
        private RecordingFile[] _recordingFiles;
        private string _userProfile;

        private static string LogPath
        {
            get => EditorPrefs.GetString(LogPathKey, string.Empty);
            set => EditorPrefs.SetString(LogPathKey, value);
        }

        private static bool ShowAdvanced
        {
            get => EditorPrefs.GetBool(ShowAdvancedKey, false);
            set => EditorPrefs.SetBool(ShowAdvancedKey, value);
        }

        private static bool ShowFrameInfo
        {
            get => EditorPrefs.GetBool(ShowFrameInfoKey, false);
            set => EditorPrefs.SetBool(ShowFrameInfoKey, value);
        }

        private static float AnimFps
        {
            get => EditorPrefs.GetFloat(AnimFpsKey, 30f);
            set => EditorPrefs.SetFloat(AnimFpsKey, value);
        }

        private bool HasRecordingFiles => _recordingFiles is { Length: > 0 };
        private string RecordingSelectionKey
        {
            get
            {
                var animator = _loader.Animator;
                var avatarName = animator != null && animator.avatar != null
                    ? animator.avatar.name
                    : _loader.gameObject.name;
                return $"DrSakuu.Humr.SelectedRecording.{avatarName}";
            }
        }
        private RecorderType CurrentRecorderType =>
            _currentFile.Targets[_loader.targetIndex].recorderType;

        private void OnEnable()
        {
            _loader = (HumrRecordingLoader)target;
            if (_loader == null) return;

            if (string.IsNullOrEmpty(LogPath))
                ResetLogPath();
            else
                UpdateRecordingFiles();

            var animFpsIndex = Array.IndexOf(_fpsValues, AnimFps);
            if (animFpsIndex >= 0)
                _fpsPopupIndex = animFpsIndex;
            else
                _fpsPopupIndex = _fpsOptions.Length - 1;
        }

        public override void OnInspectorGUI()
        {
            DrawAdvancedSection();

            var errorMessage = string.Empty;
            if (!DrawLogFilePopup())
                SetError(ref errorMessage, "No log files found.");

            if (!TryDrawTargetSelection(ref errorMessage))
            {
                DrawError(errorMessage);
                return;
            }

            ValidateCurrentRecording(ref errorMessage);

            GUILayout.Space(EditorGUIUtility.singleLineHeight);
            var validHuman = ValidateHumanAnimator();
            if (!validHuman) SetError(ref errorMessage, "The Avatar in the Animator needs to be Humanoid.");
            DrawTakeSummary(ref errorMessage, validHuman);

            DrawError(errorMessage);
            DrawExportButton(string.IsNullOrEmpty(errorMessage));
        }

        private void ResetLogPath()
        {
            _userProfile ??= Environment.GetEnvironmentVariable("USERPROFILE");
            LogPath = $"{_userProfile}{VrcLogPathSuffix}";
            EditorUtility.SetDirty(_loader);
            UpdateRecordingFiles();
        }

        private void UpdateRecordingFiles(bool clearCache = false)
        {
            if (clearCache)
            {
                RecordingFileCache.Clear();
                RecordingDiskCache.Clear();
            }

            if (string.IsNullOrEmpty(LogPath) || !Directory.Exists(LogPath))
            {
                ClearRecordingFiles();
                return;
            }

            var logFilePaths = Directory.GetFiles(LogPath, "*.txt");
            List<RecordingFile> recordFileList = new();

            foreach (var filePath in logFilePaths)
            {
                recordFileList.Add(GetRecordingCacheEntry(filePath, clearCache).File);
            }

            _recordingFiles = recordFileList.OrderByDescending(file => file.LastWriteTime).ToArray();
            var newRecordingIndex = TrackSeenRecordings();

            if (_recordingFiles.Length == 0)
            {
                ClearRecordingFiles();
                return;
            }

            _recordingFileNames = _recordingFiles
                .Select(file => file.fileName)
                .ToArray();

            var selectedPath = SessionState.GetString(RecordingSelectionKey, string.Empty);
            var selectedIndex = Array.FindIndex(_recordingFiles,
                file => string.Equals(file.path, selectedPath, StringComparison.OrdinalIgnoreCase));
            if (newRecordingIndex >= 0)
                _loader.fileIndex = newRecordingIndex;
            else if (selectedIndex >= 0)
                _loader.fileIndex = selectedIndex;
            else
                SelectFirstHumrFile();
            SetCurrentRecordingFile();
        }

        private int TrackSeenRecordings()
        {
            var key = "DrSakuu.Humr.SeenRecordings." + RecordingSelectionKey;
            var folder = Path.GetFullPath(LogPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var json = SessionState.GetString(key, string.Empty);
            SeenRecordingState state = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { state = JsonUtility.FromJson<SeenRecordingState>(json); }
                catch (ArgumentException) { }
            }

            var initialized = state?.paths != null &&
                string.Equals(state.folder, folder, StringComparison.OrdinalIgnoreCase);
            var seen = new HashSet<string>(initialized ? state.paths : Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);
            var newRecordingIndex = -1;
            for (var i = 0; i < _recordingFiles.Length; i++)
            {
                var file = _recordingFiles[i];
                if (file.type != LogType.Humr) continue;
                if (seen.Add(Path.GetFullPath(file.path)) && initialized && newRecordingIndex < 0)
                    newRecordingIndex = i;
            }

            // Retain previously seen paths even when logs disappear temporarily.
            SessionState.SetString(key, JsonUtility.ToJson(new SeenRecordingState
            {
                folder = folder,
                paths = seen.ToArray()
            }));
            return newRecordingIndex;
        }

        private void ClearRecordingFiles()
        {
            _currentFile = null;
            _currentTakes = Array.Empty<RecordingTake>();
            _recordingFiles = null;
            _recordingFileNames = new[] { NoLogsOption };
        }

        private void SelectFirstHumrFile()
        {
            var humrIndex = Array.FindIndex(_recordingFiles, file => file.type == LogType.Humr);
            _loader.fileIndex = humrIndex >= 0 ? humrIndex : 0;
        }

        private void SetCurrentRecordingFile()
        {
            _currentTakes = Array.Empty<RecordingTake>();
            if (!HasRecordingFiles)
            {
                _currentFile = null;
                return;
            }

            _loader.fileIndex = Mathf.Clamp(_loader.fileIndex, 0, _recordingFiles.Length - 1);
            _currentFile = _recordingFiles[_loader.fileIndex];

            var previousPath = SessionState.GetString(RecordingSelectionKey, string.Empty);
            if (!string.Equals(previousPath, _currentFile.path, StringComparison.OrdinalIgnoreCase))
                _loader.targetIndex = 0;
            SessionState.SetString(RecordingSelectionKey, _currentFile.path);

            ScanTargets();
            ParseTakes();
        }

        private void ScanTargets()
        {
            if (_currentFile == null) return;

            GetCurrentCacheEntry();
        }

        private static (DateTime lastWriteTimeUtc, long length) GetFileVersion(string path)
        {
            var info = new FileInfo(path);
            return (info.LastWriteTimeUtc, info.Length);
        }

        private static RecordingCacheEntry GetRecordingCacheEntry(string path, bool bypassDiskCache = false)
        {
            var version = GetFileVersion(path);
            if (RecordingFileCache.TryGetValue(path, out var entry) && entry.Version == version)
                return entry;

            RecordingFileCache.Remove(path);
            entry = new RecordingCacheEntry
            {
                Version = version,
                File = HumrLogParser.CreateRecordingFile(path, bypassDiskCache)
            };

            if (GetFileVersion(path) == version)
                RecordingFileCache[path] = entry;
            return entry;
        }

        private static void DiscardChangedEntry(RecordingCacheEntry entry)
        {
            var path = entry.File.path;
            if (GetFileVersion(path) != entry.Version &&
                RecordingFileCache.TryGetValue(path, out var cached) && ReferenceEquals(cached, entry))
                RecordingFileCache.Remove(path);
        }

        private RecordingCacheEntry GetCurrentCacheEntry()
        {
            var entry = GetRecordingCacheEntry(_currentFile.path);
            _currentFile = entry.File;
            _recordingFiles[_loader.fileIndex] = _currentFile;
            _recordingFileNames[_loader.fileIndex] = _currentFile.fileName;
            if (_currentFile.Targets == null)
            {
                try
                {
                    _currentFile.Targets = HumrLogParser.ScanTargets(_currentFile);
                }
                finally
                {
                    DiscardChangedEntry(entry);
                }
            }
            return entry;
        }

        private void ParseTakes()
        {
            _currentTakes = Array.Empty<RecordingTake>();
            if (_currentFile == null) return;
            var entry = GetCurrentCacheEntry();
            if (_currentFile?.Targets == null || _currentFile.Targets.Length == 0) return;

            _loader.targetIndex = Mathf.Clamp(_loader.targetIndex, 0, _currentFile.Targets.Length - 1);

            var targetTuple = _currentFile.Targets[_loader.targetIndex];
            if (entry.Takes.TryGetValue(targetTuple, out var cachedTakes))
            {
                _currentTakes = cachedTakes;
                return;
            }

            try
            {
                var logLines = HumrLogParser.LoadHumrLogLines(_currentFile.path);

                if (targetTuple.frameType == FrameType.BoneRotationsV1)
                    logLines = HumrLogParser.ConvertFrameV1Lines(logLines, targetTuple.name);

                _currentTakes = HumrLogParser.ParseTakes(logLines, targetTuple);
                entry.Takes[targetTuple] = _currentTakes;
            }
            finally
            {
                DiscardChangedEntry(entry);
            }
        }

        private void DrawAdvancedSection()
        {
            ShowAdvanced = EditorGUILayout.Foldout(ShowAdvanced, "Advanced settings");
            if (!ShowAdvanced) return;

            EditorGUI.indentLevel++;
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.PrefixLabel("Log Path");

            if (GUILayout.Button(new GUIContent("↺", "Reset to default Log Path"), GUILayout.Width(50)))
                ResetLogPath();

            if (GUILayout.Button(new GUIContent(LogPath, "Open folder...")))
            {
                var currentDirectory = Directory.GetCurrentDirectory();

                try
                {
                    var selectedPath = EditorUtility.OpenFolderPanel("Select Log Folder", LogPath, string.Empty);
                    if (!string.IsNullOrEmpty(selectedPath))
                    {
                        LogPath = selectedPath;
                        EditorUtility.SetDirty(_loader);
                        UpdateRecordingFiles();
                    }
                }
                finally
                {
                    Directory.SetCurrentDirectory(currentDirectory);
                }
            }

            EditorGUILayout.EndHorizontal();

            HumrFbxExporterEditor.DrawFbxSettings();

            ShowFrameInfo = EditorGUILayout.Toggle(new GUIContent("Show frame info",
                    "Show number of frames and other information"),
                ShowFrameInfo);

            ReplaceExisting = (ReplaceExistingAction)EditorGUILayout.EnumPopup(
                new GUIContent(
                    "Replace existing",
                    "Choose what happens when an .anim or .fbx asset already exists."),
                ReplaceExisting);

            GUILayout.Space(EditorGUIUtility.singleLineHeight);
            EditorGUI.indentLevel--;
        }

        private bool DrawLogFilePopup()
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.PrefixLabel("Recording Log File");
            if (GUILayout.Button("Refresh", GUILayout.Width(70)))
                UpdateRecordingFiles(true);

            EditorGUI.BeginChangeCheck();
            _loader.fileIndex = EditorGUILayout.Popup(_loader.fileIndex, _recordingFileNames);

            EditorGUILayout.EndHorizontal();

            if (!HasRecordingFiles) return false;

            if (EditorGUI.EndChangeCheck())
                SetCurrentRecordingFile();

            return true;
        }

        private static void SetError(ref string errorMessage, string message)
        {
            if (string.IsNullOrEmpty(errorMessage))
                errorMessage = message;
        }

        private bool TryDrawTargetSelection(ref string errorMessage)
        {
            if (_currentFile == null)
            {
                SetError(ref errorMessage, "No log file selected.");
                return false;
            }

            if (_currentFile.Targets == null)
            {
                SetError(ref errorMessage, "Please select the log file again.");
                ScanTargets();
                return false;
            }

            if (_currentFile.Targets.Length == 0)
            {
                SetError(ref errorMessage, "No recording targets found.");
                return false;
            }

            _loader.targetIndex = Mathf.Clamp(_loader.targetIndex, 0, _currentFile.Targets.Length - 1);

            var targetOptions = _currentFile.Targets
                .Select(targetTuple => $"{FrameTypeToDisplayName(targetTuple.frameType)}: {targetTuple.name}")
                .ToArray();

            EditorGUI.BeginChangeCheck();
            _loader.targetIndex = EditorGUILayout.Popup("Recording Target", _loader.targetIndex, targetOptions);
            if (EditorGUI.EndChangeCheck())
                ParseTakes();

            return true;
        }

        private static void DrawError(string errorMessage)
        {
            if (!string.IsNullOrEmpty(errorMessage))
                EditorGUILayout.HelpBox(errorMessage, MessageType.Error);
        }

        private void ValidateCurrentRecording(ref string errorMessage)
        {
            switch (_currentFile.type)
            {
                case LogType.NoData:
                    SetError(ref errorMessage, "No HUMR data found.");
                    break;
                case LogType.Corrupt:
                    SetError(ref errorMessage, "HUMR data is corrupt.");
                    break;
            }
        }

        private static string FrameTypeToDisplayName(FrameType frameType)
        {
            return frameType switch
            {
                FrameType.BoneRotationsV1 => "BoneRotations v1",
                FrameType.BoneRotationsV2 => "BoneRotations v2",
                FrameType.ObjectV2 => "Object v2",
                _ => "Unknown"
            };
        }

        private bool ValidateHumanAnimator()
        {
            if (!IsHumanoidBoneTarget(CurrentRecorderType)) return true;

            var animator = _loader.Animator;
            var isHumanoidAvatar = animator != null && animator.avatar != null && animator.avatar.isHuman;
            return isHumanoidAvatar;
        }

        private static bool IsHumanoidBoneTarget(RecorderType recorderType)
        {
            return recorderType == RecorderType.BoneRotations;
        }

        private void DrawTakeSummary(ref string errorMessage, bool validHuman)
        {
            if (_currentTakes.Length == 0)
            {
                SetError(ref errorMessage, "No takes found");
                return;
            }

            var fpsPopupContent = new GUIContent("Output FPS",
                "Set the frames per second of the exported .anims and clips in .fbx.");

            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginChangeCheck();
            _fpsPopupIndex = EditorGUILayout.Popup(fpsPopupContent, _fpsPopupIndex, _fpsOptions);

            if (EditorGUI.EndChangeCheck() && _fpsPopupIndex < _fpsValues.Length) AnimFps = _fpsValues[_fpsPopupIndex];

            if (_fpsPopupIndex == _fpsOptions.Length - 1)
                AnimFps = EditorGUILayout.FloatField(AnimFps);

            EditorGUILayout.EndHorizontal();

            AnimFps = Mathf.Max(1f, AnimFps);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Include in .fbx", GUILayout.MinWidth(90));
            GUILayout.Label(new GUIContent("Type:", "Animation type for .anim exports only."), GUILayout.Width(35));
            AnimType = (AnimRigType)EditorGUILayout.EnumPopup(AnimType, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            using var disabledScope = new EditorGUI.DisabledScope(!validHuman);
            foreach (var take in _currentTakes)
            {
                EditorGUILayout.BeginHorizontal();
                var frameCount = take.FrameCount;
                var simpleTakeSummary = $"{take.takeName}: {take.length:F2} seconds";
                var frameInfoSummary =
                    $"{take.takeName}: {take.length:F2} seconds, {frameCount} frames, {frameCount / take.length:F2} fps";
                var takeContent = new GUIContent(ShowFrameInfo ? frameInfoSummary : simpleTakeSummary);
                take.includeInFbx = GUILayout.Toggle(take.includeInFbx, takeContent);
                if (GUILayout.Button(new GUIContent("Export .anim"), GUILayout.Width(100)))
                {
                    var animationTimestamp = PathUtils.GetDateTimeFromFileName(_currentFile.fileName);
                    ExportAnim(take, animationTimestamp);
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private GameObject CreateTempExportObject()
        {
            var tempLoaderObject = Instantiate(_loader.gameObject);
            tempLoaderObject.name = _loader.gameObject.name;
            var avatar = _loader.Animator != null ? _loader.Animator.avatar : null;
            if (avatar != null && avatar.isValid && avatar.isHuman)
            {
                var skeleton = avatar.humanDescription.skeleton;
                if (skeleton != null && skeleton.Length > 0 && !string.IsNullOrEmpty(skeleton[0].name))
                    tempLoaderObject.name = skeleton[0].name;
            }
            tempLoaderObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _loader = tempLoaderObject.GetComponent<HumrRecordingLoader>();
            if (_loader.Animator == null) _loader.gameObject.AddComponent<Animator>();
            return tempLoaderObject;
        }

        private void ExportAnim(RecordingTake take, string logTimestamp)
        {
            var originalLoader = _loader;
            var tempLoaderObject = CreateTempExportObject();

            AnimationClip takeClip;
            try
            {
                takeClip = CreateAnimationClip(take);
            }
            finally
            {
                _loader = originalLoader;
                DestroyImmediate(tempLoaderObject);
            }

            if (takeClip == null) return;

            var sourceName = originalLoader.gameObject.name;
            var animationName = PathUtils.BuildAnimationName(take, logTimestamp, sourceName);
            takeClip.name = animationName;
            var animationAssetPath = GetAssetPath(
                "Animations", take.targetName, animationName, "anim");
            animationAssetPath = ResolveExistingAssetPath(animationAssetPath, ReplaceExisting);

            AnimationClipFactory.SaveAnimationAsset(takeClip, animationAssetPath);
        }

        private AnimationClip CreateAnimationClip(RecordingTake take)
        {
            if (AnimType == AnimRigType.Generic)
                return CreateGenericClip(take, _loader.Animator, AnimFps);

            return take.recorderType switch
            {
                RecorderType.BoneRotations =>
                    AnimationClipFactory.PopulateHumanoidClip(take, _loader.Animator, AnimFps),
                RecorderType.Object =>
                    AnimationClipFactory.PopulateObjectClip(take, AnimFps),
                _ => throw new NotImplementedException($"Unsupported recorder type: {take.recorderType}")
            };
        }

        private void DrawExportButton(bool enabled)
        {
            using var disabledScope = new EditorGUI.DisabledScope(!enabled);

            if (GUILayout.Button("Export .fbx"))
                ExportFbx();
        }

        private static AnimationClip CreateGenericClip(RecordingTake take, Animator animator, float fps)
        {
            return take.recorderType switch
            {
                RecorderType.BoneRotations =>
                    AnimationClipFactory.PopulateBoneRotationsClip(take, animator, fps),
                RecorderType.Object =>
                    AnimationClipFactory.PopulateObjectClip(take, fps),
                _ => throw new NotImplementedException($"Unsupported recorder type: {take.recorderType}")
            };
        }

        private void ExportFbx()
        {
            if (_currentFile == null || _currentTakes.Length == 0 || !ValidateHumanAnimator()) return;

            var sourceName = _loader.gameObject.name;
            var filePath = _currentFile.path;
            var target = _currentFile.Targets[_loader.targetIndex];
            var fileName = $"{sourceName}_{PathUtils.GetDateTimeFromFileName(filePath)}";
            var exportPath = GetAssetPath("FBXs", target.name, fileName, "fbx");
            var exporter = _loader.GetComponent<HumrFbxExporter>();
            var temporary = exporter == null;
            try
            {
                if (temporary)
                {
                    exporter = _loader.gameObject.AddComponent<HumrFbxExporter>();
                    exporter.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
                }
                HumrFbxExporterEditor.Export(exporter, exportPath, IsHumanoidBoneTarget(target.recorderType),
                    (animator, controller, ownedClips) =>
                    {
                        foreach (var take in _currentTakes)
                        {
                            if (!take.includeInFbx) continue;
                            var clip = CreateGenericClip(take, animator, AnimFps);
                            if (clip == null) continue;
                            ownedClips.Add(clip);
                            clip.name = PathUtils.BuildAnimationName(take, filePath, sourceName);
                            controller.AddClipToController(clip);
                        }
                    });
            }
            finally
            {
                if (temporary && exporter != null) DestroyImmediate(exporter);
            }
        }
    }
}
