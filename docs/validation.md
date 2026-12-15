# Validation

Run `python -m unittest discover -s tests -v`. Private archives can be compared locally:
```sh
python tests/verify_vendor.py "/path/Lazuli 2.0.2.zip" "/path/Lazuli.zip" "/path/Lazuli_v2.2.1.zip"
```
Never upload vendor archives to CI.

## User verification
v0.1.1: forward/back/side movement, running, original idle and movement with webcam enabled passed. Facial expression recognition is separate and not confirmed.

v0.2.0 pending:
- Import into Unity; stock Analyze: 17/9/8; existing v0.1.1: 0/9/8. Missing=0.
- Apply, save/reopen. Reanalyze 0/0/0. Reapply must report Already applied. Restore must return to original Base, not intermediate v0.1.1.
- Inspect all blend tree settings and idle references; confirm FX, Gesture, Action unchanged.
- Build & Test: crouch and prone forward/back/left/right/diagonal, release to idle, transitions standing-crouch-prone, then retest standing and webcam.
- Verify no SDK missing proxies or unresolved references. Static tests do not compile Unity C# or prove client animation fidelity.
