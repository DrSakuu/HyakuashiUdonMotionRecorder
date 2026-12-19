# New log format

## Plan

- Versioned log lines that explain the type of each field
- METADATA: information about the take like target framerate and recording coordinate space.
- CALIBRATION: per-take calibration data like EyeHeight and BonePositions. PlayerRecorder logs it at the start of the take, 5 seconds after starting, and at the end of the take.
- HEADER: field layout for FRAME lines
- FRAME: recorded frames, v3 identifier: `FRAMEv3`, v2 identifier: `RECORDING`, v1 identifier: `HUMR:`.
- END: metadata available only after recording has ended, like total duration and frames.
- HEADERv1, HEADERv2, and HEADERv3 are all logged on Start() regardless of which version is in use.
- `RecorderType` describes what a recorder captures and has two values: `BoneRotations` and `Object`.

## Data format

### Grammar

```text
line        = "[HUMR] " line-type *(";" field)
line-type = "METADATAv" 1*DIGIT / "CALIBRATIONv" 1*DIGIT / "HEADERv" 1*DIGIT / "FRAMEv" 1*DIGIT / "ENDv" 1*DIGIT
field       = key "=" value
key         = 1*(ALPHA / DIGIT / "_")
value       = *(escaped character)
reserved    = "\" / ";" / "|" / "=" / CR / LF
```

- `[HUMR]` stays first so existing filtering/tools can find the line.
- line type and version are the first tokens after the tag; they are not `key=value` pairs.
- Split fields on unescaped `;`.
- Split key/value on the first unescaped `=`.
- Split vector/quaternion components on `,`.
- Split list entries on `|`.
- Use invariant culture for all numbers.
- Major version only on the wire. Optional fields cover minor changes.
- A `FRAME` line always starts with `TakeId` so every frame can be assigned to a take before the rest of the columns are interpreted.
- `TakeId` is `<RecorderId>-<TakeIndex>` and is repeated on every frame.
- `Bones` lists the bone names in `HumanBodyBones` enum order and defines the order of both `BonePositions` and `BoneRotations`.

### v3 Field descriptions

| Field | Scope | Notes |
|---|---|---|
| `LineType` | all | `METADATAv3`, `CALIBRATIONv3`, `HEADERv3`, `FRAMEv3`, or `ENDv3`. |
| `TakeId` | all | `<RecorderId>-<TakeIndex>`. RecorderId is a stable hash generated on Start(). |
| `RecorderType` | Meta/Frame | `BoneRotations` or `Object`. Literal wire tokens. |
| `FrameType` | Meta/Frame | `BoneRotationsV1`, `BoneRotationsV2`, or `ObjectV2`. |
| `TargetName` | Meta/Frame | Escaped. Decode for UI. |
| `StartedAt` | Meta | Unix seconds start time, human/debug only. Do not use for grouping. |
| `TargetFramerate` | Meta | Requested rate. `0` means every frame; negative means disabled/invalid. |
| `Space` | Meta | `World`, `Local`, or `RecordingStart`. |
| `OriginPosition` / `OriginRotation` | Meta | Reference transform at take start for non-world spaces. |
| `Bones` | Meta | `\|`-separated `HumanBodyBones` names in enum index order: `Hips\|LeftUpperLeg\|RightUpperLeg\|...\|RightLittleDistal\|UpperChest`.  |
| `EyeHeight` | Calibration | `VRCPlayerApi.GetAvatarEyeHeightAsMeters()`. `0` for object recordings. |
| `RootPosition` | Calibration | Vector in `x,y,z` format in the recorded `Space`, for scale and floor estimation. |
| `BonePositions` | Calibration | `\|`-separated vectors in `x,y,z` format in the recorded `Space`, in `Bones` order. |
| `TakeTime` | Calibration/Frame/End | Seconds since take start. |
| `TimeDuration` | Frame | Length of the recorded frame in seconds. Useful for debugging performance. |
| `HipPosition` | Frame | Vector in `x,y,z` format in the recorded `Space`. |
| `BoneRotations` | Calibration/Frame | `\|`-separated quaternions in `x,y,z,w` format, in `Bones` order. |
| `Position` / `Rotation` / `Scale` | Frame | Object recording transform values. Scale is always local scale. |
| `Frames` | End | Precalculated number of frames for display in loader. |
| `EndReason` | End | `ManualStopped`, `AvatarChanged`, `EyeHeightChanged`, `PlayerLeft`, `Error`, `Unknown`. Missing end line is normal. |

### v3 Log format

Not finalized, investigate benefits of binary data for reduced frame data size.

```text
[HUMR] METADATAv3;TakeId=8f3a2c-3;RecorderType=BoneRotations;FrameType=BoneRotationsV2;TargetName=Sakuu;StartedAt=1796300000;TargetFramerate=30;Space=World;Bones=Hips|LeftUpperLeg|RightUpperLeg|...
[HUMR] CALIBRATIONv3;TakeId=8f3a2c-3;TakeTime=0.000000;EyeHeight=1.65;RootPosition=0,0,0;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...;BoneRotations=0.000000,0.000000,0.000000,1.000000|0.000000,-0.076719,0.000000,0.997053|...
[HUMR] HEADERv3;TakeId;TakeTime;FrameDuration;FrameData
[HUMR] FRAMEv3;8f3a2c-3;1.234567;0.033333;TODO
[HUMR] ENDv3;TakeId=8f3a2c-3;Duration=23.23;Frames=698;EndReason=ManualStopped
```

### v2 Log format

FRAME identifier: `RECORDING`. `;` is used as separator for both fields and list entries.

```text
[HUMR] METADATAv2;FrameIdentifier=RECORDING;RecorderType=BoneRotations;TargetName=DrSakuuCuddles;TakeTimestamp=1796300000;TargetFramerate=30;Space=World;Bones=Hips|LeftUpperLeg|RightUpperLeg|...
[HUMR] CALIBRATIONv2;RecorderType=BoneRotations;TargetName=DrSakuuCuddles;TakeTimestamp=1796300000;TakeTime=0.000000;EyeHeight=1.65;RootPosition=0,0,0;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...;BoneRotations=0.000000,0.000000,0.000000,1.000000|0.000000,-0.076719,0.000000,0.997053|...
[HUMR] HEADERv2;RecorderType;TargetName;TakeTimestamp;TakeTime;HipPosition;BoneRotations
[HUMR] RECORDING;BoneRotations;DrSakuuCuddles;1797346942;1.701802;-1.171398,0.635264,1.461411;0.000000,-0.076719,0.000000,0.997053;-0.076911,0.036817,0.996341,0.005847;...
[HUMR] ENDv2;RecorderType=BoneRotations;TargetName=DrSakuuCuddles;TakeTimestamp=1796300000;Duration=23.23;Frames=698;EndReason=ManualStopped
```

### v1 Log format

FRAME identifier: `HUMR:`. `,` is used as a separator for both fields and values. Note that there is no separator between TargetName and TakeTime, VRChat display names cannot contain `.` character so use it to split the TargetName from the TakeTime, cutting the last digit from TargetName into TakeTime. 

```text
[HUMR] METADATAv1;TargetName=DrSakuuCuddles;TargetFramerate=30;Bones=Hips|LeftUpperLeg|RightUpperLeg|...
[HUMR] CALIBRATIONv1;TargetName=DrSakuuCuddles;TakeTime=0.000000;EyeHeight=1.65;RootPosition=0,0,0;BonePositions=0,0.923854,0|1.15865,0.479845,0.000000|...;BoneRotations=0.000000,0.000000,0.000000,1.000000|0.000000,-0.076719,0.000000,0.997053|...
[HUMR] HEADERv1;TargetNameTakeTime,HipPosition,BoneRotations
HUMR:DrSakuuCuddles1.442514,-0.0006418,0.9830620,0.0221306,0.0080724,-0.0046767,0.0001345,0.9999565,0.0463355,0.0183013,0.9987446,0.0052588,-0.0115986,0.9973868,...
[HUMR] ENDv1;TargetName=DrSakuuCuddles;Duration=23.23;Frames=698;EndReason=PlayerLeft
```
