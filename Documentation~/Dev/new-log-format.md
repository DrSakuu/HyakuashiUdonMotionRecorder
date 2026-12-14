# New log format

## Plan

- Versioned log lines that explain the type of each field
- METADATA, HEADER, FRAME and END lines
- HEADERv1, HEADERv2, and HEADERv3 are all logged on Start() regardless of which version is in use.
- METADATA is logged on the same frame as the first FRAME line so that BonePositions match with the BoneRotations and can be used for scale calculation.
- For v1 and v2 frames, keep old frame format and do not use FRAMEv1 or FRAMEv2 identifiers.

## Data format

### Grammar

```text
line        = "[HUMR] " line-type *(";" field)
record-type = "METADATAv" 1*DIGIT / "HEADERv" 1*DIGIT / "FRAMEv" 1*DIGIT / "ENDv" 1*DIGIT
field       = key "=" value
key         = 1*(ALPHA / DIGIT / "_")
value       = *(escaped character)
reserved    = "\" / ";" / "|" / "=" / CR / LF
```

- `[HUMR]` stays first so existing filtering/tools can find the line.
- `v3` and the record type are the first tokens after the tag; they are not `key=value` pairs.
- Split fields on unescaped `;`.
- Split key/value on the first unescaped `=`.
- Split vector/quaternion components on `,`.
- Split list entries on `|`.
- Use invariant culture for all numbers.
- Major version only on the wire. Optional fields cover minor changes.
- `HEADER` binds `TakeId`, `TargetType`, `TargetName` and stores the frame column order in `Columns`.
- A `FRAME` line always starts with `TakeId` so every frame can be assigned to a take before the rest of the columns are interpreted.
- `TakeId` is `<RecorderId>-<TakeIndex>` and is repeated on every frame.

### v3 Field descriptions

| Field | Scope | Notes |
|---|---|---|
| `LineType` | all | `METADATAv3`, `HEADERv3`, `FRAMEv3`, or `ENDv3`. Required for dispatch. |
| `TakeId` | all | `<RecorderId>-<TakeIndex>`. RecorderId is a stable hash generated on Start(). |
| `TargetType` | Meta/Frame | `BoneRotations` or `Object`. Literal tokens, not C# enum names. |
| `TargetName` | Meta/Frame | Escaped. Decode for UI. |
| `Columns` | Header | `\|`-separated frame column names. |
| `StartedAt` | Meta | Unix seconds start time, human/debug only. Do not use for grouping. |
| `TargetFramerate` | Meta | Requested rate. `0` means every frame; negative means disabled/invalid. |
| `Space` | Meta | `World`, `Local`, or `RecordingStart`. |
| `OriginPosition` / `OriginRotation` | Meta | Reference transform at take start for non-world spaces. |
| `EyeHeight` | Meta | `VRCPlayerApi.GetAvatarEyeHeightAsMeters()`. `0` for object recordings. |
| `Bones` | Meta | Expected `BonePositions` / `BoneRotations` count, normally 55. |
| `BonePositions` | Meta | `\|`-separated vectors in `x,y,z` format, recorded on first take frame for scale estimation. |
| `Time` | Frame/End | Seconds since take start. |
| `FrameTime` | Frame | Length of the recorded frame in seconds. Useful for debugging performance. |
| `HipPosition` | Frame | Vector in `x,y,z` format in the recorded `Space`. |
| `BoneRotations` | Frame | `\|`-separated quaternions in `x,y,z,w` format. |
| `Position` / `Rotation` / `Scale` | Frame | Object recording transform values. Scale is always local scale. |
| `Frames` | End | Precalculated number of frames for display in loader. |
| `EndReason` | End | `UserStopped`, `AvatarChanged`, `EyeHeightChanged`, `Error`, `Unknown`. Missing end line is normal. |

### v3 Log format

```text
[HUMR] METADATAv3;TakeId=8f3a2c-3;TargetType=BoneRotations;TargetName=Sakuu;StartedAt=1796300000;TargetFramerate=30;Space=World;EyeHeight=1.65;Bones=55;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...
[HUMR] HEADERv3;TakeId;Time;FrameTime;HipPosition;BoneRotations
[HUMR] FRAMEv3;8f3a2c-3;1.234567;0.033333;-1.171398,0.635264,1.461411;0.000000,-0.076719,0.000000,0.997053|-0.076911,0.036817,0.996341,0.005847|...
[HUMR] ENDv3;TakeId=8f3a2c-3;Time=23.23;Frames=698;EndReason=UserStopped
```

### v2 Log format

```text
[HUMR] METADATAv2;FrameIdentifier=RECORDING;TargetType=BoneRotations;TargetName=DrSakuuCuddles;TakeTimestamp=1796300000;TargetFramerate=30;Space=World;EyeHeight=1.65;Bones=55;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...
[HUMR] HEADERv2;TargetType;TargetName;TakeTimestamp;Time;HipPosition;BoneRotations
[HUMR] RECORDING;BoneRotations;DrSakuuCuddles;1797346942;1.701802;-1.171398,0.635264,1.461411;0.000000,-0.076719,0.000000,0.997053;-0.076911,0.036817,0.996341,0.005847;...
[HUMR] ENDv2;TargetType=BoneRotations;TargetName=DrSakuuCuddles;TakeTimestamp=1796300000;Time=23.23;Frames=698;EndReason=ManualStopped
```

### v1 Log format

```text
[HUMR] METADATAv1;TargetName=DrSakuuCuddles;TargetFramerate=30;EyeHeight=1.65;Bones=55;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...
[HUMR] HEADERv1;HUMR:TargetNameTime,HipPosition,BoneRotations
HUMR:DrSakuuCuddles1.442514,-0.0006418,0.9830620,0.0221306,0.0080724,-0.0046767,0.0001345,0.9999565,0.0463355,0.0183013,0.9987446,0.0052588,-0.0115986,0.9973868,-0.0617618,-0.0356485,0.0425171,-0.0660673,0.9967971,0.0149446,0.0015814,0.9947806,0.0662925,-0.0775540,0.0044233,0.3893225
[HUMR] ENDv2;TargetName=DrSakuuCuddles;Time=23.23;Frames=698;EndReason=PlayerLeft
```

## TODO

- [ ] Implement METADATAv2, HEADERv2, and ENDv2 logging in BaseRecorder.cs with minimal code changes
- [ ] Implement loading the new metadata into RecordingTake
- [ ] Implement writing v1 metadata and frames
- [ ] Load v1 logs into RecordingTake without converting first
