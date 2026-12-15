"""Compare private local vendor packages without extracting or distributing assets."""
import pathlib
import re
import sys
import tarfile
import zipfile
from test_mapping import mapping

TARGETS = {"Lazuli_StandingLocomotion.asset", "Lazuli_CrouchingLocomotion.asset",
           "Lazuli_ProneLocomotion.asset", "Lazuli_LocomotionLayer.controller"}
MOTION = re.compile(rb"(m_Motion: \{fileID: 7400000, guid: )([a-f0-9]{32})(, type: 2\})")

def load(path):
    entries = {}
    with zipfile.ZipFile(path) as archive:
        names = [name for name in archive.namelist() if pathlib.PurePosixPath(name).name == "Lazuli.unitypackage"]
        if len(names) != 1:
            raise ValueError("Expected one Lazuli.unitypackage in " + str(path))
        with archive.open(names[0]) as stream, tarfile.open(fileobj=stream, mode="r|gz") as package:
            for member in package:
                if not member.isfile() or member.size > 3_000_000:
                    continue
                parts = member.name.split("/")
                if len(parts) < 2 or parts[-1] not in {"asset", "pathname"}:
                    continue
                entries.setdefault(parts[-2], {})[parts[-1]] = package.extractfile(member).read()
    result = {}
    for guid, entry in entries.items():
        if "pathname" not in entry or "asset" not in entry:
            continue
        name = pathlib.PurePosixPath(entry["pathname"].decode().strip()).name
        if name in TARGETS or name.endswith(".anim"):
            if name in result:
                raise ValueError("Ambiguous asset " + name)
            result[name] = (guid, entry["asset"])
    return result

def verify(old, mid, new):
    pairs = dict(mapping())
    counts = {}
    old_idle = old["Lazuli_Stand_Still.anim"][0]
    new_idle = new["Lazuli_Stand_Still.anim"][0]
    assert old_idle == "f8b11175c3e229f49bbd6a7d6d62200b"
    assert new_idle == "32ea2e8db13d01e46bbf0c8a5d8b3866"
    assert new_idle not in pairs and old_idle not in pairs.values()
    assert not (set(pairs.values()) & {guid for guid, _ in old.values()}), "A mapped proxy is actually a vendor animation"
    for name in TARGETS:
        before, after = old[name][1], new[name][1]
        assert mid[name][1] == after, name + ": 2.2.x mismatch"
        def substitute(match):
            guid = match[2].decode()
            if guid not in pairs:
                return match[0]
            counts[name] = counts.get(name, 0) + 1
            return match[1] + pairs[guid].encode() + match[3]
        patched = MOTION.sub(substitute, after)
        # Normalize vendor idle identity for comparison only; the actual fix preserves it.
        normalized_old = before.replace(old_idle.encode(), new_idle.encode())
        assert patched == normalized_old, name + ": unexpected delta"
        assert patched.count(new_idle.encode()) == after.count(new_idle.encode()), name + ": idle changed"
    assert counts == {"Lazuli_StandingLocomotion.asset": 17}, counts
    for guid in pairs:
        clips = [content for asset_guid, content in new.values() if asset_guid == guid]
        assert len(clips) == 1 and re.search(rb"(?m)^    m_StopTime: 0\r?$", clips[0]), guid
    for name, clip_name, expected_count in [
        ("Lazuli_CrouchingLocomotion.asset", "Lazuli_Crouch_Still_Move.anim", 9),
        ("Lazuli_ProneLocomotion.asset", "Lazuli_Low_Crawl_Still_Move.anim", 8),
    ]:
        clip_guid, clip_data = new[clip_name]
        assert re.search(rb"(?m)^    m_StopTime: 0\r?$", clip_data), clip_name
        assert old[clip_name][0] == mid[clip_name][0] == clip_guid
        assert len([m for m in MOTION.finditer(new[name][1]) if m[2].decode() == clip_guid]) == expected_count
    print("Verified vendor baseline: 17 Standing, 9 Crouching, 8 Prone moving references; idle retained.")

if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit("Usage: verify_vendor.py OLD.zip MID.zip NEW.zip")
    verify(*(load(path) for path in sys.argv[1:]))
