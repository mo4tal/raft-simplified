#!/usr/bin/env python3
"""Raft Simplified geliştirme ortamı sağlık denetçisi."""

from __future__ import annotations

import argparse
import json
import shutil
from pathlib import Path

from config import (
    BEPINEX_CACHE_DIR,
    BEPINEX_DIR,
    BEPINEX_LOG,
    DIST_DIR,
    MODS_DIR,
    PLAYER_LOG,
    PROJECT_NAME,
    PROJECT_ROOT,
    RAFT_ASSEMBLY_CSHARP,
    RAFT_DIR,
    RAFT_LOCAL_LOW_DIR,
    SAVE_USER_DIR,
    count_managed_dlls,
    find_dotnet,
    find_ilspycmd,
    list_mod_projects,
    read_steam_build_id,
    read_unity_version,
)


def collect_report() -> dict[str, object]:
    dotnet_path = find_dotnet()
    ilspy_path = find_ilspycmd()
    managed_count = count_managed_dlls()
    mod_projects = [str(p.relative_to(PROJECT_ROOT)) for p in list_mod_projects()]
    bepinex_zips = (
        sorted(p.name for p in BEPINEX_CACHE_DIR.glob("BepInEx_*.zip"))
        if BEPINEX_CACHE_DIR.is_dir()
        else []
    )
    dist_zips = sorted(p.name for p in DIST_DIR.glob("*.zip")) if DIST_DIR.is_dir() else []

    return {
        "project": {
            "name": PROJECT_NAME,
            "root": str(PROJECT_ROOT),
            "git_initialized": (PROJECT_ROOT / ".git").is_dir(),
            "mods_count": len(mod_projects),
            "mods": mod_projects,
            "dist_packages": dist_zips,
        },
        "raft": {
            "dir": str(RAFT_DIR),
            "installed": RAFT_ASSEMBLY_CSHARP.is_file(),
            "unity_version": read_unity_version(),
            "steam_build_id": read_steam_build_id(),
            "managed_dll_count": managed_count,
            "proton_appdata_exists": RAFT_LOCAL_LOW_DIR.is_dir(),
            "player_log_exists": PLAYER_LOG.is_file(),
            "save_user_dir_exists": SAVE_USER_DIR.is_dir(),
        },
        "bepinex": {
            "installed_locally": (BEPINEX_DIR / "core" / "BepInEx.dll").is_file()
            and (RAFT_DIR / "winhttp.dll").is_file(),
            "log_exists": BEPINEX_LOG.is_file(),
            "cached_archives": bepinex_zips,
        },
        "toolchain": {
            "python3": shutil.which("python3"),
            "git": shutil.which("git"),
            "zip": shutil.which("zip"),
            "unzip": shutil.which("unzip"),
            "curl": shutil.which("curl"),
            "dotnet": str(dotnet_path) if dotnet_path else None,
            "ilspycmd": str(ilspy_path) if ilspy_path else None,
        },
    }


def badge(ok: bool, warn: bool = False) -> str:
    if ok:
        return "[OK]"
    return "[UYARI]" if warn else "[EKSİK]"


def print_human(report: dict[str, object]) -> None:
    proj = report["project"]  # type: ignore[index]
    raft = report["raft"]  # type: ignore[index]
    bep = report["bepinex"]  # type: ignore[index]
    tools = report["toolchain"]  # type: ignore[index]

    print(f"=== {proj['name']} Ortam Sağlık Raporu ===")
    print(f"{badge(proj['git_initialized'])} Proje kökü: {proj['root']} (git: {proj['git_initialized']})")
    print(
        f"{badge(raft['installed'])} Raft kurulumu: {raft['dir']} "
        f"(Unity {raft['unity_version'] or '?'}, Build {raft['steam_build_id'] or '?'}, "
        f"{raft['managed_dll_count']} Managed DLL)"
    )
    print(
        f"{badge(raft['proton_appdata_exists'], warn=True)} Proton kayıt/log: "
        f"Player.log={raft['player_log_exists']}, User/={raft['save_user_dir_exists']}"
    )
    print(
        f"{badge(bool(tools['dotnet']), warn=True)} .NET SDK: {tools['dotnet'] or 'kurulu değil (mod derlemek için: bash scripts/setup-toolchain.sh --xdg)'}"
    )
    print(
        f"{badge(bool(tools['ilspycmd']), warn=True)} ilspycmd: {tools['ilspycmd'] or 'kurulu değil (metadata için inspect-raft.py hazır)'}"
    )
    basic_ok = all(tools[k] for k in ("python3", "git", "zip", "unzip", "curl"))
    print(f"{badge(basic_ok)} Temel araçlar: python3, git, zip, unzip, curl")
    print(
        f"{badge(bep['installed_locally'], warn=True)} Yerel BepInEx 5: "
        f"kurulu={bep['installed_locally']}, önbellek={len(bep['cached_archives'])} arşiv"
    )
    print(f"[BİLGİ] Mod sayısı: {proj['mods_count']} | Paketlenmiş ZIP: {len(proj['dist_packages'])}")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Raft Simplified geliştirme platformu sağlık kontrolü.")
    parser.add_argument("--json", action="store_true", help="JSON biçiminde çıktı ver.")
    args = parser.parse_args(argv)

    report = collect_report()
    if args.json:
        print(json.dumps(report, indent=2, ensure_ascii=False))
    else:
        print_human(report)

    raft_ok = bool(report["raft"]["installed"])  # type: ignore[index]
    return 0 if raft_ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
