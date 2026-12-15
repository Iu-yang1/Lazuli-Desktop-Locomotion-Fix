# Lazuli Desktop Locomotion Fix

[中文说明](README.zh-CN.md)

An independent Unity Editor utility for the standing locomotion regression observed in Lazuli 2.2.0/2.2.1. Restores the VRChat SDK proxy references used in 2.0.2 without replacing the avatar or its face-tracking configuration.

## Installation

- Unity 2022.3.22f1 and VRChat Avatars SDK via Creator Companion.
- Obtain Lazuli separately from [Elychiffon](https://elychiffon.booth.pm/items/5255692).
- Download the repository ZIP, and copy its `Assets/LazuliDesktopLocomotionFix` folder into your Unity project's Assets folder. Alternatively import the unitypackage from a successful GitHub Actions artifact.
- Open the avatar in the scene or Prefab Mode, select its root, then choose **Tools > Lazuli > Desktop Locomotion Fix**.
- Choose **Analyze**, review the report, then **Generate and apply fix**. For unmodified 2.2.x stock assets expect 17 Standing movement replacements, zero RestoreTracking replacements and zero unresolved motions.
- Save the scene/prefab. To undo later, use **Restore original Base** (or Unity Undo). Generated assets remain on disk to avoid breaking other references.

Only Base is reassigned. The original controller and standing tree are copied into a unique folder under Assets/LazuliDesktopLocomotionFixGenerated. Original model, expressions, FX, tracking, crouch/prone, footwear settings and other layers remain unchanged. If SDK proxy GUIDs cannot be resolved, the report explains the missing references and no patch is assigned. Modified dynamic clips are left alone.

## Evidence and limitations

The three supplied vendor packages were inspected locally. 2.0.2 -> 2.2.1 changes 18 Standing motion references and one RestoreTracking motion reference, but two of these references point to vendor-owned Lazuli_Stand_Still clips (different GUIDs in each version), not SDK proxies. The patch replaces only the 17 moving nodes and preserves both current idle references. Eleven unique SDK proxies were resolved in the user’s Unity project. Crouching and Prone trees are byte-identical across the two versions; this is a standing locomotion patch, not a redesign of crouch, crawl or jump. The two inspected 2.2.x controllers and standing trees are identical. Proxy clips may be static in Unity; the [VRChat documentation](https://creators.vrchat.com/avatars/#proxy-animations) explains client substitution.

No vendor assets, SDK clips, model data or original controller YAML are redistributed. GUID mappings refer to assets already installed by the user. The MIT license applies to this tool only. Not affiliated with Elychiffon or VRChat.

Static regression validation is provided in `tests/`. Unity compilation, SDK GUID resolution in the installed SDK, Build & Test and in-client behavior still require verification. See [test checklist](docs/validation.md).
