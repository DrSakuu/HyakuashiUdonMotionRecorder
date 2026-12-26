# Changelog[^format]

## [2.2.3] - 2026-12-26

### Added

- AI disclosure

### Fixed

- Fbx Exporter 4.2.1 compatability

## [2.2.2] - 2026-12-16

### Fixed

- Export binary FBX so keys with flat tangents are not misinterpreted

## [2.2.1] - 2026-12-03

### Changed

- Separate FBX export component

### Fixed

- Verify player validity in recorder

### Removed

- Unnecessary file metadata handling code

## [2.2.0] - 2026-11-20

### Added

- World, Local and Recording Start transform spaces

### Changed

- Select newest HUMR log file when created
- Split take on avatar or height change
- Hide documentation and source assets from Unity editor
- Use material variant for HUMR-Chan face

### Fixed

- Restore log file access times during HUMR detection
- Hide unused player name in PlayerRecorder inspector

## [2.1.2] - 2026-11-11

### Added

- Save log type cache to disk

### Changed

- Save recording selection per avatar definition

### Fixed

- Ensure quaternion continuity when parsing

## [2.1.1] - 2026-11-09

### Fixed

- Reduce calls to GetComponent\<Animator>
- Cache parsed takes
- Batch curve construction and linear tangent updates
- Reduce frame parsing allocations with spans and reusable buffers
- Use PropertyCurves to build AnimationClips

## [2.1.0] - 2026-10-03

Improved loader interface with more options and export animation files as Humanoid AnimationClips.

### Known issues

- Humanoid AnimationClips don't have foot IK information
- Hips and feet flip sometimes in .fbx exports

### Added

- Toggle for world absolute position recording
- Button to refresh Log Files and reset Log Path
- Buttons to export individual takes as .anim
- Toggles to include individual animations in .fbx
- Toggle to show frame information
- Choose exported animation frame rate
- Replace or rename existing animation assets
- Add RecorderListener for UI updates

### Changed

- Save settings in EditorPrefs
- Output Humanoid AnimationClips

### Fixed

- Set Loader to editor only to not prevent VRChat upload
- Cache created recording files
- Store takes as an array, better name handling
- Remove Animator requirement from Object recording export
- Unity 6 .fbx import
- Keep recording interval fixed to target framerate
- Resample exported keys to match output framerate

### Since 2.1.0-beta.2

- Choose exported animation frame rate
- Replace or rename existing animation assets
- Keep recording interval fixed to target framerate
- Resample exported keys to match output framerate
- Add RecorderListener for UI updates

## [2.1.0-beta.2] - 2026-9-24

### Added

- Toggle to show frame information

### Changed

- Save settings in EditorPrefs
- Output Humanoid AnimationClips

### Fixed

- Unity 6 .fbx import

## [2.1.0-beta.1] - 2026-09-15

### Added

- Toggle for world absolute position recording
- Button to refresh Log Files and reset Log Path
- Buttons to export individual takes as .anim
- Toggles to include individual animations in .fbx

### Fixed

- Set Loader to editor only to not prevent VRChat upload
- Cache created recording files
- Store takes as an array, better name handling
- Remove Animator requirement from Object recording export

## [2.0.0] - 2026-09-08

A complete rewrite of the codebase so new features can be implemented more easily. Uses a new log format:

```txt
[HUMR] RECORDING;{TargetType};{TargetName};{TakeTimestamp};{RecordTime};{objects[]}
```

v2 can read pre-2.0.0 logs, but not write them.

> [!WARNING]
> Remove old pre-2.0.0 files before importing: `Packages/HUMR OutputLogLoader` and `Prefabs`, `ReadMe`, `Scenes` and `Scripts` in `Assets/HUMR` folder. This is done automatically if installed using VPM.

### Added

- VRChat Package Manager support
- Button to explore log file path button in advanced foldout
- Add recording button to `PlayerRecorder.prefab`
- GitHub Action to build package
- Load Object recordings
- Camera recorder
- Show help box on error
- Ping created assets
- HUMR-Chan sample avatar
- Public world as a sample
- Guides in documentation
- Recording origin marker
- Avatar scale warning

### Changed

- Move everything into `drsakuu.humr` namespace and Package
- Recordings can be loaded without VRChat SDK
- Toggles to export .fbx or .anim or both
- Keep original XZ position for .fbx import settings
- Add TargetName to animation name
- Select newest HUMR log file automatically, sort in reverse order
- Show which log files have HUMR data
- Select player DisplayName from a popup

### Fixed

- Export animations relative to Animator transform
- Clone a temporary avatar for export
- Explicit include .fbx extension to delete temp file
- Only change .fbx animationType on export
- Do not start recording until avatar loads
- Open log file as read-only

### Removed

- Record all players (to be added later)

### Since 2.0.0-beta.5

- BaseRecorder: Record only when RecordIsReady
- Full code cleanup
- Translate documentation and world to Japanese

## [2.0.0-beta.5] - 2026-09-01

### Added

- PlayerRecorder: Origin marker, avatar scale warning

### Changed

- Loader: Create temp loader object for loading

### Fixed

- Loader: Recollect takes when target index changes
- Loader: Load Legacy recordings

## [2.0.0-beta.4] - 2026-08-28

### Added

- HUMR-Chan sample avatar
- Guides in documentation

## [2.0.0-beta.3] - 2026-08-24

### Changed

- Move to DrSakuu namespace
- Add TargetName to animation name

## [2.0.0-beta.2] - 2026-08-24

### Added

- Load Object recordings
- Camera recorder
- Toggles to export .fbx or .anim or both
- Show help box on error
- Ping created assets

### Changed

- Keep original XZ position for .fbx import settings
- Select newest HUMR file automatically

### Fixed

- Export animations relative to Animator transform
- Restore original Animation Controller after export
- Explicit include .fbx extension to delete temp file
- Only change .fbx animationType on export

## [2.0.0-beta.1] - 2026-07-27

### Added

- HUMR Sample World

### Changed

- BaseRecorder: Use Unix timestamp as take number
- BaseRecorder: Start/stop recording on pickup use
- HumrRecordingLoader: Show target type in target popup
- New OutputLog format:

```txt
[HUMR] RECORDING;{TargetType};{TargetName};{TakeTimestamp};{RecordTime};{objects[]}
```

### Removed

- BaseRecorder: Remove UdonSharp dependency

## [2.0.0-beta.0] - 2026-07-16

### Added

- Button to explore log file path button in advanced foldout
- Add recording button to `PlayerRecorder.prefab`
- Load separate takes
- GitHub Action to build .unitypackage

### Changed

- Complete rewrite of the codebase
- Combine Recorder and OutputLogLoader `.unitypackage`s into `mukaderabbit.humr.unitypackage`
- New OutputLog format: Semicolons to separate different parameters, more metadata

```txt
[HUMR] RECORDING;{TargetName};{TakeNumber};{RecordingType};{RecordTime};{objects[]}
```

- Select newest log file automatically, sort in reverse order
- Show which log files have HUMR data
- Select player DisplayName from a popup

### Fixed

- Do not start recording until avatar loads
- Open log file as read-only
- Restore avatar pose after export

### Removed

- Record all players

## [VCC_1.1.1] - 2026-06-09

### 変更

- 選択と出力に日時を含める変更

### 修正

- `OutputLogLoader` を v1.1.1 に更新
- 地域による小数点表記の違いに対応。

## [VCC_1.1.0] - 2025-02-12

### 変更

- `OutputLogLoader` を v1.1.0 に更新
- VRChat 2025.1.2 (OPEN BETA)以降のログファイル形式に対応

### 削除

- 旧バージョンの説明書きとファイルを削除

## [VCC_1.0.0] - 2024-05-12

### 追加

- VCC向けに諸々を更新
- VCCに合わせて記載やフォルダ構造等を変更。
- VCC(U#1.0以上)向けに対応
- Unity2022.3.6f1で動作確認
- Q&Aを更新

## [1.3.2] - 2021-11-27

### 修正

- `Recorder` を v1.1.1 に更新
- DisplayNameにファイルパスに使用できない文字を使用していた場合に対応
- InteractRecorder.prefabのU#参照が外れていたのを修正
- 誤字を修正

## [1.3.1] - 2021-09-12

### 修正

- `OutputLogLoader` を v1.3.1 に更新
- v1.3でunitypackageに反映が漏れていた修正を反映

## [1.3] - 2021-04-27

### 変更

- `OutputLogLoader` を v1.3 に更新

### 修正

- ArmatureのScaleが(1,1,1)でないときに座標が正しく出力されない不具合を修正

## [1.2] - 2021-02-12

### 追加

- インタラクトでレコードの停止・再開を行えるInteractRecorderを追加

### 変更

- `Recorder` を v1.1 に更新
- `OutputLogLoader` を v1.2 に更新

### 修正

- VRCを落とさずに複数回記録した際に正常に出力されない不具合を修正
- ログファイル内に複数のレコードログが有った場合に分けて出力するように対応

## [1.1.1] - 2021-02-09

### 修正

- `OutputLogLoader` を v1.1.1 に更新
- TmpAniConへのパスの修正，clip名が空の時には適当な名前が付くように対応
- InteractRecorder.prefabのU#参照が外れていたのを修正,誤字を修正

## [1.1] - 2021-02-08

### 変更

- `OutputLogLoader` を v1.1 に更新

### 修正

- Quaternion補間が行われていない不具合を修正

## [1.0] - 2021-02-07

### 追加

- リリース

[2.2.3]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.2.2...v2.2.3
[2.2.2]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.2.1...v2.2.2
[2.2.1]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.2.0...v2.2.1
[2.2.0]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.1.2...v2.2.0
[2.1.2]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.1.1...v2.1.2
[2.1.1]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.1.0...v2.1.1
[2.1.0]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.1.0-beta.2...v2.1.0
[2.1.0-beta.2]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.1.0-beta.1...v2.1.0-beta.2
[2.1.0-beta.1]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0...v2.1.0-beta.1
[2.0.0]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.5...v2.0.0
[2.0.0-beta.5]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.4...v2.0.0-beta.5
[2.0.0-beta.4]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.3...v2.0.0-beta.4
[2.0.0-beta.3]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.2...v2.0.0-beta.3
[2.0.0-beta.2]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.1...v2.0.0-beta.2
[2.0.0-beta.1]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v2.0.0-beta.0...v2.0.0-beta.1
[2.0.0-beta.0]: https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/compare/v1.5.0...v2.0.0-beta.0

[^format]: The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
