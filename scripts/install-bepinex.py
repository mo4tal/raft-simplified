#!/usr/bin/env python3
"""Önbellekteki BepInEx 5 (win_x64) arşivini yerel Raft kurulumuna geri alınabilir biçimde kurar veya kaldırır."""

from __future__ import annotations

import argparse
import json
import sys
import zipfile
from datetime import datetime, timezone
from pathlib import Path

from config import BEPINEX_CACHE_DIR, IS_WINDOWS, RAFT_DIR, STEAM_LAUNCH_OPTIONS, ensure_bepinex_core_config


def find_cached_zip(cache_dir: Path) -> Path | None:
    if not cache_dir.is_dir():
        return None
    zips = sorted(cache_dir.glob("BepInEx_*.zip"))
    return zips[-1] if zips else None


def _is_config_member(member: str) -> bool:
    norm = member.replace("\\", "/").lstrip("/")
    return norm.startswith("BepInEx/config/")


def install(
    zip_path: Path,
    raft_dir: Path,
    manifest_path: Path,
    dry_run: bool,
    force_config: bool = False,
) -> int:
    if not (raft_dir / "Raft.exe").is_file():
        print(f"Geçerli Raft dizini değil (Raft.exe yok): {raft_dir}", file=sys.stderr)
        return 1

    with zipfile.ZipFile(zip_path, "r") as zf:
        members = [m for m in zf.namelist() if not m.endswith("/")]
        if dry_run:
            print(f"[DRY-RUN] {zip_path.name} -> {raft_dir} ({len(members)} dosya)")
            for m in members[:20]:
                print(f"  + {m}")
            if len(members) > 20:
                print(f"  ... (+{len(members) - 20} dosya daha)")
            return 0

        installed_files: list[str] = []
        preserved_configs: list[str] = []
        raft_root = raft_dir.resolve()
        for member in members:
            dest = (raft_dir / member).resolve()
            if not dest.is_relative_to(raft_root):
                raise RuntimeError(f"Güvenli olmayan zip yolu engellendi: {member}")
            if _is_config_member(member) and dest.exists() and not force_config:
                preserved_configs.append(member)
                continue
            dest.parent.mkdir(parents=True, exist_ok=True)
            with zf.open(member, "r") as src, dest.open("wb") as out:
                out.write(src.read())
            installed_files.append(member)

    manifest_path.parent.mkdir(parents=True, exist_ok=True)
    manifest = {
        "source_zip": zip_path.name,
        "raft_dir": str(raft_dir),
        "installed_at": datetime.now(timezone.utc).isoformat(),
        "files": installed_files,
    }
    manifest_path.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    bep_cfg_updated = ensure_bepinex_core_config(raft_dir)

    print(f"BepInEx 5 kuruldu ({len(installed_files)} dosya) -> {raft_dir}")
    if bep_cfg_updated:
        print("BepInEx yaşam döngüsü zırhı yapılandırıldı (HideManagerGameObject = true).")
    if preserved_configs:
        print(f"Mevcut {len(preserved_configs)} yapılandırma dosyası korundu (--force-config ile üzerine yazılabilir).")
    if IS_WINDOWS:
        print("\nWindows'ta Steam Başlatma Seçeneği eklemenize gerek yoktur; Steam'den Raft'ı doğrudan başlatabilirsiniz.")
    else:
        print("\nLinux / Steam Proton için gerekli Başlatma Seçeneği:")
        print(f"  {STEAM_LAUNCH_OPTIONS}")
    return 0


def uninstall(raft_dir: Path, manifest_path: Path, dry_run: bool) -> int:
    if not manifest_path.is_file():
        print(f"Kurulum manifesti bulunamadı: {manifest_path}", file=sys.stderr)
        return 1
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    files = manifest.get("files", [])
    if dry_run:
        print(f"[DRY-RUN] Kaldırılacak {len(files)} dosya ({raft_dir})")
        return 0

    removed = 0
    for rel in files:
        target = raft_dir / rel
        if target.is_file():
            target.unlink()
            removed += 1
    manifest_path.unlink()
    print(f"{removed} BepInEx dosyası kaldırıldı. (BepInEx/config ve log klasörleri korundu.)")
    return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Yerel Raft kurulumuna BepInEx 5 kurar veya kaldırır.")
    parser.add_argument("--zip", dest="zip_path", type=Path, default=None, help="Kullanılacak BepInEx zip dosyası.")
    parser.add_argument("--raft-dir", type=Path, default=RAFT_DIR, help="Hedef Raft oyun dizini.")
    parser.add_argument("--uninstall", action="store_true", help="Manifest kaydına göre BepInEx dosyalarını kaldır.")
    parser.add_argument("--force-config", action="store_true", help="Mevcut BepInEx/config dosyalarının üzerine yaz.")
    parser.add_argument("--dry-run", action="store_true", help="Değişiklik yapmadan önizle.")
    args = parser.parse_args(argv)

    manifest_path = BEPINEX_CACHE_DIR / "installed-manifest.json"
    if args.uninstall:
        return uninstall(args.raft_dir, manifest_path, args.dry_run)

    zip_path = args.zip_path or find_cached_zip(BEPINEX_CACHE_DIR)
    if zip_path is None or not zip_path.is_file():
        print(
            "Önbellekte BepInEx 5 zip arşivi bulunamadı. Önce şunu çalıştırın:\n"
            "  python3 scripts/fetch-bepinex.py",
            file=sys.stderr,
        )
        return 1

    return install(zip_path, args.raft_dir, manifest_path, args.dry_run, force_config=args.force_config)


if __name__ == "__main__":
    raise SystemExit(main())
