"""Create a Unity import package containing only this tool's source."""
import gzip
import hashlib
import io
import pathlib
import tarfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
ASSET = "Assets/LazuliDesktopLocomotionFix/Editor/FixWindow.cs"

def guid(path):
    return hashlib.sha256(("LazuliDesktopLocomotionFix:" + path).encode()).hexdigest()[:32]

def add(tar, name, content):
    entry = tarfile.TarInfo(name)
    entry.size = len(content)
    tar.addfile(entry, io.BytesIO(content))

def build(destination):
    destination.parent.mkdir(parents=True, exist_ok=True)
    with destination.open("wb") as raw, gzip.GzipFile(fileobj=raw, filename="", mtime=0) as compressed, tarfile.open(fileobj=compressed, mode="w") as tar:
        for path in ("Assets/LazuliDesktopLocomotionFix", "Assets/LazuliDesktopLocomotionFix/Editor", ASSET):
            identifier = guid(path)
            folder = path != ASSET
            meta = "fileFormatVersion: 2\n" + "guid: " + identifier + "\n"
            meta += ("folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" if folder else
                     "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n")
            meta += "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
            add(tar, identifier + "/pathname", path.encode())
            add(tar, identifier + "/asset.meta", meta.encode())
            if not folder:
                add(tar, identifier + "/asset", (ROOT / path).read_bytes())

if __name__ == "__main__":
    build(ROOT / "dist/Lazuli-Desktop-Locomotion-Fix.unitypackage")
