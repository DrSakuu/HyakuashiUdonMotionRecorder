# Contributing to Hyakuashi Udon Motion Recorder

## Issues and feature requests

Check the [open issues](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/issues) and [milestones](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/milestones) to see if someone is already working on your idea.

For a bug, describe the steps that reproduce it, what you expected, and what happened. Include your HUMR, Unity, and OS versions. For recording bugs, include the VRChat Worlds SDK version and whether Logging was set to Full. For a feature request, describe what you're trying to do and how the change would help. [Open an issue](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/issues/new/choose).

## Set up

1. Fork the repository and clone your fork.
2. Create a Unity project using the Editor version listed in the [README](README.md#requirements). For recorder or sample world changes, use [ALCOM](https://vrc-get.anatawa12.com/alcom/) to install VRChat SDK - Worlds.
3. In the Unity Package Manager, choose **+ → Add package from disk** and select the clone's root `package.json`. 

The in-world recorders live in `Runtime/UdonSharp/`. The loader and exporter components live in `Runtime/CSharp/`, with their inspectors, log parser, and animation baking code in `Editor/`. When adding or moving a Unity asset, commit its `.meta` file with it so scenes and prefabs keep their references.

## Testing

### Recording

Drop the **PlayerRecorder.prefab** into your VRChat world scene or import **HUMR VRChat World** from the package's Samples tab. You can test in Play mode using VRChat SDK's ClientSim. Recording should produce `[HUMR] RECORDING;` lines in the Editor Console, but the recordings can't be loaded from there. Test in live VRChat using VRChat SDK's **Build & Test** in the Builder tab. Set Logging to **Full** in VRChat's Debug settings. Record multiple takes in the same session, then load the log in Unity Editor and check that all takes appear separately. [Full Recording guide](Documentation~/Recording/Recording.md)

### Loading and export

Use a saved VRChat log and a humanoid avatar matching the one in the recording. Add `HumrRecordingLoader` to the avatar's Animator GameObject and select the log. Export the affected format (`.anim` or `.fbx`) and preview the motion. If you change how the log is written or parsed, try a log saved before your change as well. [Full Loading guide](Documentation~/Loading/Loading.md)

## Pull requests

Keep the pull request focused on one change. Describe the behavior before and after, link the related issue if there is one, and say which Unity version and scene or recording you tested with. If the change affects how people record or export a take, update the corresponding guide in `Documentation~/`.

## AI contributions

AI-assisted and ai-autonomous contributions are permitted, including changes submitted without human review. Please mention in the pull request description if AI was used.
