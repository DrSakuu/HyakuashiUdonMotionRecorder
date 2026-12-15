# Full take cache and share format

Status: proposal.

## Summary

The current disk cache only remembers whether a log contains HUMR data. The parsed takes live in
memory and are lost on domain reload. Sharing a recording currently means sending a VRChat log
that can be hundreds of megabytes, contains unrelated takes and players, and requires the recipient
to point HUMR at the log path.

Extend the cache into a full-take cache and use the same file as the share format:

- Cache each parsed target/take on disk, so selecting a log again does not read or parse the log.
- Write each target as a self-contained `.humrshare` file.
- Copy a cache file (or export a filtered one) and load it in another Unity project with HUMR
  installed.
- Add **Load shared file…** to the loader inspector. A shared file replaces the log as the input
  source; it does not require a log path, a VRChat SDK, or the original log.

The source log remains the authoritative input. The cache and share files are derived data and can
always be recreated from the log.

## Goals

- Persist all takes for a target, not only a "contains HUMR" flag.
- Restart Unity or switch projects without reparsing unchanged logs.
- Show the target list without scanning the log when a valid cache manifest exists.
- Make the cached payload the share payload. One reader and one writer, not two formats.
- Preserve everything the exporter needs: target identity, take metadata, coordinate space, origin,
  frame times, hip positions, bone rotations, object transforms, delta times, length and corruption
  state.
- Load a shared file in a project without VRChat logs and without the VRChat SDK.
- Refuse malformed/unsupported files with a readable message, never with an exception in the
  inspector.
- Keep the format versioned and forward-compatible: unknown optional fields are ignored, unknown
  major versions are rejected.
- Never put an absolute source path in a share file.

## Non-goals

- Replacing the in-world recorder.
- Embedding an avatar, rig or Unity scene. The recipient still needs a matching humanoid animator
  for humanoid exports.
- Signing or authenticating recordings. A share file is data, not a trust statement.
- Automatically uploading files. Sharing is a save/open-file workflow.
- Making `.anim` or `.fbx` files relocatable. Those remain normal Unity assets.
- Caching VRChat logs themselves. The full-take cache stores parsed results only.

## Definition of done

- [ ] A log's target list is served from the manifest after the first scan.
- [ ] Selecting a cached target reads only its `.humrshare` file, not the source log.
- [ ] A cache hit produces the same `RecordingTake` data as parsing the log.
- [ ] The cache is invalidated when the source, parser or cache schema changes.
- [ ] A target can be exported to a `.humrshare` file and loaded in a different Unity project.
- [ ] The loader can load a shared file with no log path configured.
- [ ] The shared file has no absolute paths and no unrelated targets.
- [ ] Corrupt, truncated and wrong-version files show an error and do not break the inspector.
- [ ] A shared file loaded from disk can be exported to `.anim` and `.fbx` exactly like a log.
- [ ] Documentation for Loading and Recording mentions the share workflow.

## Current behavior

- `Editor/RecordingDiskCache.cs` caches, per source log:
  `sourcePath`, `lastWriteTimeUtcTicks`, `fileSize` and `containsHumrData`.
  It is stored in `<project>/Library/HUMR/RecordingCache/<sha256(path)>.json`.
  `FormatVersion` is currently 2.
- `HumrRecordingLoaderEditor.RecordingFileCache` keeps `RecordingFile` and parsed
  `RecordingTake[]` in a static dictionary. It is an in-memory only cache and is lost on domain
  reload or Editor restart.
- `HumrLogParser.ScanTargets` and `ParseTakes` read the source log every time the in-memory cache is
  cold. Parsing is per target, so a log with many players is read once per selected target.
- The loader only enumerates `*.txt` files under `LogPath`. There is no way to supply takes without
  a log.
- `RecordingTake` contains `AnimationCurve` objects, which `JsonUtility` cannot serialize directly.

## Design overview

Use three layers:

1. **L1 - in memory**: the existing `RecordingFileCache`. Keep it for fast inspector repaints.
2. **L2 - source manifest**: a small per-log file with source identity, log type, target list and
   cache validity. This is all that is needed to populate the file popup.
3. **L3 - take bundle**: a `.humrshare` document containing full takes for one target. The same
   document is used by the disk cache and by shared files.

The source log is only read when L2 or L3 misses. A valid cache never opens the log.

```
UpdateRecordingFiles()
  -> load manifest (no log read)
  -> if missing/invalid: detect + scan log, write manifest

SetCurrentRecordingFile()
  -> targets come from the manifest (no log read)

ParseTakes()
  -> load target bundle (no log read, no parse)
  -> if missing/invalid: parse log target, write bundle
```

## Container

Proposal:

- Extension: `.humrshare`
- Content: a single JSON document, UTF-8, no BOM.
- Compression: gzip by default. The reader also accepts plain JSON for debugging and test fixtures.
  Compression is detected from the gzip magic bytes (`1F 8B`), not from the extension.
- No new package dependency. Use `System.IO.Compression.GZipStream` and `JsonUtility`.

A plain JSON file is useful for inspecting a shared take in a text editor and for checking in small
fixtures. A gzipped file is the normal sharing format.

If measurements later show that JSON parsing or file size is a problem, the next compatible option
is a ZIP container with a JSON manifest and binary frame blocks. The manifest carries a version and
payload encoding, so that can be added without changing the meaning of version 1 files. Do not add
binary payloads to version 1.

## Document schema

All numeric values use invariant culture. The schema is flat because `JsonUtility` does not support
dictionaries, nullable fields or jagged arrays.

```jsonc
{
  "magic": "HUMR-TAKES",
  "version": 1,
  "kind": "share",                  // "cache" or "share"
  "createdAtUtcTicks": 638000000000000000,
  "generator": {
    "package": "drsakuu.humr",
    "packageVersion": "2.3.0",
    "unityVersion": "2022.3.22f1",
    "parserVersion": 1
  },
  "source": {
    "path": "",                     // empty in a share file
    "fileName": "output_log_2026-12-13_12-00-00.txt",
    "size": 184467,
    "lastWriteTimeUtcTicks": 638000000000000000,
    "sha256": "…",                  // hash of the source log, optional for old caches
    "logFormat": "V3"
  },
  "targets": [
    {
      "format": "V3",               // V1, V2, V3
      "type": "BoneRotations",      // Legacy, BoneRotations, Object
      "name": "Sakuu",
      "takes": [
        {
          "takeId": "p42-1",
          "takeName": "Take1",
          "avatarName": "Sakuu",
          "startedAt": 1796300000,
          "endReason": "UserStopped",
          "declaredFrameCount": 698,
          "space": "World",
          "spaceKnown": true,
          "originPosition": [0, 0, 0],
          "originRotation": [0, 0, 0, 1],
          "targetFramerate": 30,
          "eyeHeight": 1.65,
          "boneCount": 55,
          "bonePositions": [0, 0.92, 0, 0, 1.1, 0], // flat x,y,z triples
          "hasMetadata": true,
          "hasEnd": true,
          "isCorrupt": false,
          "corruptionReason": "",
          "length": 23.23,
          "frameCount": 2,
          "frameTimes": [0, 0.033333],
          "deltaTimes": [0.033333, 0.033333],
          "bonePayload": {
            "rotationCounts": [55, 55],             // rotations recorded per frame
            "hipPositions": [0, 0.92, 0, 0, 0.93, 0],
            "rotations": [0, 0, 0, 1, 0, 0, 0, 1]   // flat x,y,z,w
          },
          "objectPayload": null
        }
      ]
    }
  ]
}
```

Arrays above are shortened for readability. A real bone take has 55 rotations per frame and a real
metadata block has 55 bone positions.

### Top-level fields

| Field | Required | Notes |
|---|---|---|
| `magic` | yes | `HUMR-TAKES`. Reject if absent. |
| `version` | yes | Container schema version. Start at 1. Reject unknown versions. |
| `kind` | yes | `cache` or `share`. Never used to change parsing. |
| `createdAtUtcTicks` | yes | `DateTime.UtcNow.Ticks`, diagnostic only. |
| `generator` | yes | Package, Unity and parser versions. `parserVersion` invalidates the cache. |
| `source` | yes | Provenance. `path` must be empty in a share file. |
| `targets` | yes | Sorted/grouped as in the loader. May be empty for a no-data cache. |

### Target fields

| Field | Notes |
|---|---|
| `format` | `V1`, `V2` or `V3`, matching `LogFormat`. |
| `type` | `Legacy`, `BoneRotations` or `Object`. Unknown values are skipped with a warning. |
| `name` | Decoded target name. JSON escaping handles `\ ; | =` and newlines. |
| `takes` | Full take documents. Order is the source order. |

### Take fields

| Field | Notes |
|---|---|
| `takeId` | Stable ID from the log (`p42-1`) or synthesized by the parser (`v2-…`). |
| `takeName` | Display name, currently `TakeN` when absent from the log. |
| `avatarName` | Inferred from the preceding avatar switch line, may be empty. |
| `startedAt` | Unix seconds, debug only. |
| `endReason`, `declaredFrameCount`, `hasEnd` | End-line information. Missing end line is normal. |
| `space`, `spaceKnown`, `originPosition`, `originRotation` | Coordinate interpretation. Defaults are World / zero / identity for old logs. |
| `targetFramerate` | Finite sentinel form: `0` means every frame, `-1` means disabled/unknown. `JsonUtility` cannot write `Infinity`. Decode with the same rule as the log parser. |
| `eyeHeight`, `boneCount`, `bonePositions` | Scale-estimation metadata. Flat x,y,z triples for positions. |
| `hasMetadata`, `isCorrupt`, `corruptionReason` | Preserve parser state so the loader can show the same warnings. |
| `length` | Take length in seconds. Must be finite and at least the last frame time. |
| `frameCount`, `frameTimes`, `deltaTimes` | Frame timing. `frameTimes.Length == deltaTimes.Length == frameCount`. `frameTimes` is authoritative. |
| `bonePayload` | Present for `BoneRotations` and `Legacy` takes. |
| `objectPayload` | Present for `Object` takes. |

### Payload layouts

`bonePayload`:

- `rotationCounts`: one entry per frame. Usually all 55. This preserves logs with a short final
  frame or a different recorder bone set.
- `hipPositions`: `frameCount * 3` floats, x,y,z per frame.
- `rotations`: `sum(rotationCounts) * 4` floats, x,y,z,w per recorded bone. Bones are ordered by
  `HumanBodyBones` index, not by name.

`objectPayload`:

- `positions`: `frameCount * 3` floats.
- `rotations`: `frameCount * 4` floats.
- `scales`: `frameCount * 3` floats.

Import converts frames back into `RecordingTake` objects with the same code paths that the parser
uses for `AddBoneCurveKeys` and `AddObjectCurveKeys`. Do not serialize `AnimationCurve` objects.
Do not rely on curve key introspection for timing; store `frameTimes`.

`deltaTimes[0]` is the first frame's `FrameTime` in the log parser, not necessarily
`frameTimes[0]`. Store both; do not derive one from the other.

## Validation and versioning

Readers validate before creating curves:

- `magic == "HUMR-TAKES"` and `version == 1`.
- All arrays are non-null and exactly the expected length.
- `frameCount >= 0`, `frameCount == frameTimes.Length == deltaTimes.Length`.
- `rotationCounts.Length == frameCount`; every count is in `0..HumanTrait.BoneCount`.
- `hipPositions.Length == frameCount * 3`;
  `rotations.Length == sum(rotationCounts) * 4`.
- Object payload lengths match `frameCount`.
- `frameTimes` are finite, non-negative and non-decreasing.
- `deltaTimes` are finite and non-negative.
- `length`, `eyeHeight`, positions, rotations and scales are finite. Reject `NaN` and `Infinity`;
  they are not valid in JSON and break interpolation.
- `take.length >= frameTimes[last]` (with a small tolerance).
- `bonePositions.Length % 3 == 0`.
- Unknown optional fields are ignored. An unknown `type` skips that target with a warning.
- Unknown major `version` rejects the whole file with a clear message.

Version policy:

- Version 1 is the only accepted version initially. A future minor field addition does not bump the
  version.
- Bump `version` only for an incompatible schema change.
- Bump `generator.parserVersion` whenever parsing or take reconstruction behavior changes. Cached
  files with a different parser version are stale and are reparsed. Share files remain readable;
  `parserVersion` is provenance, not a rejection reason.
- Keep old share files readable for at least one major version. Do not silently reinterpret old
  fields.

## Cache layout and lifecycle

Keep the existing cache root:

```
<project>/Library/HUMR/RecordingCache/
    <sourceHash>.manifest.json
    <sourceHash>.<targetHash>.humrshare
```

`sourceHash` is the existing SHA-256 of the normalized source path (uppercase on Windows).
`targetHash` is a SHA-256 of an unambiguous target key:

```
format + ";" + type + ";" + HumrLogger.EscapeField(targetName)
```

Escaping is required because target names may contain `;`, newlines and other reserved characters.

### Manifest

`RecordingDiskCache` format version 3:

```json
{
  "cacheVersion": 3,
  "sourcePath": "C:\\…\\output_log_2026-12-13_12-00-00.txt",
  "lastWriteTimeUtcTicks": 638000000000000000,
  "fileSize": 184467,
  "containsHumrData": true,
  "logType": "Humr",
  "parserVersion": 1,
  "targetsComplete": true,
  "targets": [
    {
      "format": "V3",
      "type": "BoneRotations",
      "name": "Sakuu",
      "hasTakeBundle": true
    }
  ]
}
```

- The manifest stays small; it is loaded for every log when the popup is built.
- `targetsComplete` becomes true only after a successful target scan. Until then the loader falls
  back to scanning the log.
- `hasTakeBundle` is a hint. The bundle header is still validated before use; a missing or corrupt
  bundle falls back to the log.
- A manifest for a log with no HUMR data has `containsHumrData: false` and no targets. It still
  avoids rescanning unchanged logs.
- Store `logType` (or enough information to reconstruct `Corrupt` / `NoData`) so the UI does not
  need the log to classify a cached file.

### Bundle files

- One bundle per source + target, containing one target.
- `kind: "cache"`, `source.path` contains the normalized absolute path, and `source` contains the
  source version and hash.
- A bundle is valid only if its header matches the manifest's source identity and target identity,
  and the bundle `version` and `parserVersion` are current.
- Write the bundle first, then update the manifest. A manifest must never point at a file that was
  not fully written.
- Write atomically using a temporary file in the cache directory and `File.Replace` / `File.Move`,
  like `RecordingDiskCache.Save` does today.
- Cache failures are non-fatal. The in-memory parse result remains usable.

### Invalidation

Invalidate a source when any of these differ:

- normalized source path
- `lastWriteTimeUtcTicks`
- `fileSize`
- cache schema version
- parser version

On invalidation, delete the old manifest and all `<sourceHash>.*` bundles, then rebuild on demand.
The existing **Refresh** button already clears the in-memory and disk caches; keep that behavior.
Its implementation must now delete both `*.manifest.json` and `*.humrshare`, not only `*.json`.
Existing format-2 `<sourceHash>.json` files are obsolete and can be ignored or removed on refresh.

If the source file is missing but a valid manifest and bundle remain, show the cached takes with a
warning that the log is missing. This is useful after VRChat log rotation. If the source path
reappears with a different version, invalidate normally.

Cache entries are derived data in `Library`, never in `Assets`. Do not put them in source control.
A **Clear cache** action in the Advanced section is optional but useful for debugging.

## Loader UI

Rename the source row from **Recording Log File** to **Recording Source**; it can now be a log or a
shared file.

### Load a share file

Add a **Load shared file…** button next to **Refresh**:

```
Recording Source   [Refresh] [Load shared file…] [log/share popup]
Recording Target   [V3: BoneRotations: Sakuu                v]
```

- Opens `EditorUtility.OpenFilePanelWithFilters` with `.humrshare` first, then all files.
- Loading does not require `LogPath` to exist.
- The loaded share appears as an entry in the same popup, for example
  `📦 HUMR_Sakuu_2026-12-13_Take1.humrshare (shared)`, and is selected.
- Include any loaded share in `_recordingFiles` so the existing `fileIndex`, target popup, take list
  and export paths continue to work.
- Keep the loaded share path in `SessionState` so it survives domain reload, like the current
  recording selection. Do not write a personal path into the scene or prefab.
- Add a small **Close shared file** button or drop the entry when the user selects a log. Do not
  require a log path to keep a share open.
- `_currentFile.fileName` comes from `source.fileName` when present, so exported animation names
  still contain the original log timestamp. Fall back to the share file name.

The existing Inspector flow should remain:

- Target popup reads `RecordingFile.Targets`.
- Take summary, per-take export, and `.fbx` export use the same `RecordingTake` objects.
- `ValidateCurrentRecording` gains a `Shared`/corrupt path and shows the same per-take warnings.

### Export a share file

Add an **Export shared file…** button next to the target selection (or under the take list):

- Default: export the current target and all of its takes. This is the common sharing case and keeps
  files small.
- Optional Advanced action: **Export all targets of this source**.
- Use a save panel. Default name:
  `HUMR_<sourceFileNameWithoutExtension>_<targetName>_<timestamp>.humrshare`.
- Sanitize the file name with `PathUtils.SanitizeFileName`.
- If a target is already cached, reuse the cached takes; otherwise parse the log first.
- Write `kind: "share"`, retain source file name, size, last-write time and hash for provenance,
  but set `source.path` to empty.
- Do not include unrelated targets or source lines.
- Show a confirmation with the saved path. A share file outside `Assets` is not an AssetDatabase
  asset, so do not use `AssetDatabase` APIs for it.

### What is shared

- The selected target's full takes: metadata, frames, timings, corruption flags.
- Target name and avatar name (already present in the recording).
- Original log file name and timestamp, source size, last-write time and SHA-256.
- The generator's package, Unity and parser versions.

Not shared:

- The absolute source path.
- Unselected targets or takes.
- The avatar, scene, materials, prefabs or Unity assets.
- Anything not present in `RecordingTake`.

Add a short note in the Loading guide that a shared file contains player/avatar names and should be
reviewed before publishing.

## Privacy and safety

A share file is untrusted input. The loader must:

- Check the file size before reading and cap decompressed bytes. Use a streaming gzip reader and stop
  at the limit to avoid a decompression bomb.
- Reject oversized documents with a readable message rather than allocating until the Editor dies.
- Validate array lengths before creating curves.
- Never throw from `OnInspectorGUI`; catch JSON, IO, `ArgumentException` and `OverflowException`.
- Never execute, import or overwrite an asset based on file contents. Export paths are still derived
  from the user's save panel and the sanitized target name.
- Never treat `sha256` as authentication. It is provenance only.

## Compatibility

- A project with HUMR installed can load an old or new share file as long as `version` is supported.
- Older HUMR versions cannot load `.humrshare`; the button does not exist there. This is expected.
- A newer package can read version 1 files.
- `RecorderType` and `LogFormat` strings reuse the existing wire names so old logs and new files agree.
- Humanoid exports still require a humanoid animator in the receiving project. Object exports work
  without one.
- Do not depend on `JsonUtility` serializing `AnimationCurve`, `Vector3` or `Quaternion`; the DTOs use
  only primitives and arrays.

## Testing

Add pure tests (or manual checks in the Editor while AGENTS.md restrictions apply) for:

- Parse a v1, v2 and v3 log, write a document, read it back, and compare metadata, take count,
  `FrameCount`, `length`, `deltaTimes`, frame times, hip positions and every bone rotation within a
  small epsilon.
- Same round trip for an Object take, including scale.
- Target names containing `;`, `|`, `=`, `\`, `%`, emoji and a newline.
- Multiple targets and interleaved takes.
- Missing metadata/end lines and corrupt/truncated takes.
- Wrong magic, wrong version, missing arrays, length mismatch, NaN/Infinity, oversized gzip.
- Cache hit with the source log moved or deleted.
- Cache invalidation on mtime, size and parser version changes.
- Load a share in a fresh Unity project with no VRChat SDK and no logs; export `.anim` and `.fbx`.
- Confirm a share file contains no absolute path and no unrelated target.
- Measure file size and load time for a 1-minute and a 30-minute 55-bone take. Record whether version
  1 JSON is acceptable or whether the binary payload follow-up is needed.

## Implementation plan

1. **Document model and codec**
   - Add serializable DTOs for the document, target, take, bone payload and object payload.
   - Add `RecordingTakeCodec` to convert `RecordingTake` <-> DTO. Reuse the parser's curve helpers.
   - Store `frameTimes` in the take model, or derive them once during conversion and keep them in the
     DTO.
   - Add a `RecordingDocumentReader`/`Writer` with validation, gzip sniffing and atomic write.
2. **Cache extension**
   - Bump `RecordingDiskCache.FormatVersion` to 3 and add a manifest with target summaries.
   - Add per-target bundles under `Library/HUMR/RecordingCache`.
   - Cache `ScanTargets` results; serve targets from the manifest.
   - Cache `ParseTakes` results; serve takes from bundles.
   - Add parser-version invalidation and source-missing behavior.
3. **Loader UI**
   - Add `RecordingSourceKind` (`Log`/`Shared`) to `RecordingFile` or a wrapper used by the editor.
   - Add **Load shared file…**, the shared entry in the source popup and the close action.
   - Add **Export shared file…** and the Advanced multi-target action.
   - Refactor `HumrRecordingLoaderEditor` so source loading, target scanning and take loading each
     have one path for logs and shares.
4. **Docs**
   - Update `Documentation~/Loading/Loading.md` and `.ja.md` with the share workflow.
   - Add a short note to `Documentation~/Recording/Recording.md` about where to find share files.
   - Add a CHANGELOG entry.
5. **Optional follow-up**
   - Binary frame blocks or ZIP container if measurements justify it.
   - Per-take selection for sharing.
   - Thumbnail/preview and target filtering for large multi-target bundles.

## Open questions

- Should the default share be one target (recommended) or every target in the log?
- Should corrupt takes be exported, or omitted with a warning?
- Should a loaded share be copied into the local cache, or stay a separate source?
- Is gzip JSON fast enough for 30+ minute takes, or should version 1 ship with binary frame blocks?
- What is the maximum supported document size and frame count for untrusted files?
- Should the cache keep entries whose source log is gone indefinitely, or offer an explicit
  "forget" action?
