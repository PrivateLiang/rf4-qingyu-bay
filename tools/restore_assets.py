"""Recover only the baked graphics from the matching Qingyu Bay release (Python 3.11+)."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BUNDLES = ("bay.bundle", "qingyu.bundle")


def digest(path: Path) -> str:
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def restore(package: Path) -> None:
    hashes = {name: sha for sha, name in (line.split() for line in
              (ROOT / "SHA256SUMS.txt").read_text("utf-8").splitlines() if line.strip())}
    expected = next(value for name, value in hashes.items() if name.endswith(".zip"))
    if digest(package) != expected:
        raise SystemExit("安装包校验失败，请使用与当前源码标签配套的 Release ZIP。")
    assets = ROOT / "assets"
    baked = json.loads((ROOT / "authoring/bake.json").read_text("utf-8-sig"))["bundles"]
    if assets.is_symlink():
        raise SystemExit("请在干净的源码目录操作，assets 不能是链接。")
    with tempfile.TemporaryDirectory(dir=ROOT, prefix=".restore-") as temp:
        staged = Path(temp)
        with zipfile.ZipFile(package) as archive:
            for name in BUNDLES:
                target = assets / name
                if target.exists() or target.is_symlink():
                    if target.is_symlink() or not target.is_file() or digest(target) != baked[name]["sha256"]:
                        raise SystemExit(f"保留已有的 {name}，请改用干净的源码目录。")
                    continue
                with archive.open("assets/" + name) as src, (staged / name).open("xb") as dst:
                    shutil.copyfileobj(src, dst)
                if digest(staged / name) != baked[name]["sha256"]:
                    raise SystemExit(f"{name} 与 authoring/bake.json 不匹配。")
        assets.mkdir(exist_ok=True)
        for path in staged.iterdir():
            with path.open("rb") as src, (assets / path.name).open("xb") as dst:
                shutil.copyfileobj(src, dst)
    print("两份资源均已核对。可运行 python -B authoring/pack.py")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("package", type=Path, help="下载的地图运行包 ZIP")
    restore(parser.parse_args().package)
