#!/usr/bin/env python3
"""Yerel Raft (Proton) kayıt dosyalarını tarih damgalı .tar.gz arşivine yedekler."""

from __future__ import annotations

import argparse
import sys
import tarfile
from datetime import datetime
from pathlib import Path

from config import BACKUPS_DIR, SAVE_USER_DIR


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Raft yerel kayıt (User/) klasörünü yedekler.")
    parser.add_argument("--source", type=Path, default=SAVE_USER_DIR, help="Yedeklenecek Raft User klasörü.")
    parser.add_argument("--out", type=Path, default=None, help="Çıktı .tar.gz yolu.")
    parser.add_argument("--dry-run", action="store_true", help="Arşiv oluşturmadan dosya sayısını göster.")
    args = parser.parse_args(argv)

    if not args.source.is_dir():
        print(f"Raft kayıt klasörü bulunamadı: {args.source}", file=sys.stderr)
        return 1

    files = [p for p in args.source.rglob("*") if p.is_file()]
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    out_path = args.out or (BACKUPS_DIR / f"raft-saves-{stamp}.tar.gz")

    if args.dry_run:
        print(f"[DRY-RUN] {len(files)} kayıt dosyası -> {out_path}")
        return 0

    out_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = out_path.with_suffix(".gz.tmp")
    with tarfile.open(tmp_path, "w:gz") as tar:
        tar.add(args.source, arcname="User")
    tmp_path.replace(out_path)

    print(f"Kayıt yedeği alındı ({len(files)} dosya): {out_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
