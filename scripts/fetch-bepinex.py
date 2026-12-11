#!/usr/bin/env python3
"""Resmi GitHub BepInEx 5.4.x win_x64 sürümünü cache/bepinex/ içine indirir ve SHA-256 doğrulaması kaydeder."""

from __future__ import annotations

import argparse
import hashlib
import json
import sys
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

from config import BEPINEX_CACHE_DIR

RELEASES_API = "https://api.github.com/repos/BepInEx/BepInEx/releases?per_page=20"
USER_AGENT = "RaftSimplified/1.0"


def find_latest_bepinex5_asset() -> tuple[str, str, str]:
    req = urllib.request.Request(RELEASES_API, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=20) as resp:
        releases = json.loads(resp.read().decode("utf-8"))

    for rel in releases:
        if rel.get("prerelease") or rel.get("draft"):
            continue
        tag = str(rel.get("tag_name", ""))
        if not tag.startswith("v5."):
            continue
        for asset in rel.get("assets", []):
            name = str(asset.get("name", ""))
            if name.startswith("BepInEx_win_x64_5.") and name.endswith(".zip"):
                return tag, name, str(asset["browser_download_url"])
    raise RuntimeError("GitHub releases içinde kararlı BepInEx 5 win_x64 zip varlığı bulunamadı.")


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Resmi BepInEx 5 (win_x64) arşivini önbelleğe indirir.")
    parser.add_argument("--check-only", action="store_true", help="İndirmeden en güncel sürüm bilgisini göster.")
    parser.add_argument("--url", default=None, help="GitHub API yerine doğrudan indirme URL'si kullan.")
    parser.add_argument("--out-dir", type=Path, default=BEPINEX_CACHE_DIR, help="Önbellek dizini.")
    args = parser.parse_args(argv)

    if args.url:
        tag = "custom"
        asset_name = args.url.rstrip("/").split("/")[-1]
        download_url = args.url
    else:
        tag, asset_name, download_url = find_latest_bepinex5_asset()

    if args.check_only:
        print(f"Sürüm: {tag}")
        print(f"Dosya: {asset_name}")
        print(f"URL:   {download_url}")
        return 0

    args.out_dir.mkdir(parents=True, exist_ok=True)
    target = args.out_dir / asset_name
    tmp = target.with_suffix(".zip.part")

    print(f"İndiriliyor: {download_url}")
    req = urllib.request.Request(download_url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=60) as resp, tmp.open("wb") as out:
        while True:
            chunk = resp.read(65536)
            if not chunk:
                break
            out.write(chunk)
    tmp.replace(target)

    digest = sha256_file(target)
    manifest = {
        "tag": tag,
        "filename": asset_name,
        "url": download_url,
        "sha256": digest,
        "size_bytes": target.stat().st_size,
        "downloaded_at": datetime.now(timezone.utc).isoformat(),
    }
    (args.out_dir / "manifest.json").write_text(
        json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    print(f"Kaydedildi: {target}")
    print(f"SHA-256:    {digest}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
