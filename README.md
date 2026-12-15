# Lazuli Desktop Locomotion Fix

[中文说明](README.zh-CN.md)

An independent Unity Editor utility for keyboard locomotion in Lazuli. v1.0.0 repairs standing, crouching and prone movement without altering native face tracking, FX or vendor assets.

## Installation and upgrade
- Unity 2022.3.22f1 and VRChat Avatars SDK via Creator Companion.
- Obtain Lazuli separately from [Elychiffon](https://elychiffon.booth.pm/items/5255692).
- Download the [stable release unitypackage](https://github.com/Iu-yang1/Lazuli-Desktop-Locomotion-Fix/releases/latest) or import the generated unitypackage or copy Assets/LazuliDesktopLocomotionFix into your project's Assets folder.
- Select the avatar root in the scene or Prefab Mode, choose **Tools > Lazuli > Desktop Locomotion Fix**. Check the window title shows v1.0.0.
- Analyze, then Generate and apply fix. Stock 2.2.x: 17 Standing, 9 Crouching, 8 Prone, zero unresolved. Previously patched v0.1.1: 0 Standing, 9 Crouching, 8 Prone. No restore required before upgrading.
- Save the scene/prefab. Restore original Base returns to the pre-fix controller; generated files are retained.

## Design
Only Base is reassigned. Changed trees and controller are copied into unique folders under Assets/LazuliDesktopLocomotionFixGenerated. Previously fixed standing tree is reused on upgrade. Preserve vendor idle, RestoreTracking, thresholds, coordinates, playback rates, mirrors, state machine, tracking and other layers. Repeated apply with no remaining known static references is a no-op. SDK GUIDs must resolve before assignment.

2.0.2 and 2.2.x have identical crouching and prone tree references. Both use single-frame vendor movement clips. SDK directional proxy clips are selected by signed blend coordinates; backward reuses reversed forward clip. This extends the original standing repair, not a rollback to 2.0.2. See [VRChat proxy documentation](https://creators.vrchat.com/avatars/#proxy-animations) and [validation checklist](docs/validation.md).

All 16 desktop movement checks (standing, crouching, prone, transitions, jump/landing and movement with webcam tracking enabled) passed user testing on December 15, 2026, using v0.2.0. v1.0.0 changes only version metadata, documentation and release automation. Facial expression recognition and skirt physics are not certified by this test. No vendor or SDK animation assets redistributed. MIT applies to tool code only. Not affiliated with Elychiffon or VRChat.
