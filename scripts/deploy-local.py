#!/usr/bin/env python3
"""Derlenmiş mod DLL'lerini yerel Raft BepInEx/plugins/RaftSimplified klasörüne atomik kopyalar."""

from __future__ import annotations

import argparse
import shutil
import sys
import time
from pathlib import Path

from config import BEPINEX_LOG, BEPINEX_PLUGINS_DIR, MODS_DIR, PLAYER_LOG, list_mod_projects


def find_built_dlls(mods_dir: Path, configuration: str) -> list[Path]:
    dlls: list[Path] = []
    for csproj in list_mod_projects(mods_dir):
        mod_dir = csproj.parent
        candidate = mod_dir / "bin" / configuration / f"{csproj.stem}.dll"
        if candidate.is_file():
            dlls.append(candidate)
    return dlls


def atomic_copy(src: Path, dst: Path) -> None:
    dst.parent.mkdir(parents=True, exist_ok=True)
    tmp = dst.with_suffix(dst.suffix + ".tmp")
    shutil.copy2(src, tmp)
    tmp.replace(dst)


def watch_logs() -> int:
    log_file = BEPINEX_LOG if BEPINEX_LOG.is_file() else PLAYER_LOG
    if not log_file.is_file():
        print(f"İzlenecek log dosyası bulunamadı: {BEPINEX_LOG} / {PLAYER_LOG}", file=sys.stderr)
        return 1
    print(f"Log izleniyor (çıkmak için Ctrl+C): {log_file}")
    with log_file.open("r", encoding="utf-8", errors="replace") as f:
        f.seek(0, 2)
        try:
            while True:
                line = f.readline()
                if line:
                    print(line, end="", flush=True)
                else:
                    time.sleep(0.25)
        except KeyboardInterrupt:
            return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Derlenmiş Raft mod DLL'lerini yerel BepInEx plugins klasörüne dağıtır.")
    parser.add_argument("--config", default="Release", choices=("Release", "Debug"), help="Derleme yapılandırması.")
    parser.add_argument("--mods-dir", type=Path, default=MODS_DIR, help="Mod kaynak dizini.")
    parser.add_argument("--plugins-dir", type=Path, default=BEPINEX_PLUGINS_DIR, help="Hedef plugins dizini.")
    parser.add_argument("--dry-run", action="store_true", help="Kopyalamadan listele.")
    parser.add_argument("--watch-log", action="store_true", help="Dağıtım sonrası BepInEx/Player logunu izle.")
    args = parser.parse_args(argv)

    dlls = find_built_dlls(args.mods_dir, args.config)
    if not dlls:
        print(
            f"Dağıtılacak derlenmiş mod bulunamadı ({args.mods_dir} / bin/{args.config}/*.dll).\n"
            "Henüz mod yoksa `make new-mod NAME=...`, varsa `make build` çalıştırın.",
            file=sys.stderr,
        )
        return 1

    for dll in dlls:
        dst = args.plugins_dir / dll.name
        if args.dry_run:
            print(f"[DRY-RUN] {dll} -> {dst}")
        else:
            atomic_copy(dll, dst)
            print(f"Kopyalandı: {dst}")

    if args.watch_log and not args.dry_run:
        return watch_logs()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
