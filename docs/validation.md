# Validation

Run `python -m unittest discover -s tests -v`. Private archives can be compared locally:
```sh
python tests/verify_vendor.py "/path/Lazuli 2.0.2.zip" "/path/Lazuli.zip" "/path/Lazuli_v2.2.1.zip"
```
Never upload vendor archives to CI.

## User-reported VRChat acceptance — 2026-12-15

Unity 2022.3.22f1, Windows desktop, Lazuli v2.2.1, plugin v0.2.0. Standing checks carried forward from v0.1.1 and regression tested in v0.2.0. User explicitly accepted the release.

| Group | Check | Result |
| --- | --- | --- |
| Standing | Forward, backward, lateral movement | PASS |
| Standing | Running | PASS |
| Standing | Original idle | PASS |
| Standing | Movement with webcam tracking enabled | PASS |
| Crouching | Forward | PASS |
| Crouching | Backward | PASS |
| Crouching | Lateral | PASS |
| Crouching | Diagonal | PASS |
| Crouching | Return to idle | PASS |
| Prone | Forward | PASS |
| Prone | Backward | PASS |
| Prone | Lateral | PASS |
| Prone | Return to idle | PASS |
| Transitions | Standing/crouching/prone | PASS |
| Transitions | Standing regression | PASS |
| Transitions | Jump and landing | PASS |

16/16 user-reported movement checks passed. Earlier Unity analysis resolved all 17 standing references with zero unresolved; v0.2.0 was applied and tested in the client. These are user observations, not automated Unity tests.

## Remaining verification (not release acceptance blockers)
- Explicit restore/Undo and save/reopen regression in Unity, clean install on other SDK versions, full blend tree inspection.
- Prone diagonal fidelity beyond the reported tests.
- Facial expression recognition (eye movement reported working; webcam expression capture not confirmed), skirt physics, other avatar features and performance.
- CI runs Python static checks and packages the editor source; it does not compile Unity or run VRChat.

v1.0.0 keeps the accepted v0.2.0 movement logic unchanged.
