#!/usr/bin/env python3
"""Ortak yol, ortam ve Raft sürüm tespiti yardımcıları (sıfır dış bağımlılık)."""

from __future__ import annotations

import os
import re
import shutil
import sys
from pathlib import Path


def _configure_utf8_stdio() -> None:
    """Windows cp1252/cp1254 konsol/boru hatlarında Türkçe karakter hatalarını önler."""
    for stream in (sys.stdout, sys.stderr):
        reconfigure = getattr(stream, "reconfigure", None)
        if callable(reconfigure):
            try:
                reconfigure(encoding="utf-8", errors="replace")
            except (OSError, ValueError):
                pass


_configure_utf8_stdio()

STEAM_APP_ID = "648800"
PROJECT_NAME = "Raft Simplified"
PROJECT_ROOT = Path(__file__).resolve().parent.parent

HOME = Path.home()
STEAM_ROOT = Path(os.environ.get("STEAM_ROOT", str(HOME / ".local/share/Steam")))
RAFT_DIR = Path(os.environ.get("RAFT_DIR", str(STEAM_ROOT / "steamapps/common/Raft")))
RAFT_DATA_DIR = RAFT_DIR / "Raft_Data"
RAFT_MANAGED_DIR = RAFT_DATA_DIR / "Managed"
RAFT_ASSEMBLY_CSHARP = RAFT_MANAGED_DIR / "Assembly-CSharp.dll"

STEAM_APPMANIFEST = STEAM_ROOT / "steamapps" / f"appmanifest_{STEAM_APP_ID}.acf"
STEAM_COMPAT_DIR = STEAM_ROOT / "steamapps/compatdata" / STEAM_APP_ID
RAFT_LOCAL_LOW_DIR = (
    STEAM_COMPAT_DIR
    / "pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft"
)
PLAYER_LOG = RAFT_LOCAL_LOW_DIR / "Player.log"
SAVE_USER_DIR = RAFT_LOCAL_LOW_DIR / "User"

BEPINEX_DIR = RAFT_DIR / "BepInEx"
BEPINEX_PLUGINS_DIR = BEPINEX_DIR / "plugins" / "RaftSimplified"
BEPINEX_LOG = BEPINEX_DIR / "LogOutput.log"

MODS_DIR = PROJECT_ROOT / "mods"
TEMPLATES_DIR = PROJECT_ROOT / "templates" / "mod-skeleton"
CACHE_DIR = PROJECT_ROOT / "cache"
BEPINEX_CACHE_DIR = CACHE_DIR / "bepinex"
DIST_DIR = PROJECT_ROOT / "dist"
BACKUPS_DIR = PROJECT_ROOT / "backups"
DOCS_DIR = PROJECT_ROOT / "docs"

XDG_DATA_HOME = Path(os.environ.get("XDG_DATA_HOME", str(HOME / ".local/share")))
XDG_CACHE_HOME = Path(os.environ.get("XDG_CACHE_HOME", str(HOME / ".cache")))
XDG_STATE_HOME = Path(os.environ.get("XDG_STATE_HOME", str(HOME / ".local/state")))
XDG_DOTNET_DIR = XDG_DATA_HOME / "dotnet"
XDG_DOTNET_TOOLS_DIR = XDG_DATA_HOME / "dotnet-tools"
STATE_DIR = XDG_STATE_HOME / "raft-simplified"

STEAM_LAUNCH_OPTIONS = 'WINEDLLOVERRIDES="winhttp=n,b" %command%'


def find_dotnet() -> Path | None:
    """PATH veya XDG kurulumunda dotnet ikilisini bulur."""
    found = shutil.which("dotnet")
    if found:
        return Path(found)
    local_bin = HOME / ".local/bin/dotnet"
    if local_bin.is_file() and os.access(local_bin, os.X_OK):
        return local_bin
    candidate = XDG_DOTNET_DIR / "dotnet"
    if candidate.is_file() and os.access(candidate, os.X_OK):
        return candidate
    return None


def find_ilspycmd() -> Path | None:
    """PATH veya XDG dotnet-tools altında ilspycmd ikilisini bulur."""
    found = shutil.which("ilspycmd")
    if found:
        return Path(found)
    local_bin = HOME / ".local/bin/ilspycmd"
    if local_bin.is_file() and os.access(local_bin, os.X_OK):
        return local_bin
    candidate = XDG_DOTNET_TOOLS_DIR / "ilspycmd"
    if candidate.is_file() and os.access(candidate, os.X_OK):
        return candidate
    return None


def read_unity_version(raft_data_dir: Path | None = None) -> str | None:
    """globalgamemanagers dosyasının başlığından Unity sürümünü okur."""
    target = (raft_data_dir or RAFT_DATA_DIR) / "globalgamemanagers"
    if not target.is_file():
        return None
    try:
        chunk = target.read_bytes()[:4096]
    except OSError:
        return None
    match = re.search(rb"20\d{2}\.\d+\.\d+[a-z]\d+", chunk)
    return match.group(0).decode("ascii") if match else None


def read_steam_build_id(manifest_path: Path | None = None) -> str | None:
    """Steam appmanifest_648800.acf dosyasından buildid değerini okur."""
    target = manifest_path or STEAM_APPMANIFEST
    if not target.is_file():
        return None
    try:
        text = target.read_text(encoding="utf-8", errors="ignore")
    except OSError:
        return None
    match = re.search(r'"buildid"\s+"(\d+)"', text)
    return match.group(1) if match else None


def count_managed_dlls(managed_dir: Path | None = None) -> int:
    """Raft_Data/Managed içindeki DLL sayısını döndürür."""
    target = managed_dir or RAFT_MANAGED_DIR
    if not target.is_dir():
        return 0
    return sum(1 for item in target.iterdir() if item.is_file() and item.suffix.lower() == ".dll")


def list_mod_projects(mods_dir: Path | None = None) -> list[Path]:
    """mods/ altındaki .csproj dosyalarını sıralı döndürür."""
    target = mods_dir or MODS_DIR
    if not target.is_dir():
        return []
    return sorted(target.glob("*/*.csproj"))
