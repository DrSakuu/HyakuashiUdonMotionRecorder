# Hyakuashi Udon Motion Recorder

[日本語](Documentation~/README/README.ja.md)

![HUMR Logo](Documentation~/README/Social.png)

HUMR is a motion capture tool that records user's movements into the VRChat log files and then exports them to FBX in a Unity project. This is version 2, which uses a new log format.

## Installation

### Requirements

- [PC version of VRChat](https://store.steampowered.com/app/438100/VRChat/)
- Unity Editor \[[2022.3.22f1](https://unity.com/releases/editor/whats-new/2022.3.22f1),[6000.0.67f1](https://unity.com/releases/editor/whats-new/6000.0.67f1)\]
- FBX Exporter `>= 4.2.1` - Installed automatically from Unity Registry

#### Optional packages

- [VRChat SDK](https://creators.vrchat.com/sdk/) `>= 3.10.0` - Required for recording in a custom world

### Install via Unity package

The VRChat SDK is not needed to load recordings and export them as `.fbx`. If you want to do it without VPM, download [the `.unitypackage` from releases](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/releases/latest) and import it into a Unity project.

### VRChat Package Manager

Install from [Sakuu's VPM Listing](https://drsakuu.github.io/vpm-listing/): <a href="https://drsakuu.github.io/vpm-listing/"><img src="Documentation~/README/AddToVCC.png" alt="Add to VCC" height="24"></a> (with [ALCOM](https://vrc-get.anatawa12.com/alcom/)).

## Usage

### Recording

*Full guide: [Recording.md](Documentation~/Recording/Recording.md)*

> [!IMPORTANT]
> You need to set Logging to Full in the VRChat Debug settings for HUMR recording to work.

Either use [the public world](https://vrchat.com/home/launch?worldId=wrld_1fbb2fea-788e-43a8-a588-8ee7edf8e680) or add the HumrPlayerRecorder prefab to your [VRChat World project](https://creators.vrchat.com/worlds/).

![Recording an animation with HUMR in VRChat](Documentation~/Recording/HumrRecordingStart.gif)

### Loading

*Full guide: [Loading.md](Documentation~/Loading/Loading.md)*

Add the HumrRecordingLoader Component to an animator with a human avatar. Select the VRChat log file you recorded earlier and export the takes as either .fbx or .anim.

![Loading an animation in Unity](Documentation~/Loading/HUMRLoading.gif)

### Advanced guides

Applying the animation to an avatar: [Avatar.md](Documentation~/Avatar/Avatar.md)

Recording camera motion: [Camera.md](Documentation~/Camera/Camera.md)

## Changelog

[CHANGELOG.md](Documentation~/CHANGELOG.md)

## Contributing

*Full guide: [CONTRIBUTING.md](CONTRIBUTING.md)*

[Issues](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/issues) and [Pull requests](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/pulls) are welcome! There's already a lot of features planned for [v2.3](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/milestone/4) and [further](https://github.com/DrSakuu/HyakuashiUdonMotionRecorder/issues/5)!

## AI disclosure

HUMR is developed with AI assistance using OpenCode and DeepSeek models. AI agents write the code, and AI is also used for translation. The maintainer tests the code and writes the documentation.

## License

[MIT License](LICENSE.md)
