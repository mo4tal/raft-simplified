#!/usr/bin/env python3
"""Raft Simplified geliştirme ortamı sağlık denetçisi."""

from __future__ import annotations

import argparse
import hashlib
import json
import shutil
import sys
from pathlib import Path

from config import (
    BEPINEX_CACHE_DIR,
    BEPINEX_DIR,
    BEPINEX_LOG,
    BEPINEX_PLUGINS_DIR,
    DIST_DIR,
    IS_LINUX,
    IS_WINDOWS,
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
    is_bepinex_hide_manager_enabled,
    list_mod_projects,
    read_steam_build_id,
    read_unity_version,
)


def _sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def _collect_deployed_plugins(mod_csprojs: list[Path]) -> dict[str, bool]:
    status: dict[str, bool] = {}
    for csproj in mod_csprojs:
        dll_name = f"{csproj.stem}.dll"
        built_dll = csproj.parent / "bin" / "Release" / dll_name
        deployed_dll = BEPINEX_PLUGINS_DIR / dll_name
        status[dll_name] = (
            built_dll.is_file()
            and deployed_dll.is_file()
            and _sha256(built_dll) == _sha256(deployed_dll)
        )
    if BEPINEX_PLUGINS_DIR.is_dir():
        for extra in sorted(BEPINEX_PLUGINS_DIR.glob("*.dll")):
            if extra.name not in status:
                status[extra.name] = False
    return status


def collect_report() -> dict[str, object]:
    dotnet_path = find_dotnet()
    ilspy_path = find_ilspycmd()
    managed_count = count_managed_dlls()
    mod_csprojs = list_mod_projects()
    mod_projects = [str(p.relative_to(PROJECT_ROOT)) for p in mod_csprojs]
    bepinex_zips = (
        sorted(p.name for p in BEPINEX_CACHE_DIR.glob("BepInEx_*.zip"))
        if BEPINEX_CACHE_DIR.is_dir()
        else []
    )
    dist_zips = sorted(p.name for p in DIST_DIR.glob("*.zip")) if DIST_DIR.is_dir() else []
    appdata_exists = RAFT_LOCAL_LOW_DIR.is_dir()
    hide_manager_go_enabled = is_bepinex_hide_manager_enabled(RAFT_DIR)
    deployed_plugins = _collect_deployed_plugins(mod_csprojs)

    return {
        "platform": "windows" if IS_WINDOWS else ("linux" if IS_LINUX else sys.platform),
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
            "appdata_exists": appdata_exists,
            "proton_appdata_exists": appdata_exists,
            "player_log_exists": PLAYER_LOG.is_file(),
            "save_user_dir_exists": SAVE_USER_DIR.is_dir(),
        },
        "bepinex": {
            "installed_locally": (BEPINEX_DIR / "core" / "BepInEx.dll").is_file()
            and (RAFT_DIR / "winhttp.dll").is_file(),
            "log_exists": BEPINEX_LOG.is_file(),
            "cached_archives": bepinex_zips,
            "hide_manager_go_enabled": hide_manager_go_enabled,
            "deployed_plugins": deployed_plugins,
        },
        "toolchain": {
            "python": sys.executable,
            "python3": shutil.which("python3") or (sys.executable if IS_WINDOWS else None),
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
    platform_name = "Windows" if IS_WINDOWS else ("Linux / Steam Proton" if IS_LINUX else str(report["platform"]))
    proj = report["project"]  # type: ignore[index]
    raft = report["raft"]  # type: ignore[index]
    bep = report["bepinex"]  # type: ignore[index]
    tools = report["toolchain"]  # type: ignore[index]

    print(f"=== {proj['name']} Ortam Sağlık Raporu ({platform_name}) ===")
    print(f"{badge(proj['git_initialized'])} Proje kökü: {proj['root']} (git: {proj['git_initialized']})")
    print(
        f"{badge(raft['installed'])} Raft kurulumu: {raft['dir']} "
        f"(Unity {raft['unity_version'] or '?'}, Build {raft['steam_build_id'] or '?'}, "
        f"{raft['managed_dll_count']} Managed DLL)"
    )
    appdata_label = "Windows AppData kayıt/log" if IS_WINDOWS else "Proton kayıt/log"
    print(
        f"{badge(raft['appdata_exists'], warn=True)} {appdata_label}: "
        f"Player.log={raft['player_log_exists']}, User/={raft['save_user_dir_exists']}"
    )
    dotnet_hint = (
        "kurulu değil (kurmak için: winget install Microsoft.DotNet.SDK.8)"
        if IS_WINDOWS
        else "kurulu değil (mod derlemek için: bash scripts/setup-toolchain.sh --xdg)"
    )
    print(f"{badge(bool(tools['dotnet']), warn=True)} .NET SDK: {tools['dotnet'] or dotnet_hint}")
    print(
        f"{badge(bool(tools['ilspycmd']), warn=True)} ilspycmd: {tools['ilspycmd'] or 'kurulu değil (metadata için inspect-raft.py hazır)'}"
    )
    if IS_WINDOWS:
        basic_ok = bool(tools["python"] and tools["git"])
        print(f"{badge(basic_ok)} Temel araçlar: python, git")
    else:
        basic_ok = all(tools[k] for k in ("python3", "git", "zip", "unzip", "curl"))
        print(f"{badge(basic_ok)} Temel araçlar: python3, git, zip, unzip, curl")
    print(
        f"{badge(bep['installed_locally'], warn=True)} Yerel BepInEx 5: "
        f"kurulu={bep['installed_locally']}, önbellek={len(bep['cached_archives'])} arşiv"
    )
    hide_go = bool(bep["hide_manager_go_enabled"])
    hide_hint = (
        "aktif (HideManagerGameObject = true)"
        if hide_go
        else "pasif veya BepInEx.cfg eksik (etkinleştirmek için: make deploy)"
    )
    print(f"{badge(hide_go, warn=True)} BepInEx yaşam döngüsü zırhı: {hide_hint}")
    deployed_map: dict[str, bool] = bep["deployed_plugins"]  # type: ignore[assignment]
    if deployed_map:
        all_synced = all(deployed_map.values())
        summary = ", ".join(f"{name}={'güncel' if ok else 'güncel-değil/eksik'}" for name, ok in deployed_map.items())
        print(f"{badge(all_synced, warn=True)} Dağıtılmış modlar: {summary}")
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
