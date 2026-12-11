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

IS_WINDOWS = sys.platform == "win32"
IS_LINUX = sys.platform.startswith("linux")

STEAM_APP_ID = "648800"
PROJECT_NAME = "Raft Simplified"
PROJECT_ROOT = Path(__file__).resolve().parent.parent

HOME = Path.home()


def _safe_is_dir(path: Path) -> bool:
    """Hazır olmayan/kopuk disk sürücülerinde OSError fırlatmadan dizin kontrolü yapar."""
    try:
        return path.is_dir()
    except OSError:
        return False


def _safe_is_file(path: Path) -> bool:
    """Hazır olmayan/kopuk disk sürücülerinde OSError fırlatmadan dosya kontrolü yapar."""
    try:
        return path.is_file()
    except OSError:
        return False


def parse_libraryfolders_vdf(vdf_path: Path) -> list[Path]:
    """Steam libraryfolders.vdf içindeki tüm kütüphane kök yollarını ayrıştırır."""
    if not _safe_is_file(vdf_path):
        return []
    try:
        text = vdf_path.read_text(encoding="utf-8", errors="ignore")
    except OSError:
        return []

    results: list[Path] = []
    seen: set[str] = set()
    for match in re.finditer(r'"path"\s+"([^"]+)"', text):
        raw = match.group(1).replace("\\\\", "\\").strip()
        if not raw:
            continue
        key = raw.lower() if IS_WINDOWS else raw
        if key in seen:
            continue
        seen.add(key)
        results.append(Path(raw))
    return results


def _read_windows_steam_registry_paths() -> list[Path]:
    if not IS_WINDOWS:
        return []
    try:
        import winreg  # type: ignore[import-not-found]
    except ImportError:
        return []

    candidates: list[Path] = []
    queries = [
        (winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam", "SteamPath"),
        (winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
        (winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Valve\Steam", "InstallPath"),
    ]
    for root_key, subkey, value_name in queries:
        try:
            with winreg.OpenKey(root_key, subkey) as key:
                val, _ = winreg.QueryValueEx(key, value_name)
                if isinstance(val, str) and val.strip():
                    candidates.append(Path(val.strip()))
        except OSError:
            continue
    return candidates


def detect_steam_roots() -> list[Path]:
    """İşletim sistemine göre olası Steam kurulum köklerini sırayla döndürür."""
    raw_candidates: list[Path] = []
    env_root = os.environ.get("STEAM_ROOT", "").strip()
    if env_root:
        raw_candidates.append(Path(env_root))

    if IS_WINDOWS:
        raw_candidates.extend(_read_windows_steam_registry_paths())
        raw_candidates.extend(
            [
                Path("C:/Program Files (x86)/Steam"),
                Path("C:/Program Files/Steam"),
                Path("D:/Steam"),
                Path("D:/SteamLibrary"),
                Path("E:/Steam"),
                Path("E:/SteamLibrary"),
            ]
        )
    else:
        raw_candidates.extend(
            [
                HOME / ".local/share/Steam",
                HOME / ".steam/steam",
                HOME / ".steam/root",
                HOME / ".var/app/com.valvesoftware.Steam/.local/share/Steam",
            ]
        )

    roots: list[Path] = []
    seen: set[str] = set()
    for path in raw_candidates:
        key = str(path).lower() if IS_WINDOWS else str(path)
        if key not in seen:
            seen.add(key)
            roots.append(path)
    return roots


def _iter_steam_libraries(steam_roots: list[Path] | None = None) -> list[Path]:
    roots = steam_roots if steam_roots is not None else detect_steam_roots()
    libraries: list[Path] = []
    seen: set[str] = set()

    def _add(candidate: Path) -> None:
        key = str(candidate).lower() if IS_WINDOWS else str(candidate)
        if key not in seen:
            seen.add(key)
            libraries.append(candidate)

    for root in roots:
        _add(root)
        for vdf_lib in parse_libraryfolders_vdf(root / "steamapps" / "libraryfolders.vdf"):
            _add(vdf_lib)
    return libraries


def _detect_primary_steam_root(steam_roots: list[Path] | None = None) -> Path:
    roots = steam_roots if steam_roots is not None else detect_steam_roots()
    env_root = os.environ.get("STEAM_ROOT", "").strip()
    if env_root:
        return Path(env_root)
    for root in roots:
        if _safe_is_dir(root):
            return root
    return roots[0] if roots else (Path("C:/Program Files (x86)/Steam") if IS_WINDOWS else HOME / ".local/share/Steam")


def detect_raft_dir(steam_roots: list[Path] | None = None) -> Path:
    """Raft kurulum dizinini ortam değişkeni veya Steam kütüphanelerinden bulur."""
    env_raft = os.environ.get("RAFT_DIR", "").strip()
    if env_raft:
        return Path(env_raft)

    for lib in _iter_steam_libraries(steam_roots):
        candidate = lib / "steamapps/common/Raft"
        if _safe_is_file(candidate / "Raft.exe") or _safe_is_file(candidate / "Raft_Data/Managed/Assembly-CSharp.dll"):
            return candidate

    if IS_WINDOWS:
        return Path("C:/Program Files (x86)/Steam/steamapps/common/Raft")
    return _detect_primary_steam_root(steam_roots) / "steamapps/common/Raft"


def detect_raft_local_low_dir(steam_roots: list[Path] | None = None) -> Path:
    """Raft kayıt ve Player.log dizinini (Windows AppData veya Linux Proton pfx) döndürür."""
    if IS_WINDOWS:
        userprofile = Path(os.environ.get("USERPROFILE", str(HOME)))
        return userprofile / "AppData/LocalLow/Redbeet Interactive/Raft"

    for lib in _iter_steam_libraries(steam_roots):
        candidate = (
            lib
            / "steamapps/compatdata"
            / STEAM_APP_ID
            / "pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft"
        )
        if _safe_is_dir(candidate):
            return candidate

    return (
        _detect_primary_steam_root(steam_roots)
        / "steamapps/compatdata"
        / STEAM_APP_ID
        / "pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft"
    )


def detect_steam_appmanifest(steam_roots: list[Path] | None = None) -> Path:
    """appmanifest_648800.acf dosyasını Steam kütüphanelerinde arar."""
    for lib in _iter_steam_libraries(steam_roots):
        candidate = lib / "steamapps" / f"appmanifest_{STEAM_APP_ID}.acf"
        if _safe_is_file(candidate):
            return candidate
    return _detect_primary_steam_root(steam_roots) / "steamapps" / f"appmanifest_{STEAM_APP_ID}.acf"


STEAM_ROOT = _detect_primary_steam_root()
RAFT_DIR = detect_raft_dir()
RAFT_DATA_DIR = RAFT_DIR / "Raft_Data"
RAFT_MANAGED_DIR = RAFT_DATA_DIR / "Managed"
RAFT_ASSEMBLY_CSHARP = RAFT_MANAGED_DIR / "Assembly-CSharp.dll"

STEAM_APPMANIFEST = detect_steam_appmanifest()
STEAM_COMPAT_DIR = STEAM_ROOT / "steamapps/compatdata" / STEAM_APP_ID
RAFT_LOCAL_LOW_DIR = detect_raft_local_low_dir()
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
    """PATH, XDG veya Windows standart konumlarında dotnet ikilisini bulur."""
    found = shutil.which("dotnet")
    if found:
        return Path(found)
    if IS_WINDOWS:
        found_exe = shutil.which("dotnet.exe")
        if found_exe:
            return Path(found_exe)
        local_app_data = Path(os.environ.get("LOCALAPPDATA", str(HOME / "AppData/Local")))
        for candidate in (
            Path("C:/Program Files/dotnet/dotnet.exe"),
            local_app_data / "Microsoft/dotnet/dotnet.exe",
        ):
            if candidate.is_file():
                return candidate
        return None
    local_bin = HOME / ".local/bin/dotnet"
    if local_bin.is_file() and os.access(local_bin, os.X_OK):
        return local_bin
    candidate = XDG_DOTNET_DIR / "dotnet"
    if candidate.is_file() and os.access(candidate, os.X_OK):
        return candidate
    return None


def find_ilspycmd() -> Path | None:
    """PATH, XDG veya Windows dotnet tools altında ilspycmd ikilisini bulur."""
    found = shutil.which("ilspycmd")
    if found:
        return Path(found)
    if IS_WINDOWS:
        found_exe = shutil.which("ilspycmd.exe")
        if found_exe:
            return Path(found_exe)
        user_tool = Path(os.environ.get("USERPROFILE", str(HOME))) / ".dotnet/tools/ilspycmd.exe"
        if user_tool.is_file():
            return user_tool
        return None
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


_INI_SECTION_RE = re.compile(r"^\s*\[([^\]]+)\]\s*(?:[;#].*)?$")
_HIDE_MGR_KEY_RE = re.compile(r"^(\s*HideManagerGameObject\s*=\s*)([^\r\n]*?)(\r?\n?)$")
_LEGACY_CHANCE_RE = re.compile(r"^\s*Chance\s*=\s*")


def is_bepinex_hide_manager_enabled(raft_dir: Path | None = None) -> bool:
    """BepInEx.cfg [Chainloader] içinde HideManagerGameObject = true olup olmadığını döndürür."""
    cfg_path = (raft_dir or RAFT_DIR) / "BepInEx" / "config" / "BepInEx.cfg"
    if not _safe_is_file(cfg_path):
        return False
    try:
        text = cfg_path.read_bytes().decode("utf-8", errors="replace")
    except OSError:
        return False

    in_chainloader = False
    for raw_line in text.splitlines():
        section_match = _INI_SECTION_RE.match(raw_line)
        if section_match:
            in_chainloader = section_match.group(1).strip().lower() == "chainloader"
            continue
        if in_chainloader:
            key_match = _HIDE_MGR_KEY_RE.match(raw_line)
            if key_match:
                return key_match.group(2).strip().lower() == "true"
    return False


def ensure_bepinex_core_config(raft_dir: Path) -> bool:
    """BepInEx.cfg içinde [Chainloader] HideManagerGameObject = true ayarını garanti eder.

    Dosya yoksa oluşturur ve True döner. Varsa satır sonlarını (CRLF/LF) ve diğer tüm
    ayarları/yorumları koruyarak yalnızca ilgili değeri günceller; zaten true ise
    dosyaya dokunmaz ve False döner.
    """
    cfg_path = raft_dir / "BepInEx" / "config" / "BepInEx.cfg"
    if not cfg_path.is_file():
        cfg_path.parent.mkdir(parents=True, exist_ok=True)
        cfg_path.write_bytes("[Chainloader]\n\nHideManagerGameObject = true\n".encode("utf-8"))
        return True

    raw_bytes = cfg_path.read_bytes()
    has_bom = raw_bytes.startswith(b"\xef\xbb\xbf")
    payload = raw_bytes[3:] if has_bom else raw_bytes
    text = payload.decode("utf-8", errors="replace")
    default_eol = "\r\n" if "\r\n" in text else "\n"
    lines = text.splitlines(keepends=True)

    in_chainloader = False
    seen_chainloader = False
    seen_key = False
    chainloader_end_idx = len(lines)
    updated_lines = list(lines)
    changed = False

    for idx, line in enumerate(lines):
        stripped_eol = line.rstrip("\r\n")
        section_match = _INI_SECTION_RE.match(stripped_eol)
        if section_match:
            if in_chainloader:
                chainloader_end_idx = idx
                in_chainloader = False
            if section_match.group(1).strip().lower() == "chainloader":
                in_chainloader = True
                seen_chainloader = True
            continue

        if in_chainloader:
            key_match = _HIDE_MGR_KEY_RE.match(line)
            if key_match:
                seen_key = True
                current_val = key_match.group(2).strip().lower()
                if current_val == "true":
                    return False
                line_eol = key_match.group(3) or default_eol
                updated_lines[idx] = f"{key_match.group(1)}true{line_eol}"
                changed = True
                break

    if not seen_chainloader:
        if updated_lines and not updated_lines[-1].endswith(("\n", "\r")):
            updated_lines[-1] = updated_lines[-1] + default_eol
        if updated_lines and updated_lines[-1].strip("\r\n") != "":
            updated_lines.append(default_eol)
        updated_lines.append(f"[Chainloader]{default_eol}")
        updated_lines.append(f"HideManagerGameObject = true{default_eol}")
        changed = True
    elif not seen_key:
        insert_idx = chainloader_end_idx
        while insert_idx > 0 and updated_lines[insert_idx - 1].strip("\r\n") == "":
            insert_idx -= 1
        if insert_idx > 0 and not updated_lines[insert_idx - 1].endswith(("\n", "\r")):
            updated_lines[insert_idx - 1] = updated_lines[insert_idx - 1] + default_eol
        updated_lines.insert(insert_idx, f"HideManagerGameObject = true{default_eol}")
        changed = True

    if not changed:
        return False

    new_bytes = "".join(updated_lines).encode("utf-8")
    if has_bom:
        new_bytes = b"\xef\xbb\xbf" + new_bytes
    cfg_path.write_bytes(new_bytes)
    return True


def clean_legacy_barrel_config(cfg_path: Path) -> bool:
    """BarrelLootBoost v1.0.0'dan kalma yetim Chance = satırlarını siler (ChancePercent korunur)."""
    if not cfg_path.is_file():
        return False
    raw_bytes = cfg_path.read_bytes()
    has_bom = raw_bytes.startswith(b"\xef\xbb\xbf")
    payload = raw_bytes[3:] if has_bom else raw_bytes
    text = payload.decode("utf-8", errors="replace")
    lines = text.splitlines(keepends=True)

    kept = [line for line in lines if not _LEGACY_CHANCE_RE.match(line)]
    if len(kept) == len(lines):
        return False

    new_bytes = "".join(kept).encode("utf-8")
    if has_bom:
        new_bytes = b"\xef\xbb\xbf" + new_bytes
    cfg_path.write_bytes(new_bytes)
    return True
