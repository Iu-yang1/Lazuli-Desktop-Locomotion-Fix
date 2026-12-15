# Validation

## Static
Run `python -m unittest discover -s tests -v`. For private vendor ZIP regression verification run:

```sh
python tests/verify_vendor.py "/path/Lazuli 2.0.2.zip" "/path/Lazuli.zip" "/path/Lazuli_v2.2.1.zip"
```

Vendor archives must remain local, never commit or upload them to CI.

## Unity / VRChat (not yet executed)

1. Import into a clean VCC 2022.3.22f1 project with Lazuli 2.2.1 and supported Avatars SDK; confirm no Console compilation errors.
2. Select scene avatar and Analyze: stock reference count 17+0, missing=0; both vendor idle references preserved. Test 2.0.2 and confirm no replacements.
3. Apply; inspect generated Standing tree node positions, time scales and mirror flags, compare all other playable layers and original controller hashes. Save/reopen project and verify generated references persist.
4. Apply twice: second call must not duplicate or overwrite the generated controller. Restore, save, reopen; check original reference. Test Unity Undo after apply and restore.
5. Build & Test, not public upload: WASD, Shift, diagonal movement, stopping, crouch, prone, jump and landing. Compare with 2.0.2. With Selfie Expression off/on verify face tracking and movement coexist. Verify existing expression menu and PhysBones.
6. Repeat with a missing SDK proxy, an already animated customized clip, and an avatar using default Base; confirm no broken assignment and useful diagnostics.

A green packaging workflow is not evidence of Unity compilation or runtime success.
