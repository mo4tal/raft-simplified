#!/usr/bin/env python3
"""Yerel Raft (Windows AppData veya Linux Proton) kayıt dosyalarını tarih damgalı arşiv olarak yedekler."""

from __future__ import annotations

import argparse
import sys
import tarfile
import zipfile
from datetime import datetime
from pathlib import Path

from config import BACKUPS_DIR, IS_WINDOWS, SAVE_USER_DIR


def resolve_format(requested: str, out_path: Path | None) -> str:
    if out_path is not None:
        name = out_path.name.lower()
        if name.endswith(".zip"):
            return "zip"
        if name.endswith(".tar.gz") or name.endswith(".tgz"):
            return "tar.gz"
    if requested != "auto":
        return requested
    return "zip" if IS_WINDOWS else "tar.gz"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Raft yerel kayıt (User/) klasörünü yedekler.")
    parser.add_argument("--source", type=Path, default=SAVE_USER_DIR, help="Yedeklenecek Raft User klasörü.")
    parser.add_argument("--out", type=Path, default=None, help="Çıktı arşiv yolu (.zip veya .tar.gz).")
    parser.add_argument(
        "--format",
        choices=("auto", "zip", "tar.gz"),
        default="auto",
        help="Arşiv biçimi (varsayılan: Windows'ta zip, Linux'ta tar.gz).",
    )
    parser.add_argument("--dry-run", action="store_true", help="Arşiv oluşturmadan dosya sayısını göster.")
    args = parser.parse_args(argv)

    if not args.source.is_dir():
        print(f"Raft kayıt klasörü bulunamadı: {args.source}", file=sys.stderr)
        return 1

    files = sorted(p for p in args.source.rglob("*") if p.is_file())
    fmt = resolve_format(args.format, args.out)
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    ext = "zip" if fmt == "zip" else "tar.gz"
    out_path = args.out or (BACKUPS_DIR / f"raft-saves-{stamp}.{ext}")

    if args.dry_run:
        print(f"[DRY-RUN] {len(files)} kayıt dosyası ({fmt}) -> {out_path}")
        return 0

    out_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = out_path.with_name(out_path.name + ".tmp")
    try:
        if fmt == "zip":
            with zipfile.ZipFile(tmp_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
                for item in files:
                    rel = item.relative_to(args.source)
                    zf.write(item, arcname=str(Path("User") / rel))
        else:
            with tarfile.open(tmp_path, "w:gz") as tar:
                tar.add(args.source, arcname="User")
        tmp_path.replace(out_path)
    except Exception:
        if tmp_path.exists():
            tmp_path.unlink()
        raise

    print(f"Kayıt yedeği alındı ({len(files)} dosya): {out_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
