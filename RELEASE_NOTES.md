# Lazuli Desktop Locomotion Fix v1.0.0

First stable release, based on the v0.2.0 implementation accepted by the user on 2026-12-15.

- Fixes 34 movement nodes: 17 standing, 9 crouching, 8 prone.
- Preserves vendor idle poses, RestoreTracking, other Playable Layers and native face-tracking configuration.
- Non-destructive generated assets, original Base restore, incremental upgrade from v0.1.1, and repeat-apply no-op.
- Bilingual Unity Editor UI.

## Install
Import `Lazuli-Desktop-Locomotion-Fix.unitypackage` into a VCC avatar project. Select the avatar root, open **Tools > Lazuli > Desktop Locomotion Fix**, Analyze, then Generate and apply fix. Save the scene/prefab. Already repaired v0.2.0 projects do not need reapplication.

## Validation
16/16 user-reported desktop movement checks passed (standing, crouching, prone, transitions, jump/landing and movement with webcam tracking enabled). See [validation record](https://github.com/Iu-yang1/Lazuli-Desktop-Locomotion-Fix/blob/main/docs/validation.md). Facial expression recognition, skirt physics and explicit restore/Undo tests remain unverified. No changes to accepted animation logic in v1.0.0.

MIT applies to the tool only; no vendor or SDK animation files are bundled. Not affiliated with Elychiffon or VRChat.
