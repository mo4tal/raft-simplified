#!/usr/bin/env python3
"""Raft Simplified platformu için sıfır yan etkili birim ve bütünlük testleri."""

from __future__ import annotations

from dataclasses import dataclass
import hashlib
import json
import os
import re
import struct
import subprocess
import sys
import tarfile
import tempfile
import unittest
from unittest import mock
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parent.parent
SCRIPTS_DIR = PROJECT_ROOT / "scripts"
sys.path.insert(0, str(SCRIPTS_DIR))

import config  # noqa: E402

HAS_RAFT_INSTALL = config.RAFT_ASSEMBLY_CSHARP.is_file()

# v3.9.0 koleksiyonundaki 9 mod: ad -> (GUID, sürüm)
EXPECTED_MODS: dict[str, tuple[str, str]] = {
    "BarrelLootBoost": ("com.mo4tal.raft.barrel-loot-boost", "3.1.4"),
    "CrewStatusHud": ("com.mo4tal.raft.crew-status-hud", "1.3.0"),
    "HarvestEverything": ("com.mo4tal.raft.harvest-everything", "1.2.0"),
    "MobHealthBar": ("com.mo4tal.raft.mob-health-bar", "1.3.0"),
    "PlayerCompass": ("com.mo4tal.raft.player-compass", "1.1.5"),
    "RaftQoL": ("com.mo4tal.raft.raft-qol", "1.3.4"),
    "SeaChart": ("com.mo4tal.raft.sea-chart", "1.4.0"),
    "StackSizeBoost": ("com.mo4tal.raft.stack-size-boost", "1.3.6"),
    "TurkishLocalization": ("com.mo4tal.raft.turkish-localization", "1.2.0"),
}

# Varsayılan kısayollar: mod -> KeyCode listesi (KeyCode.None olanlar hariç)
EXPECTED_DEFAULT_HOTKEYS: dict[str, set[str]] = {
    "TurkishLocalization": {"Insert"},
    "MobHealthBar": {"F6"},
    "PlayerCompass": {"F7"},
    "BarrelLootBoost": {"F8"},
    "HarvestEverything": {"F9"},
    "SeaChart": {"F10", "M"},
    "CrewStatusHud": {"F11"},
}

_KEYCODE_BIND_RE = re.compile(
    r'config\.Bind\(\s*"(?P<section>[^"]*)"\s*,\s*"(?P<key>[^"]*)"\s*,\s*KeyCode\.(?P<code>\w+)',
    re.S,
)


def load_script_module(script_name: str, module_name: str):
    import importlib.util

    spec = importlib.util.spec_from_file_location(module_name, SCRIPTS_DIR / script_name)
    assert spec and spec.loader
    mod = importlib.util.module_from_spec(spec)
    sys.modules[module_name] = mod
    spec.loader.exec_module(mod)
    return mod


def collect_default_keycode_binds() -> list[tuple[str, str, str]]:
    """mods/*/Configuration/*.cs içindeki tüm KeyCode varsayılanlarını (mod, anahtar, kod) döndürür."""
    binds: list[tuple[str, str, str]] = []
    for cs_path in sorted((PROJECT_ROOT / "mods").glob("*/Configuration/*.cs")):
        mod_name = cs_path.parent.parent.name
        for match in _KEYCODE_BIND_RE.finditer(cs_path.read_text(encoding="utf-8")):
            binds.append((mod_name, match.group("key"), match.group("code")))
    return binds


def make_fake_mod_tree(root: Path, mod_names, with_noise: bool = False) -> Path:
    """Geçici bir mods/ ağacı üretir; with_noise ile bağımlılık/obj/Debug gürültüsü ekler."""
    mods_dir = root / "mods"
    for name in mod_names:
        mod_dir = mods_dir / name
        bin_dir = mod_dir / "bin" / "Release"
        bin_dir.mkdir(parents=True)
        (mod_dir / f"{name}.csproj").write_text("<Project />\n", encoding="utf-8")
        (bin_dir / f"{name}.dll").write_bytes(f"MZ-{name}".encode("ascii"))
        if with_noise:
            (bin_dir / "0Harmony.dll").write_bytes(b"MZ-dependency")
            (bin_dir / "Unity.TextMeshPro.dll").write_bytes(b"MZ-game-dll")
            obj_dir = mod_dir / "obj" / "Release"
            obj_dir.mkdir(parents=True)
            (obj_dir / f"{name}.dll").write_bytes(b"MZ-intermediate")
            dbg_dir = mod_dir / "bin" / "Debug"
            dbg_dir.mkdir(parents=True)
            (dbg_dir / f"{name}.dll").write_bytes(b"MZ-debug")
    return mods_dir


def run_script(script_name: str, *args: str) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        [sys.executable, str(SCRIPTS_DIR / script_name), *args],
        capture_output=True,
        text=True,
        check=False,
    )


class TestConfigAndEnvironment(unittest.TestCase):
    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_raft_installation_detected(self) -> None:
        self.assertTrue(config.RAFT_DIR.is_dir(), f"Raft dizini yok: {config.RAFT_DIR}")
        self.assertTrue(config.RAFT_ASSEMBLY_CSHARP.is_file())
        self.assertGreaterEqual(config.count_managed_dlls(), 100)
        unity_ver = config.read_unity_version()
        self.assertIsNotNone(unity_ver)
        self.assertRegex(unity_ver or "", r"^20\d{2}\.\d+\.\d+[a-z]\d+$")

    def test_implemented_mod_projects_are_well_formed(self) -> None:
        projects = config.list_mod_projects()
        self.assertGreaterEqual(len(projects), 1)
        names = {p.stem for p in projects}
        for expected in EXPECTED_MODS:
            self.assertIn(expected, names)

        for csproj in projects:
            mod_dir = csproj.parent
            plugin_cs = mod_dir / "Plugin.cs"
            readme = mod_dir / "README.md"
            self.assertTrue(plugin_cs.is_file(), f"Plugin.cs eksik: {mod_dir}")
            self.assertTrue(readme.is_file(), f"README.md eksik: {mod_dir}")

            tree = ET.parse(csproj)
            root = tree.getroot()
            self.assertEqual(root.tag, "Project")
            version_el = root.find("./PropertyGroup/Version")
            self.assertIsNotNone(version_el, f"Version etiketi eksik: {csproj}")
            plugin_src = plugin_cs.read_text(encoding="utf-8")
            self.assertIn(f'PluginVersion = "{version_el.text}"', plugin_src)

    @unittest.skipIf(sys.platform == "win32", "XDG ~/.local/bin/dotnet wrapper testi POSIX ortamı içindir.")
    def test_find_dotnet_prefers_local_bin_wrapper_when_not_on_path(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            fake_home = Path(tmp)
            wrapper = fake_home / ".local" / "bin" / "dotnet"
            xdg_bin = fake_home / ".local" / "share" / "dotnet" / "dotnet"
            wrapper.parent.mkdir(parents=True)
            xdg_bin.parent.mkdir(parents=True)
            wrapper.write_text("#!/bin/sh\n", encoding="utf-8")
            xdg_bin.write_text("#!/bin/sh\n", encoding="utf-8")
            wrapper.chmod(0o755)
            xdg_bin.chmod(0o755)

            orig_home = config.HOME
            orig_xdg = config.XDG_DOTNET_DIR
            orig_which = config.shutil.which
            try:
                config.HOME = fake_home
                config.XDG_DOTNET_DIR = xdg_bin.parent
                config.shutil.which = lambda _name: None  # type: ignore[assignment]
                self.assertEqual(config.find_dotnet(), wrapper)
            finally:
                config.HOME = orig_home
                config.XDG_DOTNET_DIR = orig_xdg
                config.shutil.which = orig_which


class TestInspectRaft(unittest.TestCase):
    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_summary_json(self) -> None:
        proc = run_script("inspect-raft.py", "summary", "--json")
        self.assertEqual(proc.returncode, 0, proc.stderr)
        data = json.loads(proc.stdout)
        self.assertGreater(data["user_types"], 1000)
        self.assertGreater(data["total_methods"], 10000)
        self.assertGreater(data["total_fields"], 5000)

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_core_raft_types_present(self) -> None:
        for type_name, expected_member in [
            ("PickupItem", "pickupItemType"),
            ("SO_RandomDropper", "GetRandomItems"),
            ("Network_Player", "isLocalPlayer"),
            ("ItemManager", "GetItemByName"),
            ("Raft_Network", "isHost"),
        ]:
            proc = run_script("inspect-raft.py", "show", type_name, "--json")
            self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
            entries = json.loads(proc.stdout)
            self.assertTrue(entries, f"{type_name} boş döndü")
            all_names = {f["name"] for f in entries[0]["fields"]} | {m["name"] for m in entries[0]["methods"]}
            self.assertIn(expected_member, all_names, f"{type_name} içinde {expected_member} yok")


class TestNewModScaffolding(unittest.TestCase):
    def test_dry_run_and_isolated_generation(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            dry = run_script("new-mod.py", "DemoBarrel", "--output-dir", str(tmp_path), "--dry-run")
            self.assertEqual(dry.returncode, 0, dry.stderr)
            self.assertFalse((tmp_path / "DemoBarrel").exists())

            real = run_script(
                "new-mod.py",
                "DemoBarrel",
                "--description",
                "Test modülü",
                "--version",
                "0.2.0",
                "--output-dir",
                str(tmp_path),
            )
            self.assertEqual(real.returncode, 0, real.stderr)
            mod_dir = tmp_path / "DemoBarrel"
            csproj = mod_dir / "DemoBarrel.csproj"
            plugin_cs = mod_dir / "Plugin.cs"
            readme = mod_dir / "README.md"

            self.assertTrue(csproj.is_file())
            self.assertTrue(plugin_cs.is_file())
            self.assertTrue(readme.is_file())

            # XML bütünlüğü
            tree = ET.parse(csproj)
            root = tree.getroot()
            self.assertEqual(root.tag, "Project")
            self.assertIn("com.mo4tal.raft.demo-barrel", plugin_cs.read_text(encoding="utf-8"))
            self.assertIn("0.2.0", plugin_cs.read_text(encoding="utf-8"))

    def test_invalid_mod_name_rejected(self) -> None:
        proc = run_script("new-mod.py", "123-bad name", "--dry-run")
        self.assertNotEqual(proc.returncode, 0)


class TestPackWindows(unittest.TestCase):
    def test_isolated_windows_zip_packaging(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            fake_mod_bin = tmp_path / "mods" / "SampleMod" / "bin" / "Release"
            fake_mod_bin.mkdir(parents=True)
            dummy_dll = fake_mod_bin / "SampleMod.dll"
            dummy_payload = b"MZ-dummy-raft-mod-binary"
            dummy_dll.write_bytes(dummy_payload)

            fake_cfg_dir = tmp_path / "cfg"
            fake_cfg_dir.mkdir(parents=True)
            cfg_file = fake_cfg_dir / "com.mo4tal.raft.sample-mod.cfg"
            cfg_payload = b"[General]\nEnabled = true\n"
            cfg_file.write_bytes(cfg_payload)

            out_zip = tmp_path / "dist" / "sample-win.zip"
            proc = run_script(
                "pack-windows.py",
                "--source-dir",
                str(tmp_path / "mods"),
                "--config-dir",
                str(fake_cfg_dir),
                "--out",
                str(out_zip),
            )
            self.assertEqual(proc.returncode, 0, proc.stderr)
            self.assertTrue(out_zip.is_file())

            with zipfile.ZipFile(out_zip, "r") as zf:
                names = set(zf.namelist())
                self.assertIn("BepInEx/plugins/RaftSimplified/SampleMod.dll", names)
                self.assertIn("BepInEx/config/com.mo4tal.raft.sample-mod.cfg", names)
                self.assertIn("KURULUM-WINDOWS.txt", names)
                self.assertIn("SHA256SUMS.txt", names)

                sums = zf.read("SHA256SUMS.txt").decode("utf-8")
                self.assertIn(hashlib.sha256(dummy_payload).hexdigest(), sums)
                self.assertIn(hashlib.sha256(cfg_payload).hexdigest(), sums)

    def test_pack_windows_bundles_cross_platform_installers(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            fake_mod_bin = tmp_path / "mods" / "SampleMod" / "bin" / "Release"
            fake_mod_bin.mkdir(parents=True)
            (fake_mod_bin / "SampleMod.dll").write_bytes(b"MZ-sample")

            out_zip = tmp_path / "dist" / "universal.zip"
            proc = run_script(
                "pack-windows.py",
                "--source-dir",
                str(tmp_path / "mods"),
                "--version",
                "1.0.0",
                "--out",
                str(out_zip),
            )
            self.assertEqual(proc.returncode, 0, proc.stderr)
            with zipfile.ZipFile(out_zip, "r") as zf:
                names = set(zf.namelist())
                for expected in (
                    "KUR-WINDOWS.bat",
                    "KALDIR-WINDOWS.bat",
                    "install-windows.ps1",
                    "install-linux.sh",
                    "KURULUM-WINDOWS.txt",
                    "KURULUM-LINUX.txt",
                    "SHA256SUMS.txt",
                ):
                    self.assertIn(expected, names)

                sh_info = zf.getinfo("install-linux.sh")
                unix_mode = (sh_info.external_attr >> 16) & 0o777
                self.assertEqual(unix_mode, 0o755)
                self.assertIn("v1.0.0", zf.read("KURULUM-WINDOWS.txt").decode("utf-8"))
                self.assertIn("WINEDLLOVERRIDES", zf.read("KURULUM-LINUX.txt").decode("utf-8"))


class TestCrossPlatformDiscoveryAndInstallers(unittest.TestCase):
    def test_parse_libraryfolders_vdf_windows_and_linux(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            vdf = Path(tmp) / "libraryfolders.vdf"
            vdf.write_text(
                '"libraryfolders"\n{\n'
                '  "0"\n  {\n    "path"\t\t"C:\\\\Program Files (x86)\\\\Steam"\n  }\n'
                '  "1"\n  {\n    "path"\t\t"D:\\\\SteamLibrary"\n  }\n'
                '  "2"\n  {\n    "path"\t\t"/mnt/games/SteamLibrary"\n  }\n'
                '}\n',
                encoding="utf-8",
            )
            libs = config.parse_libraryfolders_vdf(vdf)
            self.assertEqual(
                libs,
                [
                    Path("C:\\Program Files (x86)\\Steam"),
                    Path("D:\\SteamLibrary"),
                    Path("/mnt/games/SteamLibrary"),
                ],
            )

    def test_detect_raft_dir_from_vdf_library(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            steam_root = tmp_path / "SteamMain"
            (steam_root / "steamapps").mkdir(parents=True)
            extra_lib = tmp_path / "SecondDisk"
            raft_dir = extra_lib / "steamapps" / "common" / "Raft"
            raft_dir.mkdir(parents=True)
            (raft_dir / "Raft.exe").write_bytes(b"MZ")

            vdf_path_str = str(extra_lib).replace("\\", "\\\\")
            (steam_root / "steamapps" / "libraryfolders.vdf").write_text(
                f'"libraryfolders"\n{{\n  "0"\n  {{\n    "path" "{vdf_path_str}"\n  }}\n}}\n',
                encoding="utf-8",
            )

            orig_env = os.environ.pop("RAFT_DIR", None)
            try:
                detected = config.detect_raft_dir(steam_roots=[steam_root])
                self.assertEqual(detected, raft_dir)
            finally:
                if orig_env is not None:
                    os.environ["RAFT_DIR"] = orig_env

    def test_install_windows_ps1_has_utf8_bom_and_crlf(self) -> None:
        ps1 = (SCRIPTS_DIR / "install-windows.ps1").read_bytes()
        self.assertTrue(ps1.startswith(b"\xef\xbb\xbf"), "install-windows.ps1 UTF-8 BOM ile başlamalı")
        self.assertFalse(ps1.startswith(b"\xef\xbb\xbf\xef\xbb\xbf"), "install-windows.ps1 çift UTF-8 BOM içermemeli")
        self.assertIn(b"\r\n", ps1, "install-windows.ps1 CRLF satır sonu kullanmalı")
        ps1_text = ps1.decode("utf-8-sig")
        self.assertIsNone(
            re.search(r"(?<![A-Za-z0-9_-])Join-Path(?![A-Za-z0-9_-])", ps1_text),
            "install-windows.ps1 içinde PSDrive-bağımlı çıplak Join-Path kullanılmamalıdır",
        )
        for bat_name in ("KUR-WINDOWS.bat", "KALDIR-WINDOWS.bat"):
            bat_bytes = (SCRIPTS_DIR / bat_name).read_bytes()
            self.assertFalse(bat_bytes.startswith(b"\xef\xbb\xbf"), f"{bat_name} UTF-8 BOM içermemeli")
            self.assertIn(b"\r\n", bat_bytes, f"{bat_name} CRLF satır sonu kullanmalı")

    def test_config_safe_path_checks_handle_oserror(self) -> None:
        with mock.patch.object(Path, "is_dir", side_effect=OSError("The device is not ready")):
            self.assertFalse(config._safe_is_dir(Path("Z:/MissingDrive")))
        with mock.patch.object(Path, "is_file", side_effect=OSError("The device is not ready")):
            self.assertFalse(config._safe_is_file(Path("Z:/MissingDrive/Raft.exe")))

    def test_backup_saves_zip_and_targz(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            user_dir = tmp_path / "User"
            (user_dir / "12345" / "World").mkdir(parents=True)
            (user_dir / "12345" / "World" / "save.rgd").write_bytes(b"RAFT-SAVE")

            zip_out = tmp_path / "backup.zip"
            proc_zip = run_script("backup-saves.py", "--source", str(user_dir), "--out", str(zip_out))
            self.assertEqual(proc_zip.returncode, 0, proc_zip.stderr)
            with zipfile.ZipFile(zip_out, "r") as zf:
                self.assertTrue(any(n.replace("\\", "/") == "User/12345/World/save.rgd" for n in zf.namelist()))

            tgz_out = tmp_path / "backup.tar.gz"
            proc_tgz = run_script("backup-saves.py", "--source", str(user_dir), "--out", str(tgz_out))
            self.assertEqual(proc_tgz.returncode, 0, proc_tgz.stderr)
            with tarfile.open(tgz_out, "r:gz") as tf:
                self.assertIn("User/12345/World/save.rgd", tf.getnames())

    @unittest.skipIf(sys.platform == "win32", "Linux shell kurucu testi POSIX ortamında çalışır.")
    def test_install_linux_sh_end_to_end_isolated(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            pkg_dir = tmp_path / "pkg"
            (pkg_dir / "BepInEx" / "core").mkdir(parents=True)
            (pkg_dir / "BepInEx" / "plugins" / "RaftSimplified").mkdir(parents=True)
            (pkg_dir / "BepInEx" / "config").mkdir(parents=True)
            (pkg_dir / "winhttp.dll").write_bytes(b"winhttp")
            (pkg_dir / "BepInEx" / "core" / "BepInEx.dll").write_bytes(b"bep")
            (pkg_dir / "BepInEx" / "plugins" / "RaftSimplified" / "BarrelLootBoost.dll").write_bytes(b"mod")
            (pkg_dir / "BepInEx" / "config" / "com.mo4tal.raft.barrel-loot-boost.cfg").write_text("NEW", encoding="utf-8")
            sh_copy = pkg_dir / "install-linux.sh"
            sh_copy.write_text((SCRIPTS_DIR / "install-linux.sh").read_text(encoding="utf-8"), encoding="utf-8")

            raft_dir = tmp_path / "Raft"
            (raft_dir / "BepInEx" / "config").mkdir(parents=True)
            (raft_dir / "Raft.exe").write_bytes(b"MZ")
            cfg_target = raft_dir / "BepInEx" / "config" / "com.mo4tal.raft.barrel-loot-boost.cfg"
            cfg_target.write_text("USER_CUSTOM", encoding="utf-8")

            inst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(raft_dir), "--skip-backup", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(inst.returncode, 0, inst.stdout + inst.stderr)
            self.assertTrue((raft_dir / "BepInEx" / "plugins" / "RaftSimplified" / "BarrelLootBoost.dll").is_file())
            self.assertEqual(cfg_target.read_text(encoding="utf-8"), "USER_CUSTOM")

            uninst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(raft_dir), "--uninstall", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(uninst.returncode, 0, uninst.stdout + uninst.stderr)
            self.assertFalse((raft_dir / "BepInEx" / "plugins" / "RaftSimplified").exists())


class TestInstallBepInExSecurity(unittest.TestCase):
    def test_zip_slip_prefix_and_sibling_path_rejected(self) -> None:
        import importlib.util

        spec = importlib.util.spec_from_file_location("install_bepinex", SCRIPTS_DIR / "install-bepinex.py")
        assert spec and spec.loader
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)

        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            raft_dir = tmp_path / "Raft"
            raft_dir.mkdir()
            (raft_dir / "Raft.exe").write_bytes(b"MZ")

            bad_zip = tmp_path / "bad.zip"
            with zipfile.ZipFile(bad_zip, "w") as zf:
                zf.writestr("../RaftEvil/pwn.dll", b"bad")

            manifest = tmp_path / "manifest.json"
            with self.assertRaises(RuntimeError):
                mod.install(bad_zip, raft_dir, manifest, dry_run=False)
            self.assertFalse((tmp_path / "RaftEvil" / "pwn.dll").exists())

    def test_install_bepinex_preserves_existing_config(self) -> None:
        import importlib.util

        spec = importlib.util.spec_from_file_location("install_bepinex", SCRIPTS_DIR / "install-bepinex.py")
        assert spec and spec.loader
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)

        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            raft_dir = tmp_path / "Raft"
            (raft_dir / "BepInEx" / "config").mkdir(parents=True)
            (raft_dir / "Raft.exe").write_bytes(b"MZ")
            user_cfg = raft_dir / "BepInEx" / "config" / "com.mo4tal.raft.barrel-loot-boost.cfg"
            user_cfg.write_text("KEEP_ME", encoding="utf-8")

            pkg_zip = tmp_path / "pkg.zip"
            with zipfile.ZipFile(pkg_zip, "w") as zf:
                zf.writestr("winhttp.dll", b"winhttp")
                zf.writestr("BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg", b"OVERWRITE")

            rc = mod.install(pkg_zip, raft_dir, tmp_path / "manifest.json", dry_run=False)
            self.assertEqual(rc, 0)
            self.assertEqual(user_cfg.read_text(encoding="utf-8"), "KEEP_ME")
            self.assertTrue((raft_dir / "winhttp.dll").is_file())


class TestDoctor(unittest.TestCase):
    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_doctor_json_schema(self) -> None:
        proc = run_script("doctor.py", "--json")
        self.assertEqual(proc.returncode, 0, proc.stderr)
        report = json.loads(proc.stdout)
        for section in ("project", "raft", "bepinex", "toolchain"):
            self.assertIn(section, report)
        self.assertTrue(report["raft"]["installed"])
        self.assertIn("hide_manager_go_enabled", report["bepinex"])
        self.assertIsInstance(report["bepinex"]["hide_manager_go_enabled"], bool)
        self.assertIn("deployed_plugins", report["bepinex"])
        self.assertIsInstance(report["bepinex"]["deployed_plugins"], dict)
        self.assertNotIn("antigravity", report)


class TestGitHygiene(unittest.TestCase):
    def test_no_ai_or_agent_files_tracked_in_git(self) -> None:
        proc = subprocess.run(
            ["git", "ls-files"],
            cwd=PROJECT_ROOT,
            capture_output=True,
            text=True,
            check=True,
        )
        tracked = [line.strip() for line in proc.stdout.splitlines() if line.strip()]
        forbidden_exact = {"AGENTS.md", "GEMINI.md", "CLAUDE.md"}
        forbidden_prefixes = (".agents/", ".claude/", ".cursor/", ".gemini/", ".codex/", ".aider")

        violations = [
            path
            for path in tracked
            if Path(path).name in forbidden_exact
            or path.startswith(forbidden_prefixes)
            or "antigravity" in path.lower()
        ]
        self.assertEqual(violations, [], f"Git tarafından izlenmemesi gereken AI/ajan dosyaları bulundu: {violations}")


class TestBepInExLifecycleHardening(unittest.TestCase):
    def test_ensure_bepinex_core_config_creates_fresh_file(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            raft_dir = Path(tmp) / "Raft"
            raft_dir.mkdir()

            changed = config.ensure_bepinex_core_config(raft_dir)
            self.assertTrue(changed)
            cfg_path = raft_dir / "BepInEx" / "config" / "BepInEx.cfg"
            self.assertTrue(cfg_path.is_file())
            self.assertEqual(
                cfg_path.read_text(encoding="utf-8"),
                "[Chainloader]\n\nHideManagerGameObject = true\n",
            )
            self.assertTrue(config.is_bepinex_hide_manager_enabled(raft_dir))
            self.assertFalse(config.ensure_bepinex_core_config(raft_dir))

    def test_ensure_bepinex_core_config_surgical_crlf_and_lf(self) -> None:
        for eol in ("\r\n", "\n"):
            with self.subTest(eol=repr(eol)):
                with tempfile.TemporaryDirectory() as tmp:
                    raft_dir = Path(tmp) / "Raft"
                    cfg_path = raft_dir / "BepInEx" / "config" / "BepInEx.cfg"
                    cfg_path.parent.mkdir(parents=True)

                    before_lines = [
                        f"[Caching]{eol}",
                        f"EnableAssemblyCache = true{eol}",
                        f"{eol}",
                        f"[Chainloader]{eol}",
                        f"## Hides BepInEx Manager GameObject{eol}",
                        f"# Default value: false{eol}",
                        f"HideManagerGameObject = false{eol}",
                        f"{eol}",
                        f"[Logging]{eol}",
                        f"UnityLogListening = true{eol}",
                    ]
                    expected_lines = list(before_lines)
                    expected_lines[6] = f"HideManagerGameObject = true{eol}"

                    cfg_path.write_bytes("".join(before_lines).encode("utf-8"))
                    self.assertFalse(config.is_bepinex_hide_manager_enabled(raft_dir))

                    self.assertTrue(config.ensure_bepinex_core_config(raft_dir))
                    self.assertEqual(cfg_path.read_bytes(), "".join(expected_lines).encode("utf-8"))
                    self.assertTrue(config.is_bepinex_hide_manager_enabled(raft_dir))

                    # Zaten true iken dosyaya tekrar dokunmaz
                    self.assertFalse(config.ensure_bepinex_core_config(raft_dir))

    def test_ensure_bepinex_core_config_adds_missing_section_or_key(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            raft_dir = Path(tmp) / "Raft"
            cfg_path = raft_dir / "BepInEx" / "config" / "BepInEx.cfg"
            cfg_path.parent.mkdir(parents=True)

            # Bölüm hiç yoksa sona ekler
            cfg_path.write_bytes(b"[Logging]\nUnityLogListening = true\n")
            self.assertTrue(config.ensure_bepinex_core_config(raft_dir))
            text = cfg_path.read_text(encoding="utf-8")
            self.assertIn("[Logging]\nUnityLogListening = true\n", text)
            self.assertIn("[Chainloader]\nHideManagerGameObject = true\n", text)
            self.assertTrue(config.is_bepinex_hide_manager_enabled(raft_dir))

            # Bölüm var ama anahtar yoksa bölümün içine ekler
            cfg_path.write_bytes(b"[Chainloader]\n# Comment\n\n[Logging]\nUnityLogListening = true\n")
            self.assertTrue(config.ensure_bepinex_core_config(raft_dir))
            self.assertEqual(
                cfg_path.read_text(encoding="utf-8"),
                "[Chainloader]\n# Comment\nHideManagerGameObject = true\n\n[Logging]\nUnityLogListening = true\n",
            )

    def test_clean_legacy_barrel_config_preserves_chance_percent(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            cfg_path = Path(tmp) / "com.mo4tal.raft.barrel-loot-boost.cfg"
            original = (
                "[Tier1_5x]\r\n"
                "Chance = 0.05\r\n"
                "ChancePercent = 5.0\r\n"
                "\r\n"
                "[Tier2_7x]\r\n"
                "  Chance = 0,03\r\n"
                "ChancePercent = 3.0\r\n"
            )
            cfg_path.write_bytes(original.encode("utf-8"))

            self.assertTrue(config.clean_legacy_barrel_config(cfg_path))
            cleaned = cfg_path.read_bytes().decode("utf-8")
            self.assertNotRegex(cleaned, r"(?m)^\s*Chance\s*=")
            self.assertIn("ChancePercent = 5.0\r\n", cleaned)
            self.assertIn("ChancePercent = 3.0\r\n", cleaned)
            self.assertFalse(config.clean_legacy_barrel_config(cfg_path))

    def test_deploy_local_hardens_bepinex_and_cleans_legacy_cfg(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            mod_bin = tmp_path / "mods" / "SampleMod" / "bin" / "Release"
            mod_bin.mkdir(parents=True)
            (tmp_path / "mods" / "SampleMod" / "SampleMod.csproj").write_text("<Project />\n", encoding="utf-8")
            (mod_bin / "SampleMod.dll").write_bytes(b"MZ-sample")

            raft_dir = tmp_path / "Raft"
            plugins_dir = raft_dir / "BepInEx" / "plugins" / "RaftSimplified"
            cfg_dir = raft_dir / "BepInEx" / "config"
            cfg_dir.mkdir(parents=True)
            (cfg_dir / "BepInEx.cfg").write_text("[Chainloader]\nHideManagerGameObject = false\n", encoding="utf-8")
            barrel_cfg = cfg_dir / "com.mo4tal.raft.barrel-loot-boost.cfg"
            barrel_cfg.write_text("[Tier1_5x]\nChance = 0.05\nChancePercent = 5.0\n", encoding="utf-8")

            proc = run_script(
                "deploy-local.py",
                "--mods-dir",
                str(tmp_path / "mods"),
                "--plugins-dir",
                str(plugins_dir),
            )
            self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
            self.assertTrue((plugins_dir / "SampleMod.dll").is_file())
            self.assertTrue(config.is_bepinex_hide_manager_enabled(raft_dir))
            self.assertEqual(
                barrel_cfg.read_text(encoding="utf-8"),
                "[Tier1_5x]\nChancePercent = 5.0\n",
            )


class TestCrossPlatformInstallersMatrix(unittest.TestCase):
    @unittest.skipIf(sys.platform == "win32", "Linux shell kurucu testi POSIX ortamında çalışır.")
    def test_install_linux_sh_fresh_upgrade_and_full_uninstall(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            pkg_dir = tmp_path / "pkg"
            (pkg_dir / "BepInEx" / "core").mkdir(parents=True)
            (pkg_dir / "BepInEx" / "plugins" / "RaftSimplified").mkdir(parents=True)
            (pkg_dir / "winhttp.dll").write_bytes(b"winhttp")
            (pkg_dir / "doorstop_config.ini").write_bytes(b"[UnityDoorstop]\nenabled=true\n")
            (pkg_dir / "BepInEx" / "core" / "BepInEx.dll").write_bytes(b"bep")
            (pkg_dir / "BepInEx" / "plugins" / "RaftSimplified" / "BarrelLootBoost.dll").write_bytes(b"mod")
            sh_copy = pkg_dir / "install-linux.sh"
            sh_copy.write_text((SCRIPTS_DIR / "install-linux.sh").read_text(encoding="utf-8"), encoding="utf-8")

            # 1) Taze kurulumda BepInEx.cfg oluşturma
            fresh_raft = tmp_path / "RaftFresh"
            fresh_raft.mkdir()
            (fresh_raft / "Raft.exe").write_bytes(b"MZ")
            fresh_inst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(fresh_raft), "--skip-backup", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(fresh_inst.returncode, 0, fresh_inst.stdout + fresh_inst.stderr)
            self.assertIn("[OK] BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)", fresh_inst.stdout)
            self.assertTrue(config.is_bepinex_hide_manager_enabled(fresh_raft))

            # 2) Mevcut kurulum yükseltmesi (HideManagerGameObject = false -> true, custom cfg + Chance temizliği)
            upg_raft = tmp_path / "RaftUpgrade"
            (upg_raft / "BepInEx" / "config").mkdir(parents=True)
            (upg_raft / "BepInEx" / "cache").mkdir(parents=True)
            (upg_raft / "Raft.exe").write_bytes(b"MZ")
            bep_cfg = upg_raft / "BepInEx" / "config" / "BepInEx.cfg"
            bep_cfg.write_bytes(
                b"[Caching]\r\nEnableAssemblyCache = true\r\n\r\n"
                b"[Chainloader]\r\nHideManagerGameObject = false\r\n\r\n"
                b"[Logging]\r\nUnityLogListening = true\r\n"
            )
            barrel_cfg = upg_raft / "BepInEx" / "config" / "com.mo4tal.raft.barrel-loot-boost.cfg"
            barrel_cfg.write_text("[Tier1_5x]\nChance = 0.05\nChancePercent = 8.5\n", encoding="utf-8")

            upg_inst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(upg_raft), "--skip-backup", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(upg_inst.returncode, 0, upg_inst.stdout + upg_inst.stderr)
            self.assertEqual(
                bep_cfg.read_bytes(),
                b"[Caching]\r\nEnableAssemblyCache = true\r\n\r\n"
                b"[Chainloader]\r\nHideManagerGameObject = true\r\n\r\n"
                b"[Logging]\r\nUnityLogListening = true\r\n",
            )
            self.assertEqual(barrel_cfg.read_text(encoding="utf-8"), "[Tier1_5x]\nChancePercent = 8.5\n")

            # 3) --uninstall ve --full-uninstall
            uninst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(upg_raft), "--uninstall", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(uninst.returncode, 0, uninst.stdout + uninst.stderr)
            self.assertFalse((upg_raft / "BepInEx" / "plugins" / "RaftSimplified").exists())
            self.assertTrue(barrel_cfg.is_file())

            full_uninst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(upg_raft), "--full-uninstall", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(full_uninst.returncode, 0, full_uninst.stdout + full_uninst.stderr)
            self.assertFalse((upg_raft / "winhttp.dll").exists())
            self.assertFalse((upg_raft / "doorstop_config.ini").exists())
            self.assertFalse((upg_raft / "BepInEx" / "core").exists())
            self.assertTrue(bep_cfg.is_file())
            self.assertTrue(barrel_cfg.is_file())

    def test_install_windows_ps1_lifecycle_hardening_contract(self) -> None:
        ps1_bytes = (SCRIPTS_DIR / "install-windows.ps1").read_bytes()
        self.assertTrue(ps1_bytes.startswith(b"\xef\xbb\xbf"))
        self.assertIn(b"\r\n", ps1_bytes)
        ps1_text = ps1_bytes.decode("utf-8-sig")
        self.assertIsNone(re.search(r"(?<![A-Za-z0-9_-])Join-Path(?![A-Za-z0-9_-])", ps1_text))
        self.assertIn("function Ensure-BepInExCoreConfig", ps1_text)
        self.assertIn("Ensure-BepInExCoreConfig -TargetRaftDir $targetRaft", ps1_text)
        self.assertIn("HideManagerGameObject = true", ps1_text)
        self.assertIn("com.mo4tal.raft.barrel-loot-boost.cfg", ps1_text)
        self.assertIn("[OK] BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)", ps1_text)

    def test_pack_windows_full_and_modonly_core_cfg_and_all_sha256_match(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            mod_bin = tmp_path / "mods" / "SampleMod" / "bin" / "Release"
            mod_bin.mkdir(parents=True)
            (mod_bin / "SampleMod.dll").write_bytes(b"MZ-sample-mod")

            bep_zip = tmp_path / "BepInEx_win_x64_test.zip"
            with zipfile.ZipFile(bep_zip, "w") as bz:
                bz.writestr("winhttp.dll", b"winhttp-bin")
                bz.writestr("doorstop_config.ini", b"[UnityDoorstop]\r\nenabled=true\r\n")
                bz.writestr("BepInEx/core/BepInEx.dll", b"bepinex-core")

            full_zip = tmp_path / "Full.zip"
            mod_only_zip = tmp_path / "ModOnly.zip"

            for args, out_zip in [
                (["--bepinex-zip", str(bep_zip)], full_zip),
                ([], mod_only_zip),
            ]:
                proc = run_script(
                    "pack-windows.py",
                    "--source-dir",
                    str(tmp_path / "mods"),
                    "--version",
                    "1.3.0",
                    *args,
                    "--out",
                    str(out_zip),
                )
                self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
                with zipfile.ZipFile(out_zip, "r") as zf:
                    names = set(zf.namelist())
                    self.assertIn("BepInEx/config/BepInEx.cfg", names)
                    bep_cfg_text = zf.read("BepInEx/config/BepInEx.cfg").decode("utf-8")
                    self.assertIn("[Chainloader]", bep_cfg_text)
                    self.assertIn("HideManagerGameObject = true", bep_cfg_text)

                    sums_raw = zf.read("SHA256SUMS.txt").decode("utf-8")
                    sum_entries: dict[str, str] = {}
                    for line in sums_raw.splitlines():
                        if not line.strip():
                            continue
                        digest, rel_name = line.split("  ", 1)
                        sum_entries[rel_name] = digest

                    expected_files = names - {"SHA256SUMS.txt"}
                    self.assertEqual(set(sum_entries.keys()), expected_files)
                    for rel_name, expected_digest in sum_entries.items():
                        actual_digest = hashlib.sha256(zf.read(rel_name)).hexdigest()
                        self.assertEqual(actual_digest, expected_digest, f"SHA-256 uyuşmazlığı: {rel_name}")


_CS_TYPE_ALIASES: dict[str, str] = {
    "Boolean": "bool",
    "System.Boolean": "bool",
    "bool": "bool",
    "Byte": "byte",
    "System.Byte": "byte",
    "byte": "byte",
    "SByte": "sbyte",
    "System.SByte": "sbyte",
    "sbyte": "sbyte",
    "Int16": "short",
    "System.Int16": "short",
    "short": "short",
    "UInt16": "ushort",
    "System.UInt16": "ushort",
    "ushort": "ushort",
    "Int32": "int",
    "System.Int32": "int",
    "int": "int",
    "UInt32": "uint",
    "System.UInt32": "uint",
    "uint": "uint",
    "Int64": "long",
    "System.Int64": "long",
    "long": "long",
    "UInt64": "ulong",
    "System.UInt64": "ulong",
    "ulong": "ulong",
    "Single": "float",
    "System.Single": "float",
    "float": "float",
    "Double": "double",
    "System.Double": "double",
    "double": "double",
    "Char": "char",
    "System.Char": "char",
    "char": "char",
    "String": "string",
    "System.String": "string",
    "string": "string",
    "Object": "object",
    "System.Object": "object",
    "object": "object",
}

_ECMA_PRIMITIVES: dict[int, str] = {
    0x01: "void",
    0x02: "bool",
    0x03: "char",
    0x04: "sbyte",
    0x05: "byte",
    0x06: "short",
    0x07: "ushort",
    0x08: "int",
    0x09: "uint",
    0x0A: "long",
    0x0B: "ulong",
    0x0C: "float",
    0x0D: "double",
    0x0E: "string",
    0x18: "IntPtr",
    0x19: "UIntPtr",
    0x1C: "object",
}


def _normalize_cs_type_name(type_expr: str) -> str:
    cleaned = type_expr.strip().rstrip("&")
    if cleaned.endswith("[]"):
        return _normalize_cs_type_name(cleaned[:-2]) + "[]"
    if "<" in cleaned:
        base = cleaned[: cleaned.find("<")].split("`")[0]
        base_short = base.split(".")[-1].split("+")[-1]
        return _CS_TYPE_ALIASES.get(base_short, base_short) + "<>"
    short = cleaned.split(".")[-1].split("+")[-1]
    return _CS_TYPE_ALIASES.get(cleaned, _CS_TYPE_ALIASES.get(short, short))


@dataclass(frozen=True)
class _BinaryTypeRecord:
    dll_name: str
    full_name: str
    short_name: str
    extends: str | None
    fields: frozenset[str]
    methods: tuple[tuple[str, tuple[str, ...]], ...]
    properties: frozenset[str]


class _ManagedBinaryIndex:
    """Raft_Data/Managed/*.dll içindeki tüm TypeDef, kalıtım (TypeSpec dahil), Field, Property ve MethodDef imzalarını indeksler."""

    def __init__(self, managed_dir: Path) -> None:
        self.by_full: dict[str, list[_BinaryTypeRecord]] = {}
        self.by_short_top: dict[str, list[_BinaryTypeRecord]] = {}
        self.by_short_any: dict[str, list[_BinaryTypeRecord]] = {}
        for dll in sorted(managed_dir.glob("*.dll")):
            self._load_dll(dll)

    def _load_dll(self, path: Path) -> None:
        d = path.read_bytes()
        if len(d) < 0x40 or d[:2] != b"MZ":
            return
        pe_off = struct.unpack_from("<I", d, 0x3C)[0]
        if pe_off + 24 > len(d) or d[pe_off : pe_off + 4] != b"PE\x00\x00":
            return
        num_sec = struct.unpack_from("<H", d, pe_off + 6)[0]
        opt_sz = struct.unpack_from("<H", d, pe_off + 20)[0]
        opt_off = pe_off + 24
        magic = struct.unpack_from("<H", d, opt_off)[0]
        if magic == 0x10B:
            dd_off = opt_off + 96
        elif magic == 0x20B:
            dd_off = opt_off + 112
        else:
            return
        sec_off = opt_off + opt_sz
        sections = [struct.unpack_from("<IIII", d, sec_off + i * 40 + 8) for i in range(num_sec)]

        def rva_to_off(rva: int) -> int:
            for vsize, vaddr, raw_sz, raw_ptr in sections:
                if vaddr <= rva < vaddr + max(vsize, raw_sz):
                    return raw_ptr + (rva - vaddr)
            raise ValueError(f"RVA eşlenemedi: {rva:#x}")

        cli_rva, cli_sz = struct.unpack_from("<II", d, dd_off + 14 * 8)
        if not cli_rva or not cli_sz:
            return
        cli_off = rva_to_off(cli_rva)
        meta_rva, _ = struct.unpack_from("<II", d, cli_off + 8)
        meta_off = rva_to_off(meta_rva)
        if d[meta_off : meta_off + 4] != b"BSJB":
            return
        ver_len = struct.unpack_from("<I", d, meta_off + 12)[0]
        pos = meta_off + 16 + ((ver_len + 3) & ~3)
        _, num_streams = struct.unpack_from("<HH", d, pos)
        pos += 4
        streams: dict[str, tuple[int, int]] = {}
        for _ in range(num_streams):
            soff, ssz = struct.unpack_from("<II", d, pos)
            pos += 8
            ne = d.find(b"\x00", pos)
            streams[d[pos:ne].decode("ascii", errors="replace")] = (meta_off + soff, ssz)
            pos = ((ne + 1) + 3) & ~3

        tname = "#~" if "#~" in streams else "#-" if "#-" in streams else None
        if not tname or "#Strings" not in streams or "#Blob" not in streams:
            return
        sh = d[streams["#Strings"][0] : streams["#Strings"][0] + streams["#Strings"][1]]
        bh = d[streams["#Blob"][0] : streams["#Blob"][0] + streams["#Blob"][1]]
        tbl_off, _ = streams[tname]
        _, _, _, hs, _ = struct.unpack_from("<IBBBB", d, tbl_off)
        valid_mask, _ = struct.unpack_from("<QQ", d, tbl_off + 8)
        c = tbl_off + 24
        rc: dict[int, int] = {}
        for tid in range(64):
            if (valid_mask >> tid) & 1:
                rc[tid] = struct.unpack_from("<I", d, c)[0]
                c += 4
            else:
                rc[tid] = 0

        ssz = 4 if (hs & 1) else 2
        gsz = 4 if (hs & 2) else 2
        bsz = 4 if (hs & 4) else 2

        def idx(tid: int) -> int:
            return 4 if rc.get(tid, 0) >= 65536 else 2

        def coded(tables: tuple[int, ...], bits: int) -> int:
            return 4 if max(rc.get(t, 0) for t in tables) >= (1 << (16 - bits)) else 2

        def ru(sz: int) -> int:
            nonlocal c
            val = struct.unpack_from("<H" if sz == 2 else "<I", d, c)[0]
            c += sz
            return val

        def cstr(off: int) -> str:
            end = sh.find(b"\x00", off)
            return sh[off : (end if end != -1 else len(sh))].decode("utf-8", errors="replace")

        def read_cu(buf: bytes, off: int) -> tuple[int, int]:
            b0 = buf[off]
            if (b0 & 0x80) == 0:
                return b0, off + 1
            if (b0 & 0xC0) == 0x80:
                return ((b0 & 0x3F) << 8) | buf[off + 1], off + 2
            return ((b0 & 0x1F) << 24) | (buf[off + 1] << 16) | (buf[off + 2] << 8) | buf[off + 3], off + 4

        ext_sz = coded((0x02, 0x01, 0x1B), 2)
        fidx = idx(0x04)
        midx = idx(0x06)
        pidx = idx(0x08)
        pridx = idx(0x17)
        mdor = coded((0x06, 0x0A), 1)

        # 0x00 Module, 0x01 TypeRef
        c += rc[0x00] * (2 + ssz + 3 * gsz)
        rs_sz = coded((0x00, 0x1A, 0x23, 0x01), 2)
        trefs: list[tuple[str, str]] = []
        for _ in range(rc[0x01]):
            ru(rs_sz)
            ni = ru(ssz)
            nsi = ru(ssz)
            trefs.append((cstr(nsi), cstr(ni)))

        # 0x02 TypeDef
        raw_td: list[tuple[int, str, str, int, int, int]] = []
        for _ in range(rc[0x02]):
            fl = ru(4)
            nm = cstr(ru(ssz))
            ns = cstr(ru(ssz))
            ext = ru(ext_sz)
            f_start = ru(fidx)
            m_start = ru(midx)
            raw_td.append((fl, nm, ns, ext, f_start, m_start))

        # 0x03 FieldPtr, 0x04 Field
        c += rc[0x03] * fidx
        fields: list[str] = []
        for _ in range(rc[0x04]):
            ru(2)
            fields.append(cstr(ru(ssz)))
            ru(bsz)

        # 0x05 MethodPtr, 0x06 MethodDef
        c += rc[0x05] * midx
        raw_methods: list[tuple[str, int]] = []
        for _ in range(rc[0x06]):
            ru(4)
            ru(2)
            ru(2)
            mname = cstr(ru(ssz))
            sig = ru(bsz)
            ru(pidx)
            raw_methods.append((mname, sig))

        # 0x07..0x14
        c += rc[0x07] * pidx + rc[0x08] * (4 + ssz) + rc[0x09] * (idx(0x02) + ext_sz)
        c += rc[0x0A] * (coded((0x02, 0x01, 0x1A, 0x06, 0x1B), 3) + ssz + bsz)
        c += rc[0x0B] * (2 + coded((0x04, 0x08, 0x17), 2) + bsz)
        c += rc[0x0C] * (
            coded(
                (
                    0x06, 0x04, 0x01, 0x02, 0x08, 0x09, 0x0A, 0x00, 0x0E, 0x17, 0x14,
                    0x11, 0x1A, 0x1B, 0x20, 0x23, 0x26, 0x27, 0x28, 0x2A, 0x2C, 0x2B,
                ),
                5,
            )
            + coded((0x06, 0x0A), 3)
            + bsz
        )
        c += rc[0x0D] * (coded((0x04, 0x08), 1) + bsz)
        c += rc[0x0E] * (2 + coded((0x02, 0x06, 0x20), 2) + bsz)
        c += rc[0x0F] * (6 + idx(0x02)) + rc[0x10] * (4 + fidx) + rc[0x11] * bsz
        c += rc[0x12] * (idx(0x02) + idx(0x14)) + rc[0x13] * idx(0x14) + rc[0x14] * (2 + ssz + ext_sz)

        # 0x15 PropertyMap, 0x16 PropertyPtr, 0x17 Property
        pmaps: dict[int, int] = {}
        for _ in range(rc[0x15]):
            td_i = ru(idx(0x02))
            p_start = ru(pridx)
            pmaps[td_i] = p_start
        c += rc[0x16] * pridx
        props: list[str] = []
        for _ in range(rc[0x17]):
            ru(2)
            props.append(cstr(ru(ssz)))
            ru(bsz)

        # 0x18..0x1B (TypeSpec)
        c += rc[0x18] * (2 + midx + coded((0x14, 0x17), 1)) + rc[0x19] * (idx(0x02) + 2 * mdor) + rc[0x1A] * ssz
        tspecs = [ru(bsz) for _ in range(rc[0x1B])]

        # 0x1C..0x28
        c += rc[0x1C] * (2 + coded((0x04, 0x06), 1) + ssz + idx(0x1A)) + rc[0x1D] * (4 + fidx)
        c += rc[0x1E] * 8 + rc[0x1F] * 4
        c += rc[0x20] * (16 + bsz + 2 * ssz) + rc[0x21] * 4 + rc[0x22] * 12 + rc[0x23] * (12 + 2 * bsz + 2 * ssz)
        c += rc[0x24] * (4 + idx(0x23)) + rc[0x25] * (12 + idx(0x23)) + rc[0x26] * (4 + ssz + bsz)
        c += rc[0x27] * (8 + 2 * ssz + coded((0x26, 0x23, 0x27), 2))
        c += rc[0x28] * (8 + ssz + coded((0x26, 0x23), 2))

        # 0x29 NestedClass
        nested = {ru(idx(0x02)): ru(idx(0x02)) for _ in range(rc[0x29])}

        def td_fullname(td1: int) -> str:
            _fl, nm, ns, _ex, _fs, _ms = raw_td[td1 - 1]
            if td1 in nested:
                return f"{td_fullname(nested[td1])}+{nm}"
            return f"{ns}.{nm}" if ns else nm

        def resolve_tdor_full(tok: int) -> str | None:
            tag = tok & 3
            row = tok >> 2
            if tag == 0 and 1 <= row <= len(raw_td):
                return td_fullname(row)
            if tag == 1 and 1 <= row <= len(trefs):
                rns, rnm = trefs[row - 1]
                return f"{rns}.{rnm}" if rns else rnm
            return None

        def resolve_tdor_short(tok: int) -> str:
            tag = tok & 3
            row = tok >> 2
            if tag == 0 and 1 <= row <= len(raw_td):
                return raw_td[row - 1][1]
            if tag == 1 and 1 <= row <= len(trefs):
                return trefs[row - 1][1]
            return "?"

        def resolve_tspec_base(sig_idx: int) -> str | None:
            if sig_idx <= 0 or sig_idx >= len(bh):
                return None
            _, p = read_cu(bh, sig_idx)
            if p < len(bh) and bh[p] == 0x15:
                p += 1
                if p < len(bh) and bh[p] in (0x11, 0x12):
                    p += 1
                    tok, _ = read_cu(bh, p)
                    return resolve_tdor_full(tok)
            return None

        def parse_ptype(p: int, end: int) -> tuple[str, int]:
            while p < end and bh[p] in (0x1F, 0x20, 0x45):
                if bh[p] in (0x1F, 0x20):
                    p += 1
                    _, p = read_cu(bh, p)
                else:
                    p += 1
            if p >= end:
                return "?", p
            et = bh[p]
            p += 1
            if et in _ECMA_PRIMITIVES:
                return _ECMA_PRIMITIVES[et], p
            if et in (0x11, 0x12):
                tok, p = read_cu(bh, p)
                return resolve_tdor_short(tok), p
            if et == 0x10:
                return parse_ptype(p, end)
            if et == 0x1D:
                inner, p = parse_ptype(p, end)
                return f"{inner}[]", p
            if et == 0x14:
                inner, p = parse_ptype(p, end)
                _, p = read_cu(bh, p)
                ns_cnt, p = read_cu(bh, p)
                for _ in range(ns_cnt):
                    _, p = read_cu(bh, p)
                nl_cnt, p = read_cu(bh, p)
                for _ in range(nl_cnt):
                    _, p = read_cu(bh, p)
                return f"{inner}[]", p
            if et == 0x15:
                p += 1  # CLASS/VALUETYPE
                tok, p = read_cu(bh, p)
                base_nm = resolve_tdor_short(tok)
                gcnt, p = read_cu(bh, p)
                for _ in range(gcnt):
                    _, p = parse_ptype(p, end)
                return f"{base_nm.split('`')[0]}<>", p
            if et in (0x13, 0x1E):
                gidx, p = read_cu(bh, p)
                return f"T{gidx}", p
            if et == 0x0F:
                inner, p = parse_ptype(p, end)
                return f"{inner}*", p
            return f"unk_{et:#x}", end

        methods: list[tuple[str, tuple[str, ...]]] = []
        for mname, sig in raw_methods:
            ptypes: list[str] = []
            if 0 < sig < len(bh):
                blen, p = read_cu(bh, sig)
                end = p + blen
                cc = bh[p]
                p += 1
                if cc & 0x10:
                    _, p = read_cu(bh, p)
                pc, p = read_cu(bh, p)
                _, p = parse_ptype(p, end)
                for _ in range(pc):
                    pt, p = parse_ptype(p, end)
                    ptypes.append(_normalize_cs_type_name(pt))
            methods.append((mname, tuple(ptypes)))

        pm_items = sorted(pmaps.items(), key=lambda x: x[1])
        prop_ranges: dict[int, list[str]] = {}
        for i, (td_i, start_p) in enumerate(pm_items):
            end_p = pm_items[i + 1][1] if i + 1 < len(pm_items) else len(props) + 1
            prop_ranges[td_i] = props[max(0, start_p - 1) : max(0, end_p - 1)]

        for i, (_fl, nm, _ns, ext, fl, ml) in enumerate(raw_td):
            td1 = i + 1
            f_end = raw_td[i + 1][4] if i + 1 < len(raw_td) else len(fields) + 1
            m_end = raw_td[i + 1][5] if i + 1 < len(raw_td) else len(methods) + 1
            ext_name = None
            if ext:
                tag = ext & 3
                row = ext >> 2
                if tag in (0, 1):
                    ext_name = resolve_tdor_full(ext)
                elif tag == 2 and 1 <= row <= len(tspecs):
                    ext_name = resolve_tspec_base(tspecs[row - 1])
            fn = td_fullname(td1)
            rec = _BinaryTypeRecord(
                dll_name=path.name,
                full_name=fn,
                short_name=nm,
                extends=ext_name,
                fields=frozenset(fields[max(0, fl - 1) : max(0, f_end - 1)]),
                methods=tuple(methods[max(0, ml - 1) : max(0, m_end - 1)]),
                properties=frozenset(prop_ranges.get(td1, [])),
            )
            self.by_full.setdefault(fn, []).append(rec)
            if td1 not in nested:
                self.by_short_top.setdefault(nm, []).append(rec)
            self.by_short_any.setdefault(nm, []).append(rec)

    def lookup(self, type_name: str, usings: list[str]) -> list[_BinaryTypeRecord]:
        candidates = [type_name]
        if "." in type_name:
            candidates.append(type_name.replace(".", "+"))
        for u in usings:
            candidates.append(f"{u}.{type_name}")
            if "." in type_name:
                candidates.append(f"{u}.{type_name.replace('.', '+')}")
        for cand in candidates:
            if cand in self.by_full:
                return self.by_full[cand]
        short = type_name.split(".")[-1]
        return self.by_short_top.get(short) or self.by_short_any.get(short) or []

    def resolve_members(
        self, type_name: str, usings: list[str]
    ) -> tuple[bool, set[str], list[tuple[str, tuple[str, ...]]], set[str]]:
        roots = self.lookup(type_name, usings)
        if not roots:
            return False, set(), [], set()
        visited: set[tuple[str, str]] = set()
        queue = list(roots)
        fields: set[str] = set()
        methods: list[tuple[str, tuple[str, ...]]] = []
        properties: set[str] = set()
        while queue:
            rec = queue.pop(0)
            key = (rec.dll_name, rec.full_name)
            if key in visited:
                continue
            visited.add(key)
            fields |= rec.fields
            methods.extend(rec.methods)
            properties |= rec.properties
            if rec.extends:
                queue.extend(self.by_full.get(rec.extends, []))
        return True, fields, methods, properties


def _strip_cs_comments_preserving_literals(src: str) -> str:
    """C# tek/çok satırlı yorumları temizler; normal/verbatim string ve char literallerini korur."""
    out: list[str] = []
    i = 0
    n = len(src)
    while i < n:
        if src[i : i + 2] == '@"' or src[i : i + 3] in ('$@"', '@$"'):
            prefix_len = 2 if src[i : i + 2] == '@"' else 3
            out.append(src[i : i + prefix_len])
            i += prefix_len
            while i < n:
                ch = src[i]
                out.append(ch)
                i += 1
                if ch == '"':
                    if i < n and src[i] == '"':
                        out.append(src[i])
                        i += 1
                    else:
                        break
            continue
        if src[i] == '"':
            out.append('"')
            i += 1
            while i < n:
                ch = src[i]
                out.append(ch)
                i += 1
                if ch == "\\" and i < n:
                    out.append(src[i])
                    i += 1
                elif ch == '"':
                    break
            continue
        if src[i] == "'":
            out.append("'")
            i += 1
            while i < n:
                ch = src[i]
                out.append(ch)
                i += 1
                if ch == "\\" and i < n:
                    out.append(src[i])
                    i += 1
                elif ch == "'":
                    break
            continue
        if src[i : i + 2] == "//":
            nl = src.find("\n", i)
            if nl == -1:
                break
            i = nl
            continue
        if src[i : i + 2] == "/*":
            end = src.find("*/", i + 2)
            i = end + 2 if end != -1 else n
            out.append(" ")
            continue
        out.append(src[i])
        i += 1
    return "".join(out)


def _read_balanced_delimiter(src: str, start_idx: int, open_ch: str = "(", close_ch: str = ")") -> tuple[str, int]:
    depth = 0
    i = start_idx
    n = len(src)
    while i < n:
        c = src[i]
        if c == '"':
            i += 1
            while i < n:
                if src[i] == "\\" and i + 1 < n:
                    i += 2
                elif src[i] == '"':
                    i += 1
                    break
                else:
                    i += 1
            continue
        if c == "'":
            i += 1
            while i < n:
                if src[i] == "\\" and i + 1 < n:
                    i += 2
                elif src[i] == "'":
                    i += 1
                    break
                else:
                    i += 1
            continue
        if c == open_ch:
            depth += 1
        elif c == close_ch:
            depth -= 1
            if depth == 0:
                return src[start_idx + 1 : i], i
        i += 1
    return "", n


def _split_top_level_args(arg_str: str) -> list[str]:
    args: list[str] = []
    depth = 0
    cur: list[str] = []
    i = 0
    n = len(arg_str)
    while i < n:
        c = arg_str[i]
        if c == '"':
            cur.append(c)
            i += 1
            while i < n:
                cur.append(arg_str[i])
                if arg_str[i] == "\\" and i + 1 < n:
                    i += 1
                    cur.append(arg_str[i])
                    i += 1
                elif arg_str[i] == '"':
                    i += 1
                    break
                else:
                    i += 1
            continue
        if c == "'":
            cur.append(c)
            i += 1
            while i < n:
                cur.append(arg_str[i])
                if arg_str[i] == "\\" and i + 1 < n:
                    i += 1
                    cur.append(arg_str[i])
                    i += 1
                elif arg_str[i] == "'":
                    i += 1
                    break
                else:
                    i += 1
            continue
        if c in "([{<":
            depth += 1
            cur.append(c)
        elif c in ")]}>":
            depth -= 1
            cur.append(c)
        elif c == "," and depth == 0:
            item = "".join(cur).strip()
            if item:
                args.append(item)
            cur = []
        else:
            cur.append(c)
        i += 1
    tail = "".join(cur).strip()
    if tail:
        args.append(tail)
    return args


def _extract_cs_member_literal(expr: str) -> str | None:
    expr = expr.strip()
    m_str = re.fullmatch(r'"([^"]+)"', expr)
    if m_str:
        return m_str.group(1)
    m_nameof = re.fullmatch(r"nameof\(([^)]+)\)", expr)
    if m_nameof:
        return m_nameof.group(1).split(".")[-1].strip()
    return None


def _extract_typeof_param_list(arg_list: list[str]) -> tuple[str, ...] | None:
    for arg in arg_list:
        a = arg.strip()
        if re.fullmatch(r"new\s+(?:System\.)?Type\s*\[\s*0\s*\]|Array\.Empty<\s*(?:System\.)?Type\s*>\s*\(\s*\)", a):
            return ()
        if re.match(r"new(?:\s+(?:System\.)?Type)?\s*\[\s*\]\s*\{", a):
            b_inner, _ = _read_balanced_delimiter(a, a.find("{"), "{", "}")
            items = _split_top_level_args(b_inner)
            if items and all(item.strip().startswith("typeof(") for item in items):
                parsed: list[str] = []
                for item in items:
                    inner_t, _ = _read_balanced_delimiter(item.strip(), item.strip().find("("), "(", ")")
                    parsed.append(_normalize_cs_type_name(inner_t))
                return tuple(parsed)
    return None


def _extract_cs_binary_targets(
    cs_source: str,
) -> tuple[list[str], list[tuple[str, str, str, tuple[str, ...] | None]]]:
    """C# kaynağından (usings, [(kind, target_type, member_name, param_types_or_none), ...]) çıkarır."""
    stripped = _strip_cs_comments_preserving_literals(cs_source)
    usings = re.findall(r"(?m)^\s*using\s+([A-Za-z0-9_.]+)\s*;", stripped)
    targets: list[tuple[str, str, str, tuple[str, ...] | None]] = []

    # 1. AccessTools.* çağrıları
    for match in re.finditer(
        r"AccessTools\.(FieldRefAccess|Field|Property|PropertyGetter|PropertySetter|Method|Constructor)\b",
        stripped,
    ):
        kind = match.group(1)
        pos = match.end()
        while pos < len(stripped) and stripped[pos].isspace():
            pos += 1
        gargs = None
        if pos < len(stripped) and stripped[pos] == "<":
            gargs, end_g = _read_balanced_delimiter(stripped, pos, "<", ">")
            pos = end_g + 1
            while pos < len(stripped) and stripped[pos].isspace():
                pos += 1
        if pos >= len(stripped) or stripped[pos] != "(":
            continue
        inner, _ = _read_balanced_delimiter(stripped, pos, "(", ")")
        args = _split_top_level_args(inner)
        ttype: str | None = None
        member: str | None = None
        param_types: tuple[str, ...] | None = None

        if kind == "FieldRefAccess":
            if gargs and len(_split_top_level_args(gargs)) == 2 and args and args[0].startswith('"'):
                ttype = _split_top_level_args(gargs)[0].strip()
                member = _extract_cs_member_literal(args[0])
            elif args and args[0].startswith("typeof("):
                ttype, _ = _read_balanced_delimiter(args[0], args[0].find("("), "(", ")")
                member = _extract_cs_member_literal(args[1]) if len(args) > 1 else None
        elif kind == "Constructor":
            if args and args[0].startswith("typeof("):
                ttype, _ = _read_balanced_delimiter(args[0], args[0].find("("), "(", ")")
                member = ".ctor"
                param_types = _extract_typeof_param_list(args[1:])
        else:
            if args and args[0].startswith("typeof("):
                ttype, _ = _read_balanced_delimiter(args[0], args[0].find("("), "(", ")")
                member = _extract_cs_member_literal(args[1]) if len(args) > 1 else None
                if kind == "Method":
                    param_types = _extract_typeof_param_list(args[2:])

        if ttype and member:
            norm_kind = kind
            if kind == "PropertyGetter":
                norm_kind = "Method"
                member = f"get_{member}"
            elif kind == "PropertySetter":
                norm_kind = "Method"
                member = f"set_{member}"
            targets.append((norm_kind, ttype.strip(), member, param_types))

    # 2. [HarmonyPatch(...)] öznitelikleri (sınıf düzeyi typeof(T) kalıtımı dahil)
    class_target_type: str | None = None
    for match in re.finditer(r"\[HarmonyPatch\s*\(", stripped):
        inner, _ = _read_balanced_delimiter(stripped, match.end() - 1, "(", ")")
        args = _split_top_level_args(inner)
        if not args:
            continue

        if args[0].startswith("typeof("):
            ttype, _ = _read_balanced_delimiter(args[0], args[0].find("("), "(", ")")
            ttype = ttype.strip()
            if len(args) == 1:
                class_target_type = ttype
                continue
            rest = args[1:]
        elif class_target_type is not None:
            ttype = class_target_type
            rest = args
        else:
            continue

        if not rest:
            continue
        arg1 = rest[0].strip()
        param_types = _extract_typeof_param_list(rest[1:])
        method_kind = next((a.strip() for a in rest[1:] if a.strip().startswith("MethodType.")), None)

        if arg1 == "MethodType.Constructor":
            member = ".ctor"
        else:
            member = _extract_cs_member_literal(arg1)
            if member and method_kind == "MethodType.Getter":
                member = f"get_{member}"
            elif member and method_kind == "MethodType.Setter":
                member = f"set_{member}"

        if member:
            targets.append(("HarmonyPatch", ttype, member, param_types))

    return usings, targets


def _verify_cs_binary_targets(
    index: _ManagedBinaryIndex,
    source_label: str,
    cs_source: str,
) -> tuple[int, list[str]]:
    usings, targets = _extract_cs_binary_targets(cs_source)
    errors: list[str] = []
    for kind, ttype, member, param_types in targets:
        found, fields, methods, props = index.resolve_members(ttype, usings)
        if not found:
            errors.append(f"{source_label}: {kind}({ttype}, {member}) -> TİP BULUNAMADI")
            continue

        if kind in ("FieldRefAccess", "Field"):
            if member not in fields:
                errors.append(f"{source_label}: {kind}({ttype}, {member}) -> ALAN BULUNAMADI")
        elif kind == "Property":
            if member not in props:
                errors.append(f"{source_label}: {kind}({ttype}, {member}) -> ÖZELLİK (Property) BULUNAMADI")
        else:
            matching_sigs = [sig for mname, sig in methods if mname == member]
            if not matching_sigs:
                errors.append(f"{source_label}: {kind}({ttype}, {member}) -> METOD BULUNAMADI")
            elif param_types is not None and param_types not in matching_sigs:
                errors.append(
                    f"{source_label}: {kind}({ttype}, {member}, params={param_types}) -> "
                    f"İMZA UYUŞMAZLIĞI (mevcut: {matching_sigs})"
                )
    return len(targets), errors


def _extract_cs_method_body(cs_source: str, signature_regex: str) -> str | None:
    stripped = _strip_cs_comments_preserving_literals(cs_source)
    m = re.search(signature_regex, stripped)
    if m is None:
        return None
    brace_idx = stripped.find("{", m.end())
    if brace_idx == -1:
        return None
    body, _ = _read_balanced_delimiter(stripped, brace_idx, "{", "}")
    return body


class TestModLifecycleAndBinaryContract(unittest.TestCase):
    def test_mods_and_template_have_lifecycle_armor(self) -> None:
        plugin_files = sorted((PROJECT_ROOT / "mods").glob("*/Plugin.cs"))
        template_file = PROJECT_ROOT / "templates" / "mod-skeleton" / "Plugin.cs.tmpl"
        self.assertTrue(plugin_files, "mods/*/Plugin.cs bulunamadı")
        self.assertTrue(template_file.is_file(), "templates/mod-skeleton/Plugin.cs.tmpl bulunamadı")

        for path in [*plugin_files, template_file]:
            text = path.read_text(encoding="utf-8")
            self.assertIn("HideFlags.HideAndDontSave", text, f"HideFlags.HideAndDontSave eksik: {path}")
            self.assertIn("IsQuittingApplication", text, f"IsQuittingApplication koruması eksik: {path}")

    def test_chat_sync_wire_protocols_are_ascii_and_turkish_chat_has_fallback(self) -> None:
        # Ağ protokolü önekleri saf ASCII ve birbirinden ayrı olmalı (Windows <-> Linux/Proton eşliği).
        protocol_files = sorted((PROJECT_ROOT / "mods").glob("*/Core/*SyncProtocol*.cs"))
        self.assertGreaterEqual(len(protocol_files), 4, f"En az 4 SyncProtocol dosyası bekleniyordu: {protocol_files}")
        prefixes: dict[str, str] = {}
        for proto_path in protocol_files:
            rel = proto_path.relative_to(PROJECT_ROOT).as_posix()
            text = proto_path.read_text(encoding="utf-8")
            match = re.search(r'(?:public|internal|private)?\s*const\s+string\s+\w+\s*=\s*"(\[RS[^"]+)";', text)
            self.assertIsNotNone(match, f"Prefix sabiti bulunamadı: {rel}")
            prefix = match.group(1)  # type: ignore[union-attr]
            self.assertTrue(prefix.isascii(), f"Ağ öneki ASCII olmalı: {prefix}")
            self.assertTrue(prefix.startswith("[RS"), prefix)
            prefixes[rel] = prefix
        values = list(prefixes.values())
        self.assertEqual(len(set(values)), len(values))
        for a in values:
            for b in values:
                if a != b:
                    self.assertFalse(b.startswith(a), f"Çakışan ağ önekleri: {a} / {b}")

        # Sohbete Türkçe yazan her mod, TurkishLocalization yoksa ASCII'ye düşmeli (kutu □ glif riski).
        chat_writers = sorted(
            p for p in (PROJECT_ROOT / "mods").glob("*/**/*.cs") if "CreateLocalChatMessage" in p.read_text(encoding="utf-8")
        )
        self.assertTrue(chat_writers)
        for cs_path in chat_writers:
            text = cs_path.read_text(encoding="utf-8")
            self.assertIn("com.mo4tal.raft.turkish-localization", text, f"TurkishLocalization tespiti eksik: {cs_path}")
            self.assertRegex(
                text, r"Sanitize|AsciiText|AsciiTurkish|FormatDisplayTurkish", f"ASCII sohbet geri dönüşü eksik: {cs_path}"
            )

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_raft_binary_contract_for_all_mod_targets(self) -> None:
        expected_targets = [
            ("Pickup", "AddItemToInventory"),
            ("PickupChanneling", "RemoveYield"),
            ("PickupChanneling", "collectLastYieldFromPickupScript"),
            ("PlayerInventory", "AddItem"),
            ("ItemManager", "allAvailableItems"),
            ("ItemManager", "LoadAllItems"),
            ("ItemManager", "Initialize"),
            ("ItemManager", "PreloadAllItems"),
            ("ItemInstance_Inventory", "stackSize"),
            ("Slot", "SetItem"),
            ("GameManager", "Awake"),
            ("GameManager", "IsQuittingApplication"),
            ("ChatTextFieldController", "CreateLocalChatMessage"),
            ("ChatTextFieldController", "CreatePlayerJoinText"),
            ("ChatManager", "SendChatMessage"),
            ("ChatManager", "HandleChatMessageInput"),
            ("Inventory_ResearchTable", "Research"),
            ("NoteBook", "UnlockFrequency"),
            ("RGD_ResearchTableWorld", "RestoreResearchTableWorld"),
            ("InventoryPickup", "ShowItem"),
            ("InventoryPickup", "items"),
            ("InventoryPickupMenuItem", "SetItem"),
            ("InventoryPickupMenuItem", "canvasGroup"),
            ("Block", "Damage"),
            ("Block", "Repair"),
            ("Block", "get_Reinforced"),
            ("AI_State_Attack_Block_Shark", "InitiateAttackOnBlock"),
            ("Inventory", "sortButton"),
            ("Inventory", "Show"),
            ("Inventory", "allSlots"),
            ("PlayerInventory", "Start"),
            ("PlayerInventory", "Update"),
            # v3.0.1 — TurkishLocalization (I2.Loc)
            ("I2.Loc.LocalizationManager", "mCurrentLanguage"),
            ("I2.Loc.LocalizationManager", "mLanguageCode"),
            ("I2.Loc.LocalizationManager", "InitializeIfNeeded"),
            ("I2.Loc.LocalizationManager", "UpdateSources"),
            ("I2.Loc.LocalizationManager", "EnableChangingCultureInfo"),
            ("I2.Loc.LocalizationManager", "TryGetTranslation"),
            ("I2.Loc.LocalizationManager", "ApplyLocalizationParams"),
            ("I2.Loc.Localize", "OnLocalize"),
            ("I2.Loc.Localize", "CurrentLocalizeComponent"),
            ("Settings", "Start"),
            ("PauseMenu", "network"),
            ("PauseMenu", "OnLocalizeEvent"),
            ("BlueprintComponent", "OnLocalizeEvent"),
            # v3.0.0 — MobHealthBar
            ("Network_Entity", "Damage"),
            ("Raft_Network", "WorldHasBeenRecieved"),
            # v3.0.0 — HarvestEverything
            ("Axe", "OnAxeHit"),
            ("Machete", "OnMeleeHit"),
            ("Shovel", "DigDown"),
            ("Hook", "HandleGathering"),
            # v3.0.0 — PlayerCompass / RaftQoL / kısayol korumaları
            ("WorldShiftManager", "ResetToCenter"),
            ("Pickup", "OnSceneEvent"),
            ("KeybindInterface", "AssigningKey"),
            ("CanvasHelper", "UIState"),
            ("Cheat", "UseCheats"),
        ]
        members_cache: dict[str, set[str]] = {}
        for type_name, member_name in expected_targets:
            if type_name not in members_cache:
                proc = run_script("inspect-raft.py", "show", type_name, "--json")
                self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
                entries = json.loads(proc.stdout)
                exact = [e for e in entries if e.get("full_name") == type_name or e.get("name") == type_name]
                self.assertTrue(exact, f"{type_name} tam eşleşmesi bulunamadı")
                names: set[str] = set()
                for entry in exact:
                    names |= {f["name"] for f in entry["fields"]} | {m["name"] for m in entry["methods"]}
                members_cache[type_name] = names
            self.assertIn(member_name, members_cache[type_name], f"{type_name}.{member_name} Assembly-CSharp.dll içinde yok")

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_raft_binary_contract_for_v3_entity_types(self) -> None:
        for type_name in ("AI_NetworkBehaviour", "Seagull", "Reciever", "Handheld_Compass", "Landmark"):
            proc = run_script("inspect-raft.py", "show", type_name, "--json")
            self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
            entries = json.loads(proc.stdout)
            self.assertTrue(
                any(e.get("full_name") == type_name for e in entries),
                f"{type_name} Assembly-CSharp.dll içinde yok",
            )

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_all_mod_reflection_and_harmony_targets_exist_in_raft_binaries(self) -> None:
        index = _ManagedBinaryIndex(config.RAFT_MANAGED_DIR)
        self.assertEqual(
            len(index.by_full.get("Settings", [])),
            1,
            "ECMA-335 NestedClass çözümü global Settings sınıfını tekil olarak ayırmalıdır.",
        )

        total_checked = 0
        all_errors: list[str] = []
        mod_cs_files = sorted(
            p
            for p in (PROJECT_ROOT / "mods").glob("*/**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        self.assertTrue(mod_cs_files, "mods/ altında C# kaynak dosyası bulunamadı.")

        # Çapraz mod köprüleri (AccessTools.TypeByName + GetMethod)
        mod_type_methods: dict[str, set[str]] = {}
        for cs_path in mod_cs_files:
            stripped = _strip_cs_comments_preserving_literals(cs_path.read_text(encoding="utf-8"))
            ns_match = re.search(r"(?m)^\s*namespace\s+([A-Za-z0-9_.]+)\s*[;{]", stripped)
            cls_match = re.search(r"\bclass\s+([A-Za-z0-9_]+)\b", stripped)
            if ns_match and cls_match:
                full_cls = f"{ns_match.group(1)}.{cls_match.group(1)}"
                methods = set(
                    re.findall(
                        r"\bpublic\s+static\s+(?:async\s+)?[A-Za-z0-9_<>?.\[\]]+\s+([A-Za-z0-9_]+)\s*\(",
                        stripped,
                    )
                )
                mod_type_methods.setdefault(full_cls, set()).update(methods)

        for cs_path in mod_cs_files:
            src = cs_path.read_text(encoding="utf-8")
            rel = cs_path.relative_to(PROJECT_ROOT).as_posix()
            cnt, errs = _verify_cs_binary_targets(index, rel, src)
            total_checked += cnt
            all_errors.extend(errs)

            # Çapraz mod AccessTools.TypeByName("RaftSimplified....") kontrolleri
            stripped = _strip_cs_comments_preserving_literals(src)
            for m_type in re.finditer(r'AccessTools\.TypeByName\(\s*"(RaftSimplified\.[^"]+)"\s*\)', stripped):
                target_type = m_type.group(1)
                if target_type not in mod_type_methods:
                    all_errors.append(f"{rel}: AccessTools.TypeByName({target_type}) -> HEDEF MOD SINIFI YOK")
            for m_get in re.finditer(r'\.GetMethod\(\s*"([^"]+)"', stripped):
                method_name = m_get.group(1)
                # Sadece aynı dosyada RaftSimplified köprü tipi varsa kontrol et
                bridge_types = re.findall(r'AccessTools\.TypeByName\(\s*"(RaftSimplified\.[^"]+)"\s*\)', stripped)
                if bridge_types and not any(method_name in mod_type_methods.get(bt, set()) for bt in bridge_types):
                    all_errors.append(f"{rel}: Bridge GetMethod({method_name}) -> {bridge_types} içinde BULUNAMADI")

        self.assertGreaterEqual(total_checked, 120, f"Beklenenden az yansıtma/patch hedefi tarandı: {total_checked}")
        self.assertEqual(
            all_errors,
            [],
            "Gerçek Raft Managed DLL ikilileriyle uyuşmayan AccessTools / HarmonyPatch hedefleri:\n  - "
            + "\n  - ".join(all_errors),
        )

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_binary_contract_scanner_catches_invalid_targets(self) -> None:
        index = _ManagedBinaryIndex(config.RAFT_MANAGED_DIR)
        synthetic_bad = """
        using HarmonyLib;
        using I2.Loc;
        using UnityEngine;
        namespace TestDummy {
            [HarmonyPatch]
            class Bad {
                void F() {
                    AccessTools.Field(typeof(ItemInstance_Equipment), "equipType");
                    AccessTools.Property(typeof(Item_Base), "NonExistentProperty");
                    AccessTools.Method(typeof(MissingTypeXYZ), "Foo");
                }
                [HarmonyPatch(typeof(LocalizationManager), "MissingMethod")]
                static void P1() {}
                [HarmonyPatch(typeof(Block), nameof(Block.Damage), new[] { typeof(string) })]
                static void P2() {}
            }
        }
        """
        checked, errors = _verify_cs_binary_targets(index, "synthetic_bad.cs", synthetic_bad)
        self.assertEqual(checked, 5)
        self.assertEqual(len(errors), 5, f"Beklenen 5 hata yakalanamadı: {errors}")

        synthetic_good = """
        using HarmonyLib;
        using I2.Loc;
        using System;
        namespace TestDummy {
            [HarmonyPatch]
            class Good {
                void F() {
                    AccessTools.Field(typeof(ItemInstance_Equipment), "slotType");
                    AccessTools.Property(typeof(Item_Base), nameof(Item_Base.UniqueName));
                }
                [HarmonyPatch(typeof(LocalizeTarget_UnityUI_Text), nameof(LocalizeTarget_UnityUI_Text.DoLocalize), new[] { typeof(Localize), typeof(string), typeof(string) })]
                static void P1() {}
                [HarmonyPatch(typeof(Settings), nameof(Settings.Start), new Type[0])]
                static void P2() {}
            }
        }
        """
        checked_ok, errors_ok = _verify_cs_binary_targets(index, "synthetic_good.cs", synthetic_good)
        self.assertEqual(checked_ok, 4)
        self.assertEqual(errors_ok, [], f"Geçerli hedefler hatalı işaretlendi: {errors_ok}")


class TestV3SevenModSuiteContract(unittest.TestCase):
    """v3.9.0: 9 modun kimlik, kısayol, çıktı keşfi ve Windows + Linux paket sözleşmesi."""

    def test_all_seven_mods_have_expected_identity_versions_and_tests(self) -> None:
        projects = {p.stem: p for p in config.list_mod_projects()}
        self.assertEqual(set(projects), set(EXPECTED_MODS), "mods/ altındaki mod kümesi v3.9.0 listesiyle uyuşmuyor")

        seen_guids: set[str] = set()
        for name, (guid, version) in EXPECTED_MODS.items():
            with self.subTest(mod=name):
                csproj = projects[name]
                version_el = ET.parse(csproj).getroot().find("./PropertyGroup/Version")
                self.assertIsNotNone(version_el)
                self.assertEqual(version_el.text, version)  # type: ignore[union-attr]
                plugin_src = (csproj.parent / "Plugin.cs").read_text(encoding="utf-8")
                self.assertIn(f'PluginGuid = "{guid}"', plugin_src)
                self.assertIn(f'PluginVersion = "{version}"', plugin_src)
                self.assertRegex(guid, r"^com\.mo4tal\.raft\.[a-z0-9]+(?:-[a-z0-9]+)*$")
                self.assertNotIn(guid, seen_guids)
                seen_guids.add(guid)
                self.assertIn("UnpatchSelf", plugin_src, f"OnDestroy UnpatchSelf eksik: {name}")
                test_projects = list((PROJECT_ROOT / "tests" / f"{name}.Tests").glob("*.csproj"))
                self.assertEqual(len(test_projects), 1, f"{name}.Tests xUnit projesi eksik")

    def test_default_hotkeys_are_unique_and_match_documented_table(self) -> None:
        binds = collect_default_keycode_binds()
        active = [(mod, key, code) for mod, key, code in binds if code != "None"]
        codes = [code for _, _, code in active]
        self.assertEqual(len(codes), len(set(codes)), f"Çakışan varsayılan kısayollar: {active}")

        by_mod: dict[str, set[str]] = {}
        for mod, _, code in active:
            by_mod.setdefault(mod, set()).add(code)
        self.assertEqual(by_mod, EXPECTED_DEFAULT_HOTKEYS)

        pack = load_script_module("pack-windows.py", "pack_windows_hotkeys")
        packaged: dict[str, set[str]] = {}
        for key, mod, _ in pack.DEFAULT_HOTKEYS:
            packaged.setdefault(mod, set()).add(key)
        self.assertEqual(packaged, EXPECTED_DEFAULT_HOTKEYS, "KURULUM-*.txt kısayol tablosu koddan sapmış")

        # Kurucu özet satırları da aynı kısayolları göstermeli.
        linux_text = (SCRIPTS_DIR / "install-linux.sh").read_text(encoding="utf-8")
        win_text = (SCRIPTS_DIR / "install-windows.ps1").read_bytes().decode("utf-8-sig")
        for key_set in EXPECTED_DEFAULT_HOTKEYS.values():
            for code in key_set:
                self.assertIn(f"{code}=", linux_text)
                self.assertIn(f"{code}=", win_text)

    def test_dll_discovery_ignores_dependencies_intermediates_and_debug(self) -> None:
        pack = load_script_module("pack-windows.py", "pack_windows_discovery")
        deploy = load_script_module("deploy-local.py", "deploy_local_discovery")
        with tempfile.TemporaryDirectory() as tmp:
            mods_dir = make_fake_mod_tree(Path(tmp), EXPECTED_MODS, with_noise=True)
            expected = sorted(f"{name}.dll" for name in EXPECTED_MODS)

            packed = pack.collect_dlls(mods_dir, "Release")
            self.assertEqual(sorted(p.name for p in packed), expected)
            self.assertTrue(all(p.parent.name == "Release" and p.parent.parent.name == "bin" for p in packed))

            deployed = deploy.find_built_dlls(mods_dir, "Release")
            self.assertEqual(sorted(p.name for p in deployed), expected)

    def test_scripts_have_no_hardcoded_mod_dll_lists(self) -> None:
        for script in ("deploy-local.py", "pack-windows.py", "install-linux.sh", "install-windows.ps1", "doctor.py", "config.py"):
            text = (SCRIPTS_DIR / script).read_bytes().decode("utf-8-sig")
            for name in EXPECTED_MODS:
                self.assertNotIn(f"{name}.dll", text, f"{script} içinde sabit kodlu DLL adı: {name}.dll")

    def test_release_full_and_modonly_zips_bundle_all_seven_mods_for_windows_and_linux(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            mods_dir = make_fake_mod_tree(tmp_path, EXPECTED_MODS, with_noise=True)
            bep_zip = tmp_path / "BepInEx_win_x64_5.4.23.2.zip"
            with zipfile.ZipFile(bep_zip, "w") as bz:
                bz.writestr("winhttp.dll", b"winhttp")
                bz.writestr("doorstop_config.ini", b"[UnityDoorstop]\r\nenabled=true\r\n")
                bz.writestr("BepInEx/core/BepInEx.dll", b"bepinex-core")

            for kind, extra in (("Full", ["--bepinex-zip", str(bep_zip)]), ("ModOnly", [])):
                with self.subTest(kind=kind):
                    out_zip = tmp_path / "dist" / f"RaftSimplified-v3.9.0-{kind}.zip"
                    proc = run_script(
                        "pack-windows.py", "--source-dir", str(mods_dir), "--version", "3.9.0", *extra, "--out", str(out_zip)
                    )
                    self.assertEqual(proc.returncode, 0, proc.stdout + proc.stderr)
                    with zipfile.ZipFile(out_zip, "r") as zf:
                        names = set(zf.namelist())
                        plugin_dlls = {n for n in names if n.startswith("BepInEx/plugins/")}
                        self.assertEqual(
                            plugin_dlls,
                            {f"BepInEx/plugins/RaftSimplified/{name}.dll" for name in EXPECTED_MODS},
                        )
                        for expected in (
                            "KUR-WINDOWS.bat",
                            "KALDIR-WINDOWS.bat",
                            "install-windows.ps1",
                            "install-linux.sh",
                            "KURULUM-WINDOWS.txt",
                            "KURULUM-LINUX.txt",
                            "SHA256SUMS.txt",
                            "BepInEx/config/BepInEx.cfg",
                        ):
                            self.assertIn(expected, names)
                        self.assertEqual(("winhttp.dll" in names), kind == "Full")
                        self.assertFalse(any("/obj/" in n or n.endswith(".pdb") for n in names))
                        self.assertFalse(any(n.endswith(".md") for n in names))

                        mode = (zf.getinfo("install-linux.sh").external_attr >> 16) & 0o777
                        self.assertEqual(mode, 0o755)
                        self.assertTrue(zf.read("install-windows.ps1").startswith(b"\xef\xbb\xbf"))

                        for readme in ("KURULUM-WINDOWS.txt", "KURULUM-LINUX.txt"):
                            text = zf.read(readme).decode("utf-8")
                            self.assertIn("v3.9.0", text)
                            self.assertIn("Mod DLL'leri (9)", text)
                            for name in EXPECTED_MODS:
                                self.assertIn(f"{name}.dll", text)
                            for key_set in EXPECTED_DEFAULT_HOTKEYS.values():
                                for code in key_set:
                                    self.assertIn(code, text)
                        self.assertIn("WINEDLLOVERRIDES", zf.read("KURULUM-LINUX.txt").decode("utf-8"))

                        sums = dict(
                            (line.split("  ", 1)[1], line.split("  ", 1)[0])
                            for line in zf.read("SHA256SUMS.txt").decode("utf-8").splitlines()
                            if line.strip()
                        )
                        self.assertEqual(set(sums), names - {"SHA256SUMS.txt"})
                        for rel, digest in sums.items():
                            self.assertEqual(hashlib.sha256(zf.read(rel)).hexdigest(), digest, rel)

    @unittest.skipIf(sys.platform == "win32", "Linux shell kurucu testi POSIX ortamında çalışır.")
    def test_install_linux_sh_installs_and_uninstalls_all_seven_mods(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            pkg_dir = tmp_path / "pkg"
            plugin_src = pkg_dir / "BepInEx" / "plugins" / "RaftSimplified"
            plugin_src.mkdir(parents=True)
            (pkg_dir / "BepInEx" / "core").mkdir(parents=True)
            (pkg_dir / "winhttp.dll").write_bytes(b"winhttp")
            (pkg_dir / "BepInEx" / "core" / "BepInEx.dll").write_bytes(b"bep")
            for name in EXPECTED_MODS:
                (plugin_src / f"{name}.dll").write_bytes(f"MZ-{name}".encode("ascii"))
            sh_copy = pkg_dir / "install-linux.sh"
            sh_copy.write_text((SCRIPTS_DIR / "install-linux.sh").read_text(encoding="utf-8"), encoding="utf-8")

            raft_dir = tmp_path / "Steam Library" / "steamapps" / "common" / "Raft"
            raft_dir.mkdir(parents=True)
            (raft_dir / "Raft.exe").write_bytes(b"MZ")

            inst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(raft_dir), "--skip-backup", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(inst.returncode, 0, inst.stdout + inst.stderr)
            installed = raft_dir / "BepInEx" / "plugins" / "RaftSimplified"
            self.assertEqual(sorted(p.name for p in installed.glob("*.dll")), sorted(f"{n}.dll" for n in EXPECTED_MODS))
            for name in EXPECTED_MODS:
                self.assertIn(f"[OK] Yüklü mod: {name}.dll", inst.stdout)
            self.assertIn("com.mo4tal.raft.*.cfg", inst.stdout)

            uninst = subprocess.run(
                ["bash", str(sh_copy), "--raft-dir", str(raft_dir), "--uninstall", "--non-interactive"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(uninst.returncode, 0, uninst.stdout + uninst.stderr)
            self.assertFalse(installed.exists())
            self.assertTrue((raft_dir / "winhttp.dll").is_file(), "--uninstall BepInEx çekirdeğini korumalı")

    def test_makefile_version_and_release_targets(self) -> None:
        makefile = (PROJECT_ROOT / "Makefile").read_text(encoding="utf-8")
        self.assertRegex(makefile, r"(?m)^VERSION \?= 3\.9\.0$")
        self.assertIn("RaftSimplified-v$(VERSION)-Full.zip", makefile)
        self.assertIn("RaftSimplified-v$(VERSION)-ModOnly.zip", makefile)
        self.assertIn("SHA256SUMS-v$(VERSION).txt", makefile)

    def test_readme_documents_all_seven_mods_and_hotkeys(self) -> None:
        readme = (PROJECT_ROOT / "README.md").read_text(encoding="utf-8")
        self.assertIn("v3.9.0", readme)
        for name in EXPECTED_MODS:
            self.assertIn(name, readme)
        for key_set in EXPECTED_DEFAULT_HOTKEYS.values():
            for code in key_set:
                self.assertIn(f"`{code}`", readme)
        mods_readme = (PROJECT_ROOT / "mods" / "README.md").read_text(encoding="utf-8")
        for name in EXPECTED_MODS:
            self.assertIn(name, mods_readme)

    def test_v301_startup_recursion_and_sdf_font_safety_contracts(self) -> None:
        # 1) TurkishLocalization: mCurrentLanguage doğrudan FieldRefAccess ile okunmalı; CurrentLanguage getter ASLA çağrılmamalı.
        i2_src = (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "I2IntegrationManager.cs").read_text(
            encoding="utf-8"
        )
        patches_src = (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Patches" / "LocalizationPatches.cs").read_text(
            encoding="utf-8"
        )
        font_src = (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "FontFallbackManager.cs").read_text(
            encoding="utf-8"
        )
        self.assertIn('"mCurrentLanguage"', i2_src)
        self.assertIn("FieldRefAccess", i2_src)
        for guard in ("_isUpdatingSources", "_isHandlingLocalizeEvent", "_isActivatingLanguage", "_isRegisteringSources"):
            self.assertIn(guard, i2_src)
        self.assertIn("_isUpdatingSources", patches_src)
        self.assertIn("_isScanningFonts", font_src)
        i2_active_code = "\n".join(line for line in i2_src.splitlines() if not line.lstrip().startswith("//"))
        self.assertNotIn("Helper.BroadCastLocalizeEvent(", i2_active_code)

        for cs_path in sorted((PROJECT_ROOT / "mods").glob("*/**/*.cs")):
            code_lines = [
                line for line in cs_path.read_text(encoding="utf-8").splitlines() if not line.lstrip().startswith("//")
            ]
            active_code = "\n".join(code_lines)
            self.assertNotIn(
                "LocalizationManager.CurrentLanguage",
                active_code,
                f"LocalizationManager.CurrentLanguage/Code getter çağrısı yasak (StackOverflow riski): {cs_path}",
            )

        # 2) Diğer 8 modun tamamı TurkishLocalization için SoftDependency tanımlamalı (deterministik yükleme sırası).
        for mod_name in EXPECTED_MODS:
            if mod_name == "TurkishLocalization":
                continue
            plugin_src = (PROJECT_ROOT / "mods" / mod_name / "Plugin.cs").read_text(encoding="utf-8")
            self.assertIn(
                '[BepInDependency("com.mo4tal.raft.turkish-localization", BepInDependency.DependencyFlags.SoftDependency)]',
                plugin_src,
                f"{mod_name}/Plugin.cs içinde TurkishLocalization SoftDependency eksik",
            )

        # 3) TMP_FontAsset sağlayıcıları ASLA OS dinamik fontu veya Arial.ttf üzerinde CreateFontAsset çağırmamalı.
        for rel in (
            "mods/BarrelLootBoost/Runtime/BarrelUiStyle.cs",
            "mods/HarvestEverything/Runtime/HarvestHudController.cs",
            "mods/MobHealthBar/Runtime/MobBarFontProvider.cs",
            "mods/PlayerCompass/Runtime/CompassFontManager.cs",
            "mods/SeaChart/Runtime/SeaChartFontProvider.cs",
        ):
            code_lines = [
                line
                for line in (PROJECT_ROOT / rel).read_text(encoding="utf-8").splitlines()
                if not line.lstrip().startswith("//")
            ]
            active_code = "\n".join(code_lines)
            self.assertIn("RaftTurkishFallback_DynamicSDF", active_code, rel)
            self.assertIn("NotoSemiCondensedRussianRegular", active_code, rel)
            self.assertNotIn("CreateDynamicFontFromOSFont", active_code, rel)
            self.assertNotIn("Arial.ttf", active_code, rel)
            self.assertNotIn("GetPathsToOSFonts", active_code, rel)

    def test_item_manager_load_all_items_postfixes_never_recurse(self) -> None:
        # ItemManager.GetAllItems() her çağrıda LoadAllItems()'ı çağırır; bu yüzden hiçbir LoadAllItems Postfix'i
        # içeriden ItemManager.GetAllItems()/LoadAllItems() çağırmamalı (StackOverflowException donmasını önler).
        sea_patches = (PROJECT_ROOT / "mods" / "SeaChart" / "Patches" / "SeaChartPatches.cs").read_text(encoding="utf-8")
        sea_active = "\n".join(l for l in sea_patches.splitlines() if not l.lstrip().startswith("//"))
        self.assertIn('"allAvailableItems"', sea_active)
        self.assertIn("_isRegisteringItems", sea_active)
        self.assertNotIn("ItemManager.GetAllItems(", sea_active)
        self.assertNotIn("ItemManager.LoadAllItems(", sea_active)

        i2_src = (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "I2IntegrationManager.cs").read_text(
            encoding="utf-8"
        )
        i2_active = "\n".join(l for l in i2_src.splitlines() if not l.lstrip().startswith("//"))
        self.assertIn('"allAvailableItems"', i2_active)
        self.assertIn("_isLocalizingItems", i2_active)
        m_loc = re.search(r"public static void LocalizeLoadedItemsIfReady\(\).*?(?=\n\s*(?:private|public|internal)\s|\Z)", i2_active, re.S)
        self.assertIsNotNone(m_loc)
        self.assertNotIn("ItemManager.GetAllItems(", m_loc.group(0))
        self.assertNotIn("ItemManager.LoadAllItems(", m_loc.group(0))

        patch_block_re = re.compile(r'\[HarmonyPatch\(typeof\(ItemManager\),\s*"LoadAllItems".*?(?=\[HarmonyPatch\(|\Z)', re.S)
        for cs_path in sorted((PROJECT_ROOT / "mods").glob("*/Patches/*.cs")):
            active = "\n".join(l for l in cs_path.read_text(encoding="utf-8").splitlines() if not l.lstrip().startswith("//"))
            for match in patch_block_re.finditer(active):
                block = match.group(0)
                self.assertNotIn("ItemManager.GetAllItems(", block, f"{cs_path} LoadAllItems yaması GetAllItems çağıramaz")
                self.assertNotIn("ItemManager.LoadAllItems(", block, f"{cs_path} LoadAllItems yaması kendini çağıramaz")


class TestV32ArchitectureAndRegressionContracts(unittest.TestCase):
    """v3.2.0: Slot sayacı font koruması, Preload yarışsızlığı, RaftQoL hizalama, SeaChart kamera/araştırma ve sıcak yol sözleşmeleri."""

    def test_preload_and_settings_start_have_no_get_all_items_race(self) -> None:
        loc_patches = (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Patches" / "LocalizationPatches.cs").read_text(
            encoding="utf-8"
        )
        settings_body = _extract_cs_method_body(loc_patches, r"void\s+SettingsStartPostfix\s*\(")
        self.assertIsNotNone(settings_body, "SettingsStartPostfix bulunamadı")
        self.assertNotIn("ItemManager.GetAllItems(", settings_body or "")
        self.assertNotIn("ItemManager.LoadAllItems(", settings_body or "")
        self.assertIn("ItemManager.ItemsLoaded", settings_body or "")

        stripped_loc = _strip_cs_comments_preserving_literals(loc_patches)
        self.assertRegex(
            stripped_loc,
            r"\[HarmonyPatch\(\s*typeof\(ItemManager\)\s*,\s*nameof\(ItemManager\.PreloadAllItems\)",
            "TurkishLocalization PreloadAllItems IEnumerator postfix sarmalayıcısı içermelidir.",
        )
        self.assertIn("MoveNext()", stripped_loc)

        # Hiçbir moddaki PreloadAllItems / Settings.Start yaması ItemManager.GetAllItems() tetiklememeli
        for cs_path in sorted((PROJECT_ROOT / "mods").glob("*/Patches/*.cs")):
            stripped = _strip_cs_comments_preserving_literals(cs_path.read_text(encoding="utf-8"))
            for match in re.finditer(
                r'\[HarmonyPatch\([^)]*(?:"PreloadAllItems"|PreloadAllItems|Settings\.Start)[^)]*\).*?(?=\[HarmonyPatch\(|\Z)',
                stripped,
                re.S,
            ):
                block = match.group(0)
                self.assertNotIn("ItemManager.GetAllItems(", block, f"{cs_path} başlangıç yaması GetAllItems çağıramaz")

    def test_slot_counter_font_protection_contract(self) -> None:
        policy_path = PROJECT_ROOT / "mods" / "TurkishLocalization" / "Core" / "LegacyTextFontPolicy.cs"
        self.assertTrue(policy_path.is_file(), f"Eksik politika dosyası: {policy_path}")
        policy_src = _strip_cs_comments_preserving_literals(policy_path.read_text(encoding="utf-8"))
        for symbol in ("IsNumericOrCountOnlyText", "ShouldPreserveOriginalSlotOrCounterFont", "ShouldUseVerticalOverflow"):
            self.assertIn(symbol, policy_src)

        font_mgr = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "FontFallbackManager.cs").read_text(encoding="utf-8")
        )
        self.assertIn("LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont", font_mgr)
        self.assertIn("VerticalWrapMode", font_mgr)
        self.assertIn("OriginalVerticalOverflow", font_mgr)
        self.assertIn("RestoreOriginalLegacyFonts", font_mgr)
        self.assertIn("verticalOverflow", font_mgr)

        loc_patches = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Patches" / "LocalizationPatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn("LocalizeTarget_UnityUI_Text", loc_patches)
        self.assertNotIn("LocalizeTarget_UnityStandard_Text", loc_patches)

    def test_seachart_camera_slot_type_and_isolation_contract(self) -> None:
        relief_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "Semi3DReliefRenderer.cs").read_text(encoding="utf-8")
        )
        m_near = re.search(r"_camera\.nearClipPlane\s*=\s*([+-]?\d+(?:\.\d+)?)f\s*;", relief_src)
        m_far = re.search(r"_camera\.farClipPlane\s*=\s*([+-]?\d+(?:\.\d+)?)f\s*;", relief_src)
        self.assertIsNotNone(m_near, "Semi3DReliefRenderer nearClipPlane ataması bulunamadı")
        self.assertIsNotNone(m_far, "Semi3DReliefRenderer farClipPlane ataması bulunamadı")
        near_val = float(m_near.group(1))  # type: ignore[union-attr]
        far_val = float(m_far.group(1))  # type: ignore[union-attr]
        self.assertGreater(near_val, 0.0, f"nearClipPlane pozitif olmalı: {near_val}")
        self.assertGreater(far_val, near_val, f"farClipPlane > nearClipPlane olmalı: {far_val} <= {near_val}")
        self.assertIn("_camera.enabled = false", relief_src)
        self.assertIn("LayerMasks.MASK_GroundMask", relief_src)
        self.assertIn("(1 << 0)", relief_src)
        self.assertNotIn("LayerMasks.MASK_Default", relief_src, "LayerMasks.MASK_Default bitmask değil 0 indeksidir; (1 << 0) kullanılmalı")

        registrar_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "SeaChartRecipeRegistrar.cs").read_text(encoding="utf-8")
        )
        self.assertIn('"slotType"', registrar_src)
        self.assertNotIn('"equipType"', registrar_src)
        self.assertIn("EnsureResearchTableAndCraftingMenuSynced", registrar_src)
        for field_reset in ("blueprintItem", "skins", "baseSkinItem", "selectedSkin"):
            self.assertIn(field_reset, registrar_src)

        modal_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "SeaChartHudAndModalController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ScreenPointToLocalPointInRectangle", modal_src)
        for cleanup_call in ("ReleaseLocalTextures", "_reliefRenderer.ReleaseAll", "ParchmentProceduralArt.ReleaseAll", "SeaChartRecipeRegistrar.ReleaseAssets", "SeaChartFontProvider.Release"):
            self.assertIn(cleanup_call, modal_src)

        sea_patches = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Patches" / "SeaChartPatches.cs").read_text(encoding="utf-8")
        )
        for isolated_type in ("MouseLook", "Hotbar", "Player", "UsableTool", "Axe", "FishingRod", "BlockCreator", "Throwable"):
            self.assertIn(f"typeof({isolated_type})", sea_patches)
        for sync_hook in ("InitializeRecipes", "CreateMenuItems", "SetTable", "RestoreResearchTableWorld"):
            self.assertIn(sync_hook, sea_patches)

        art_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "ParchmentProceduralArt.cs").read_text(encoding="utf-8")
        )
        self.assertIn("CartographicSeaBackdropSprite", art_src)
        self.assertIn("ParchmentScrollSheet", art_src)
        self.assertIn("ReleaseAll", art_src)

    def test_raft_qol_inventory_panel_alignment_contract(self) -> None:
        layout_math = PROJECT_ROOT / "mods" / "RaftQoL" / "Core" / "InventoryHeaderLayoutMath.cs"
        self.assertTrue(layout_math.is_file(), f"Eksik hizalama matematiği dosyası: {layout_math}")
        math_src = _strip_cs_comments_preserving_literals(layout_math.read_text(encoding="utf-8"))
        self.assertIn("ComputeTopRightAnchoredPosition", math_src)
        self.assertIn("Clamp", math_src)

        sorter_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Runtime" / "PlayerInventorySorterRuntime.cs").read_text(encoding="utf-8")
        )
        self.assertIn("InventoryHeaderLayoutMath", sorter_src)
        self.assertIn("SetParent(", sorter_src)
        self.assertIn("RemoveAllListeners()", sorter_src)
        self.assertIn("ReleaseAssets", sorter_src)
        self.assertNotRegex(sorter_src, r"\bplayerInventory\.Sort\s*\(")

        qol_patches = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Patches" / "PlayerInventorySortPatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn("CanvasHelper.OpenMenu", qol_patches)
        self.assertIn("SetBackpackActiveSlots", qol_patches)
        self.assertIn("OnInventoryOpenedOrResized", qol_patches)

    def test_mods_hotpath_and_asset_cleanup_contracts(self) -> None:
        mod_dirs = sorted(p.parent for p in config.list_mod_projects())
        for mod_dir in mod_dirs:
            mod_name = mod_dir.name
            cs_files = [
                p
                for p in sorted(mod_dir.glob("**/*.cs"))
                if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
            ]
            combined_active = "\n".join(_strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in cs_files)

            # Kültür mutasyonu yasağı (Windows/Linux Türkçe noktalı/noktasız I güvenliği)
            self.assertNotRegex(
                combined_active,
                r"(?:CurrentCulture|CurrentUICulture)\s*=",
                f"{mod_name} Thread/CultureInfo CurrentCulture mutasyonu yapmamalıdır.",
            )

            # Update / LateUpdate gövdelerinde doğrudan her kare FindObjectsOfType / FindObjectsOfTypeAll olmamalı
            for cs_path in cs_files:
                src = cs_path.read_text(encoding="utf-8")
                for method_name in ("Update", "LateUpdate"):
                    body = _extract_cs_method_body(src, rf"\bvoid\s+{method_name}\s*\(\s*\)")
                    if body is None:
                        continue
                    self.assertNotIn(
                        "FindObjectsOfType",
                        body,
                        f"{cs_path.name} {method_name}() içinde her kare FindObjectsOfType yasak",
                    )

            # GPU/Texture/Material/RenderTexture oluşturan modların OnDestroy'da temizlik yolu olmalı
            allocates_gpu = any(
                token in combined_active
                for token in ("new Texture2D(", "new RenderTexture(", "new Material(")
            )
            if allocates_gpu:
                plugin_src = _strip_cs_comments_preserving_literals((mod_dir / "Plugin.cs").read_text(encoding="utf-8"))
                self.assertRegex(
                    plugin_src,
                    r"ReleaseAll|ReleaseAssets|DestroyIfQuitting|DestroyInstance|Release\(",
                    f"{mod_name}/Plugin.cs OnDestroy içinde GPU/varlık temizliği çağrılmalıdır.",
                )


def _extract_cs_translation_entries(cs_paths: list[Path]) -> dict[str, str]:
    """C# sözlük dosyalarındaki d["key"] = "..." + "..."; atamalarını ReDoS riski olmadan ayrıştırır."""
    entries: dict[str, str] = {}
    assign_re = re.compile(r'(?:d|dict)\["([^"]+)"\]\s*=')
    esc_map = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "\\": "\\"}
    for cs_path in cs_paths:
        src = cs_path.read_text(encoding="utf-8")
        i = 0
        n = len(src)
        while i < n:
            m = assign_re.search(src, i)
            if not m:
                break
            key = m.group(1)
            j = m.end()
            parts: list[str] = []
            while j < n:
                ch = src[j]
                if ch == ";":
                    j += 1
                    break
                if ch == '"':
                    j += 1
                    buf: list[str] = []
                    while j < n:
                        c2 = src[j]
                        if c2 == "\\" and j + 1 < n:
                            buf.append(esc_map.get(src[j + 1], src[j + 1]))
                            j += 2
                        elif c2 == '"':
                            j += 1
                            break
                        else:
                            buf.append(c2)
                            j += 1
                    parts.append("".join(buf))
                elif ch == "/" and j + 1 < n and src[j + 1] == "/":
                    nl = src.find("\n", j)
                    j = n if nl < 0 else nl + 1
                else:
                    j += 1
            entries[key] = "".join(parts)
            i = j
    return entries


def _read_i2languages_text_terms(resources_assets_path: Path) -> dict[str, str]:
    """resources.assets içindeki I2Languages tablosundan boş olmayan metin (TermType=0) terimlerini okur."""
    import struct

    data = resources_assets_path.read_bytes()
    marker = b"\x0b\x00\x00\x00I2Languages\x00"
    start = data.find(marker)
    assert start >= 0, "resources.assets içinde I2Languages kaydı bulunamadı."

    def read_str(offset: int) -> tuple[str, int]:
        (length,) = struct.unpack_from("<i", data, offset)
        offset += 4
        text = data[offset : offset + length].decode("utf-8", errors="replace")
        offset += (length + 3) & ~3
        return text, offset

    pos = start + len(marker) + 12  # padding/header sonrası mTerms uzunluğu
    (count,) = struct.unpack_from("<i", data, pos)
    pos += 4
    assert 1000 < count < 10000, f"Beklenmeyen I2Languages mTerms sayısı: {count}"

    terms: dict[str, str] = {}
    for _ in range(count):
        term, pos = read_str(pos)
        (term_type,) = struct.unpack_from("<i", data, pos)
        pos += 4
        (lang_count,) = struct.unpack_from("<i", data, pos)
        pos += 4
        langs: list[str] = []
        for _ in range(lang_count):
            lang_text, pos = read_str(pos)
            langs.append(lang_text)
        (flag_count,) = struct.unpack_from("<i", data, pos)
        pos += 4 + ((flag_count + 3) & ~3)
        (touch_count,) = struct.unpack_from("<i", data, pos)
        pos += 4
        for _ in range(touch_count):
            _, pos = read_str(pos)
        if term_type == 0 and langs and langs[0]:
            terms[term] = langs[0]
    return terms


class TestV330Contracts(unittest.TestCase):
    """v3.3.0: CrewStatusHud ikili/protokol/font sözleşmesi, overlay uyumları ve %100 I2Languages kapsamı."""

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_crew_status_hud_raft_binary_targets_exist(self) -> None:
        expected_targets = [
            ("Network_Player", "playerNameTextMesh"),
            ("Network_Player", "visualName"),
            ("Network_Player", "characterSettings"),
            ("Network_Player", "currentModel"),
            ("Network_Player", "steamID"),
            ("Network_Player", "SetNameTagVisibility"),
            ("Network_Player", "get_IsLocalPlayer"),
            ("Network_Player", "get_Stats"),
            ("Network_Player", "get_RessurectComponent"),
            ("Network_Player", "get_BedComponent"),
            ("Network_Player", "get_PlayerScript"),
            ("PlayerStats", "stat_hunger"),
            ("PlayerStats", "stat_thirst"),
            ("PlayerStats", "stat_BonusHealth"),
            ("PlayerStats", "stat_oxygen"),
            ("PlayerStats", "hasDeathPrevention"),
            ("RessurectComponent", "get_BeingCarried"),
            ("RessurectComponent", "get_IsCarrying"),
            ("BedComponent", "get_Sleeping"),
            ("GeneralSettingsBox", "ShowNameTag"),
            ("GeneralSettingsBox", "ApplyNameTagSettingToGame"),
            ("ChatManager", "HandleChatMessageInput"),
            ("ChatTextFieldController", "CreatePlayerJoinText"),
            ("Dialogue_UI", "IsShowingDialogue"),
        ]
        members_cache: dict[str, set[str]] = {}
        for type_name, member_name in expected_targets:
            if type_name not in members_cache:
                proc = run_script("inspect-raft.py", "show", type_name, "--json")
                self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
                entries = json.loads(proc.stdout)
                exact = [e for e in entries if e.get("full_name") == type_name or e.get("name") == type_name]
                self.assertTrue(exact, f"{type_name} tam eşleşmesi bulunamadı")
                names: set[str] = set()
                for entry in exact:
                    names |= {f["name"] for f in entry["fields"]} | {m["name"] for m in entry["methods"]}
                members_cache[type_name] = names
            self.assertIn(member_name, members_cache[type_name], f"{type_name}.{member_name} Assembly-CSharp.dll içinde yok")

    def test_rsc_protocol_is_pure_ascii_and_disjoint_from_other_rs_prefixes(self) -> None:
        crew_dir = PROJECT_ROOT / "mods" / "CrewStatusHud"
        self.assertTrue(crew_dir.is_dir(), "mods/CrewStatusHud dizini eksik.")
        cs_files = sorted(p for p in crew_dir.glob("**/*.cs") if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix())
        combined = "\n".join(_strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in cs_files)

        prefix_matches = re.findall(r'"(\[RSC\|[^"]*)"', combined)
        self.assertTrue(prefix_matches, "CrewStatusHud içinde [RSC|1|... protokol öneki bulunamadı.")
        for pfx in prefix_matches:
            self.assertTrue(pfx.isascii(), f"[RSC] protokolü saf ASCII olmalı: {pfx}")
            self.assertTrue(pfx.startswith("[RSC|1|"), f"Beklenen sürüm öneki [RSC|1|: {pfx}")

        # Diğer [RS*|1|...] önekleriyle çakışmamalı
        other_prefixes = ("[RSG|1|", "[RSH|1|BREAK|", "[RSM|1|")
        for rsc_pfx in prefix_matches:
            for other in other_prefixes:
                self.assertFalse(rsc_pfx.startswith(other))
                self.assertFalse(other.startswith(rsc_pfx))

        # O(1) fast-exit ve InvariantCulture doğrulaması
        self.assertRegex(combined, r"\[0\]\s*!=\s*'\['")
        self.assertIn("InvariantCulture", combined)
        self.assertIn("CrewStatusExternalApi", combined)
        self.assertIn("TryGetPlayerSummary", combined)

    def test_v330_ui_overlay_o1_exit_and_term_alignment_contracts(self) -> None:
        # 1) Tüm ChatManager.HandleChatMessageInput prefix'lerinde O(1) '[' çıkışı olmalı
        for rel in (
            "mods/BarrelLootBoost/Patches/ProgressionCachePatches.cs",
            "mods/HarvestEverything/Patches/HarvestToolAndWorldPatches.cs",
            "mods/RaftQoL/Patches/ArmoredBlockDefensePatches.cs",
        ):
            src = _strip_cs_comments_preserving_literals((PROJECT_ROOT / rel).read_text(encoding="utf-8"))
            self.assertIn("text[0] != '['", src, f"{rel}: O(1) '[' fast-exit eksik")

        # 2) Modal harita & altyazı (Dialogue_UI) çakışmasızlık koruması
        for rel in (
            "mods/BarrelLootBoost/Runtime/BarrelStatusUiController.cs",
            "mods/HarvestEverything/Runtime/HarvestHudController.cs",
            "mods/RaftQoL/Runtime/PlayerInventorySorterRuntime.cs",
        ):
            src = _strip_cs_comments_preserving_literals((PROJECT_ROOT / rel).read_text(encoding="utf-8"))
            self.assertIn("IsMapModalOpen", src, f"{rel}: SeaChart IsMapModalOpen uyumu eksik")
            self.assertIn("Dialogue_UI.IsShowingDialogue", src, f"{rel}: Dialogue_UI.IsShowingDialogue uyumu eksik")

        # 3) BarrelLootBoost terim tutarlılığı & inceltilmiş sesli harfler (ÂâÎîÛû)
        lore_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "LoreCatalog.cs").read_text(encoding="utf-8")
        )
        prog_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "ProgressionEvaluator.cs").read_text(encoding="utf-8")
        )
        self.assertIn("Varuna Noktası", lore_src)
        self.assertNotIn("Varuna Point", lore_src)
        self.assertIn("Varuna Noktası", prog_src)
        self.assertNotIn("Varuna Point", prog_src)
        for style_rel in (
            "mods/BarrelLootBoost/Runtime/BarrelUiStyle.cs",
            "mods/HarvestEverything/Runtime/HarvestHudController.cs",
        ):
            style_src = _strip_cs_comments_preserving_literals((PROJECT_ROOT / style_rel).read_text(encoding="utf-8"))
            for ch in ("Â", "â", "Î", "î", "Û", "û"):
                self.assertIn(ch, style_src, f"{style_rel}: prewarm karakteri eksik ({ch})")

        # 4) CrewStatusHud font & SoftDependency sözleşmesi
        crew_files = sorted(
            p for p in (PROJECT_ROOT / "mods" / "CrewStatusHud").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        crew_combined = "\n".join(_strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in crew_files)
        self.assertIn("com.mo4tal.raft.turkish-localization", crew_combined)
        self.assertIn("RaftTurkishFallback_DynamicSDF", crew_combined)

        # 5) SeaChart & PlayerCompass acil durum köprüsü ve terim tutarlılığı
        sea_files = sorted(
            p for p in (PROJECT_ROOT / "mods" / "SeaChart").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        compass_files = sorted(
            p for p in (PROJECT_ROOT / "mods" / "PlayerCompass").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        sea_combined = "\n".join(_strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in sea_files)
        compass_combined = "\n".join(_strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in compass_files)
        self.assertNotIn("Asma Yapışkanı", sea_combined)
        self.assertIn("TryGetPlayerSummary", sea_combined)
        self.assertIn("TryGetPlayerSummary", compass_combined)

    def test_turkish_localization_covers_all_story_voicelines_and_placeholders(self) -> None:
        tr_core = PROJECT_ROOT / "mods" / "TurkishLocalization" / "Core"
        cs_files = [tr_core / "TranslationCatalog.cs", *sorted((tr_core / "TranslationDictionary").glob("*.cs"))]
        tr_dict = _extract_cs_translation_entries(cs_files)
        self.assertGreaterEqual(
            len(tr_dict),
            1716,
            f"TurkishLocalization v1.1.1 sözlüğü en az 1716 terim kapsamalıdır (bulunan: {len(tr_dict)}).",
        )

        resources_assets = config.RAFT_DIR / "Raft_Data" / "resources.assets"
        if not resources_assets.is_file():
            return

        i2_terms = _read_i2languages_text_terms(resources_assets)
        self.assertGreaterEqual(len(i2_terms), 1716)

        missing = sorted(set(i2_terms) - set(tr_dict))
        self.assertEqual(
            missing,
            [],
            f"I2Languages içinde eksik {len(missing)} Türkçe terim var: {missing[:15]}",
        )

        ph_re = re.compile(r"\{\[[^\]]+\]\}|\{\d+\}")
        ph_mismatches: list[tuple[str, list[str], list[str]]] = []
        for term, en_text in i2_terms.items():
            tr_text = tr_dict.get(term, "")
            en_ph = sorted(ph_re.findall(en_text))
            tr_ph = sorted(ph_re.findall(tr_text))
            if en_ph != tr_ph:
                ph_mismatches.append((term, en_ph, tr_ph))
        self.assertEqual(
            ph_mismatches,
            [],
            f"Yer tutucu ({{[...]}} / {{0}}) uyuşmazlığı tespit edildi: {ph_mismatches[:10]}",
        )


class TestV340Contracts(unittest.TestCase):
    """v3.4.0: Envanter Sırala Canvas raycaster koruması, HarvestEverything kürek/katman/Landmark sınırı, 3+ co-op röle ve performans sözleşmeleri."""

    def test_raft_qol_sort_button_avoids_raycasterless_brown_background_canvas(self) -> None:
        sorter_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Runtime" / "PlayerInventorySorterRuntime.cs").read_text(encoding="utf-8")
        )
        math_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Core" / "InventoryHeaderLayoutMath.cs").read_text(encoding="utf-8")
        )
        self.assertIn("HasActiveGraphicRaycasterForCanvasBoundary", sorter_src)
        self.assertIn("ResolveInteractiveButtonHostRect", sorter_src)
        self.assertIn("HasTitleBounds", math_src)
        self.assertIn("TitleMinY", math_src)

    def test_harvest_everything_bounded_landmark_layers_and_shovel_channel(self) -> None:
        resolver_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "HarvestEverything" / "Runtime" / "TargetHierarchyResolver.cs").read_text(encoding="utf-8")
        )
        runtime_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "HarvestEverything" / "Runtime" / "HarvestRuntimeController.cs").read_text(encoding="utf-8")
        )
        patches_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "HarvestEverything" / "Patches" / "HarvestToolAndWorldPatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn("InspectBoundedHierarchyCategories", resolver_src)
        self.assertIn('LayerMask.NameToLayer("Tree")', runtime_src)
        self.assertIn('LayerMask.NameToLayer("Debris")', runtime_src)
        self.assertIn("ShovelChannelItemPostfix", patches_src)
        self.assertIn("ShovelResetShovelPostfix", patches_src)

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_harvest_shovel_binary_targets_exist(self) -> None:
        proc = run_script("inspect-raft.py", "show", "Shovel", "--json")
        self.assertEqual(proc.returncode, 0, proc.stderr)
        entries = json.loads(proc.stdout)
        exact = [e for e in entries if e.get("full_name") == "Shovel" or e.get("name") == "Shovel"]
        self.assertTrue(exact, "Shovel sınıfı Assembly-CSharp.dll içinde bulunamadı")
        methods: set[str] = set()
        for entry in exact:
            methods |= {m["name"] for m in entry["methods"]}
        self.assertIn("ChannelItem", methods)
        self.assertIn("ResetShovel", methods)

    def test_no_os_dynamic_font_and_no_linq_in_mod_sources(self) -> None:
        cs_files = sorted(
            p for p in (PROJECT_ROOT / "mods").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        self.assertTrue(cs_files)
        for path in cs_files:
            code = _strip_cs_comments_preserving_literals(path.read_text(encoding="utf-8"))
            self.assertNotIn(
                "CreateDynamicFontFromOSFont",
                code,
                f"{path}: OS dinamik font çağrısı yasak (Linux/Windows font paritesi)",
            )
            self.assertNotRegex(
                code,
                r"\busing\s+System\.Linq\s*;",
                f"{path}: Sıcak yol performansı için using System.Linq yasak",
            )

    def test_coop_relay_patches_have_host_rpcexclude_for_three_plus_players(self) -> None:
        for rel in (
            "mods/BarrelLootBoost/Patches/ProgressionCachePatches.cs",
            "mods/CrewStatusHud/Patches/CrewLifecyclePatches.cs",
            "mods/HarvestEverything/Patches/HarvestToolAndWorldPatches.cs",
            "mods/SeaChart/Patches/SeaChartPatches.cs",
        ):
            code = _strip_cs_comments_preserving_literals((PROJECT_ROOT / rel).read_text(encoding="utf-8"))
            self.assertIn("RPCExclude(", code, f"{rel}: 3+ oyuncu co-op Host RPCExclude rölesi eksik")


class TestV350Contracts(unittest.TestCase):
    """v3.5.0: SeaChart WorldGuid/3D-su/hız senkronu, CrewStatusHud sahte BAYGIN/boyut/opaklık ve kurucu tipografi sözleşmeleri."""

    def test_seachart_v130_worldguid_water_layers_kinematics_and_toggles_contract(self) -> None:
        for rel in (
            "mods/SeaChart/Core/WorldKeyResolver.cs",
            "mods/SeaChart/Core/SeaChartTelemetryKinematics.cs",
            "mods/SeaChart/Core/RaftElevationGridMath.cs",
        ):
            self.assertTrue((PROJECT_ROOT / rel).is_file(), f"Eksik SeaChart v1.3.0 çekirdek dosyası: {rel}")

        relief_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "Semi3DReliefRenderer.cs").read_text(encoding="utf-8")
        )
        for layer_name in ("BakedBlocks", "Tree", "Debris", "RaycastInteractable", "LocalPlayer", "AzureSkydome"):
            self.assertIn(f'"{layer_name}"', relief_src, f"Semi3DReliefRenderer katman referansı eksik: {layer_name}")
        self.assertIn("_waterSurfaceGo.SetActive(false)", relief_src)
        self.assertIn("QualitySettings.lodBias", relief_src)
        self.assertIn("TryRaycastViewportToWorld", relief_src)

        patches_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Patches" / "SeaChartPatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn('"SaveWorld"', patches_src)
        self.assertIn("RestoreWorld", patches_src)
        self.assertIn("StateRequest", patches_src)
        self.assertIn("TelemetrySync", patches_src)

        cfg_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Configuration" / "SeaChartConfig.cs").read_text(encoding="utf-8")
        )
        for toggle in (
            "EnableSemi3DRelief",
            "EnableWaterRender",
            "EnableDetailModels",
            "EnableOceanGridAndFov",
            "EnableWindAndDriftArrows",
            "EnableTelemetryPill",
        ):
            self.assertIn(toggle, cfg_src, f"SeaChartConfig eksik özellik anahtarı: {toggle}")

        bridge_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "CrewEmergencyBridge.cs").read_text(encoding="utf-8")
        )
        self.assertNotIn("vanillaDead || vanillaHp <= 0f", bridge_src)

    def test_crewhud_v110_and_compass_v114_false_downed_and_ergonomics_contract(self) -> None:
        registry_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Runtime" / "CrewTrackerRegistry.cs").read_text(encoding="utf-8")
        )
        refresh_body = _extract_cs_method_body(registry_src, r"void\s+RefreshMemberTelemetry\s*\(")
        self.assertIsNotNone(refresh_body, "RefreshMemberTelemetry bulunamadı")
        self.assertNotIn("Stats.IsDead", refresh_body or "", "Uzak oyuncuda Stats.IsDead kontrolü yasak (sahte BAYGIN hatası)")

        interp_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Core" / "CrewInterpolatedState.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ObserveVanillaImmediateSignals", interp_src)
        eval_body = _extract_cs_method_body(interp_src, r"void\s+EvaluateSummary\s*\(")
        self.assertIsNotNone(eval_body)
        self.assertNotIn("Hp <= 0.0005f", eval_body or "", "EvaluateSummary tek başına HP<=0 üzerinden sahte baygınlık üretmemeli")

        patches_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Patches" / "CrewLifecyclePatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn("OnRespawnComplete", patches_src)

        metrics_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Core" / "CrewWidgetMetrics.cs").read_text(encoding="utf-8")
        )
        self.assertIn("110f", metrics_src)
        self.assertIn("12.8f", metrics_src)

        compass_bridge = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "PlayerCompass" / "Runtime" / "CrewEmergencyBridge.cs").read_text(encoding="utf-8")
        )
        self.assertNotIn("vanillaDead || vanillaHp <= 0f", compass_bridge)

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_v350_new_binary_targets_exist_in_raft(self) -> None:
        for type_name, member_name in (
            ("SaveAndLoad", "WorldGuid"),
            ("SaveAndLoad", "SaveWorld"),
            ("RGD_World", "RestoreWorld"),
            ("Raft", "networkVelocity"),
            ("Raft", "networkPosition"),
            ("Raft", "body"),
            ("Player", "OnRespawnComplete"),
        ):
            proc = run_script("inspect-raft.py", "show", type_name, "--json")
            self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
            entries = json.loads(proc.stdout)
            exact = [e for e in entries if e.get("full_name") == type_name or e.get("name") == type_name]
            self.assertTrue(exact, f"{type_name} bulunamadı")
            names: set[str] = set()
            for entry in exact:
                names |= {f["name"] for f in entry["fields"]} | {m["name"] for m in entry["methods"]}
            self.assertIn(member_name, names, f"{type_name}.{member_name} Assembly-CSharp.dll içinde yok")


class TestV360LocalizationConsistencyAndPerfContracts(unittest.TestCase):
    """v3.6.0: Özlü Türkçe çeviriler, 9 mod terminoloji birliği ve sıcak yol / GC performans sözleşmeleri."""

    def test_player_compass_and_sea_chart_landmark_names_match(self) -> None:
        compass_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "PlayerCompass" / "Core" / "CompassStringTable.cs").read_text(encoding="utf-8")
        )
        seachart_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "SeaChartHudAndModalController.cs").read_text(encoding="utf-8")
        )
        for label in ("Enkaz Sal", "Sahipsiz Tekne", "Balboa Adası", "Karavan Kasabası", "Varuna Noktası"):
            self.assertIn(f'"{label}"', compass_src, f"PlayerCompass eksik landmark: {label}")
            self.assertIn(f'"{label}"', seachart_src, f"SeaChart eksik landmark: {label}")
        for forbidden in ("Terk Sal", "Karavan Adası"):
            self.assertNotIn(forbidden, compass_src, f"PlayerCompass eski terim kalıntısı: {forbidden}")
            self.assertNotIn(forbidden, seachart_src, f"SeaChart eski terim kalıntısı: {forbidden}")

    def test_mob_health_bar_matches_turkish_localization_creature_names(self) -> None:
        catalog_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "MobHealthBar" / "Core" / "CreatureCatalog.cs").read_text(encoding="utf-8")
        )
        for name in ("Çığlıkçı", "Beyaz Çığlıkçı", "Balon Balığı", "Deney Sıçanı"):
            self.assertIn(f'"{name}"', catalog_src, f"MobHealthBar eksik yaratık adı: {name}")

    def test_navigation_sea_chart_and_barrel_loot_boost_terminology_alignment(self) -> None:
        tr_core = PROJECT_ROOT / "mods" / "TurkishLocalization" / "Core"
        tr_dict = _extract_cs_translation_entries(
            [tr_core / "TranslationCatalog.cs", *sorted((tr_core / "TranslationDictionary").glob("*.cs"))]
        )
        self.assertEqual(tr_dict.get("Crafting/Navigation"), "Seyir")
        self.assertTrue(
            tr_dict.get("Item/SeaChart_Parchment", "").startswith("Deniz Haritası@"),
            f"Item/SeaChart_Parchment 'Deniz Haritası@' ile başlamalı: {tr_dict.get('Item/SeaChart_Parchment')}",
        )

        # Paddle vs Shovel ayrımı
        paddle_name = tr_dict.get("Item/Paddle", "").split("@", 1)[0]
        shovel_name = tr_dict.get("Item/Shovel", "").split("@", 1)[0]
        self.assertEqual(paddle_name, "Sal küreği")
        self.assertEqual(shovel_name, "Kürek")
        self.assertNotEqual(paddle_name, shovel_name)

        # SeaChart "Seyir" & "Deniz Haritası" kullanmalı, "Navigasyon" içermemeli
        seachart_files = sorted(
            p for p in (PROJECT_ROOT / "mods" / "SeaChart").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        seachart_combined = "\n".join(
            _strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in seachart_files
        )
        self.assertIn("Seyir", seachart_combined)
        self.assertIn("Deniz Haritası", seachart_combined)
        self.assertNotIn("Navigasyon", seachart_combined)

        # BarrelLootBoost: (Smelter)/(Receiver)/(Recycler) kalıntısı sıfır ve "Evre 2: Seyir ve Bakır"
        barrel_files = sorted(
            p for p in (PROJECT_ROOT / "mods" / "BarrelLootBoost").glob("**/*.cs")
            if "/obj/" not in p.as_posix() and "/bin/" not in p.as_posix()
        )
        barrel_combined = "\n".join(
            _strip_cs_comments_preserving_literals(p.read_text(encoding="utf-8")) for p in barrel_files
        )
        for leftover in ("(Smelter)", "(Receiver)", "(Recycler)"):
            self.assertNotIn(leftover, barrel_combined, f"BarrelLootBoost içinde İngilizce kalıntı: {leftover}")
        self.assertIn("Evre 2: Seyir ve Bakır", barrel_combined)

    def test_barrel_loot_boost_and_raft_qol_attack_alert_strings_are_identical(self) -> None:
        barrel_proto = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "GlobalSyncProtocol.cs").read_text(encoding="utf-8")
        )
        barrel_notifier = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Runtime" / "LootFeedbackNotifier.cs").read_text(encoding="utf-8")
        )
        qol_defense = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Patches" / "ArmoredBlockDefensePatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn('categoryTag: "SAL SAVUNMASI"', barrel_notifier)
        self.assertIn('categoryTag: "SAL SAVUNMASI"', qol_defense)
        for shared_chat in (
            '"<color=#E6A85C>[Sal Savunması]</color> Zırhlı temele saldırı! ({armorTag} • Can: %{hpPct})"',
            '"<color=#E07A68>[Sal Savunması]</color> Köpekbalığı sal temelini ısırıyor! (Can: %{hpPct})"',
        ):
            self.assertIn(shared_chat, barrel_proto)
            self.assertIn(shared_chat, qol_defense)

    def test_turkish_localization_v120_perf_contracts(self) -> None:
        i2_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "I2IntegrationManager.cs").read_text(
                encoding="utf-8"
            )
        )
        self.assertIn("ReferenceEquals", i2_src)
        self.assertIn("_cachedRawLanguageRef", i2_src)
        self.assertNotIn("LocalizationManager.CurrentLanguage", i2_src)

        casing_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Core" / "TurkishTextCasing.cs").read_text(encoding="utf-8")
        )
        for fast_guard in (
            "NeedsUpperTransform",
            "NeedsLowerTransform",
            "NeedsUpperFirstTransform",
            "NeedsTitleTransform",
        ):
            self.assertIn(fast_guard, casing_src, f"TurkishTextCasing 0-alloc fast-path eksik: {fast_guard}")

        font_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "TurkishLocalization" / "Runtime" / "FontFallbackManager.cs").read_text(
                encoding="utf-8"
            )
        )
        self.assertIn("SwappedLegacyTextsById.TryGetValue", font_src)
        self.assertIn("PreservedCounterTextIds", font_src)
        self.assertIn("MaxTrackedLegacyTexts", font_src)


class TestV370SortButtonAndDynamicSemi3DContracts(unittest.TestCase):
    """v3.7.0: RaftQoL Envanter Sırala alt-nesne raycast koruması ve SeaChart Stratejik varsayılan + Dinamik Yarı-3D otopilot sözleşmeleri."""

    def test_raft_qol_sort_button_hierarchy_policy_exists_and_is_used(self) -> None:
        policy_path = PROJECT_ROOT / "mods" / "RaftQoL" / "Core" / "SortButtonHierarchyPolicy.cs"
        self.assertTrue(policy_path.is_file(), f"Eksik SortButtonHierarchyPolicy dosyası: {policy_path}")
        policy_src = _strip_cs_comments_preserving_literals(policy_path.read_text(encoding="utf-8"))
        self.assertIn("ShouldEnableGraphicRaycastTarget", policy_src)
        self.assertIn("ShouldStripChildPointerInterceptor", policy_src)

        sorter_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "RaftQoL" / "Runtime" / "PlayerInventorySorterRuntime.cs").read_text(encoding="utf-8")
        )
        self.assertIn("SortButtonHierarchyPolicy.ShouldEnableGraphicRaycastTarget", sorter_src)
        self.assertIn("SortButtonHierarchyPolicy.ShouldStripChildPointerInterceptor", sorter_src)

    def test_seachart_dynamic_semi3d_director_core_contract(self) -> None:
        director_path = PROJECT_ROOT / "mods" / "SeaChart" / "Core" / "Semi3DDynamicDirector.cs"
        self.assertTrue(director_path.is_file(), f"Eksik Semi3DDynamicDirector dosyası: {director_path}")
        director_src = _strip_cs_comments_preserving_literals(director_path.read_text(encoding="utf-8"))
        for symbol in (
            "MinimapDisplayMode",
            "Semi3DContextKind",
            "UnderwaterDive",
            "OpenSeaSailing",
            "RaftDeck",
            "IslandExploration",
            "HighAltitude",
        ):
            self.assertIn(symbol, director_src, f"Semi3DDynamicDirector eksik sembol: {symbol}")

    def test_seachart_config_defaults_to_strategic_minimap_mode(self) -> None:
        cfg_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Configuration" / "SeaChartConfig.cs").read_text(encoding="utf-8")
        )
        self.assertIn('"MinimapDisplayMode"', cfg_src)
        self.assertRegex(
            cfg_src,
            r'"MinimapDisplayMode"\s*,\s*MinimapDisplayMode\.Strategic',
            "SeaChartConfig MinimapDisplayMode varsayılanı MinimapDisplayMode.Strategic olmalıdır.",
        )

    def test_seachart_modal_exposes_minimap_mode_switcher_and_uses_director(self) -> None:
        modal_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "SeaChartHudAndModalController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("BtnMinimapMode", modal_src)
        self.assertIn("MinimapDisplayModeEntry", modal_src)
        self.assertIn("Semi3DDynamicDirector", modal_src)

    def test_seachart_relief_renderer_supports_dynamic_cutaway_and_ambient_restore(self) -> None:
        relief_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "SeaChart" / "Runtime" / "Semi3DReliefRenderer.cs").read_text(encoding="utf-8")
        )
        self.assertIn("waterOpacityOverride", relief_src)
        self.assertIn("dynamicNearClip", relief_src)
        self.assertIn("RenderSettings.ambientLight", relief_src)
        self.assertIn("RenderSettings.ambientMode", relief_src)
        ensure_body = _extract_cs_method_body(relief_src, r"\bvoid\s+EnsureInitialized\s*\(")
        self.assertIsNotNone(ensure_body, "Semi3DReliefRenderer.EnsureInitialized bulunamadı")
        self.assertIn("_camera.nearClipPlane = 1.0f;", ensure_body or "")

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_person_controller_binary_targets_exist_in_raft(self) -> None:
        index = _ManagedBinaryIndex(config.RAFT_MANAGED_DIR)
        found, fields, methods, props = index.resolve_members("PersonController", [])
        self.assertTrue(found, "PersonController Assembly-CSharp.dll içinde bulunamadı")
        self.assertIn("controllerType", fields, "PersonController.controllerType alanı eksik")
        self.assertIn("HasRaftAsParent", props, "PersonController.HasRaftAsParent özelliği eksik")
        self.assertIn("SubmersionState", props, "PersonController.SubmersionState özelliği eksik")
        method_names = {mname for mname, _ in methods}
        self.assertIn("get_HasRaftAsParent", method_names, "PersonController.get_HasRaftAsParent metodu eksik")
        self.assertIn("get_SubmersionState", method_names, "PersonController.get_SubmersionState metodu eksik")


class TestV380DynamicHealthBarsAndNameFixContracts(unittest.TestCase):
    """v3.8.0: TMP Ellipsis 0-glif isim düzeltmesi, bar üstü ortalanmış isim, 21-tür profili ve çapraz-mod HUD uyumu."""

    def test_both_health_hud_widgets_use_safe_centered_name_box_and_extra_padding_false(self) -> None:
        crew_metrics = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Core" / "CrewWidgetMetrics.cs").read_text(encoding="utf-8")
        )
        self.assertIn("NameSafeRectHeight = 28f", crew_metrics)
        self.assertIn("NameAboveBarAnchorY", crew_metrics)

        crew_widget = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Runtime" / "CrewStatusWidget.cs").read_text(encoding="utf-8")
        )
        self.assertIn("TextAlignmentOptions.Bottom", crew_widget)
        self.assertIn("tmp.extraPadding = false;", crew_widget)
        self.assertNotIn("tmp.extraPadding = true;", crew_widget)
        self.assertIn("RebindFont", crew_widget)

        mob_widget = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "MobHealthBar" / "Runtime" / "MobHealthBarWidget.cs").read_text(encoding="utf-8")
        )
        self.assertIn("NameSafeRectHeight = 28f", mob_widget)
        self.assertIn("TextAlignmentOptions.Bottom", mob_widget)
        self.assertIn("tmp.extraPadding = false;", mob_widget)
        self.assertNotIn("tmp.extraPadding = true;", mob_widget)
        self.assertIn("RebindFont", mob_widget)

    def test_both_font_providers_sync_shader_ratios_and_controllers_retry_late_fonts(self) -> None:
        for rel in (
            "mods/CrewStatusHud/Runtime/CrewFontProvider.cs",
            "mods/MobHealthBar/Runtime/MobBarFontProvider.cs",
        ):
            src = _strip_cs_comments_preserving_literals((PROJECT_ROOT / rel).read_text(encoding="utf-8"))
            self.assertIn("ShaderUtilities.UpdateShaderRatios", src, f"{rel}: UpdateShaderRatios eksik")
            self.assertIn("EnsureMaterialSynced", src, f"{rel}: EnsureMaterialSynced eksik")

        for rel in (
            "mods/CrewStatusHud/Runtime/CrewStatusHudController.cs",
            "mods/MobHealthBar/Runtime/MobHealthBarHudController.cs",
        ):
            src = _strip_cs_comments_preserving_literals((PROJECT_ROOT / rel).read_text(encoding="utf-8"))
            self.assertIn("EnsureFontReady", src, f"{rel}: geç font senkronizasyonu eksik")
            self.assertIn("DefaultExecutionOrder", src, f"{rel}: execution order eksik")

    def test_dynamic_health_core_files_and_cross_mod_overlap_bridge_exist(self) -> None:
        self.assertTrue((PROJECT_ROOT / "mods" / "MobHealthBar" / "Core" / "SpeciesProfileCatalog.cs").is_file())
        self.assertTrue((PROJECT_ROOT / "mods" / "CrewStatusHud" / "Core" / "CrewVanillaHealthEstimator.cs").is_file())

        api_src = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "CrewStatusHud" / "Runtime" / "CrewStatusExternalApi.cs").read_text(encoding="utf-8")
        )
        self.assertIn("TryGetActiveScreenBox", api_src)
        self.assertIn("ActiveScreenBoxCount", api_src)

        mob_ctrl = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "MobHealthBar" / "Runtime" / "MobHealthBarHudController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ResolveWithObstacles", mob_ctrl)
        self.assertIn("TryGetActiveScreenBox", mob_ctrl)
        self.assertIn("ResolveDynamicTraits", mob_ctrl)
        self.assertIn("SmoothVerticalAnchor", mob_ctrl)

        mob_reg = _strip_cs_comments_preserving_literals(
            (PROJECT_ROOT / "mods" / "MobHealthBar" / "Runtime" / "MobTrackerRegistry.cs").read_text(encoding="utf-8")
        )
        self.assertIn("PreSeedAndObserveDamage", mob_reg)

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_v380_species_state_machine_and_health_binary_targets_exist_in_raft(self) -> None:
        index = _ManagedBinaryIndex(config.RAFT_MANAGED_DIR)
        expected = [
            ("AI_State_Attack_Block_Shark", "isBitingRaft"),
            ("AI_StateMachine_Shark", "biteRaftState"),
            ("AI_StateMachine_HyenaBoss", "eatState"),
            ("AI_StateMachine_Boss_Varuna", "enemyTarget"),
            ("AI_NetworkBehaviour_Roach", "protectionState"),
            ("AI_StateMachine_PufferFish", "state_explode"),
            ("AI_StateMachine_StoneBird", "dropStoneState"),
            ("AI_StateMachine_Bear", "closestTargetPlayer"),
            ("AI_StateMachine_Boar", "enemyTarget"),
            ("AI_NetworkBehaviour_Domestic", "rareMaterialScript"),
            ("RareMaterial", "randomizer"),
            ("Randomizer", "lastRandomizedIndex"),
            ("Seagull", "currentState"),
            ("PlayerStats", "hasDeathPrevention"),
            ("BuffUpdateResult", "estimatedDamage"),
        ]
        for type_name, member_name in expected:
            found, fields, methods, props = index.resolve_members(type_name, [])
            self.assertTrue(found, f"{type_name} Assembly-CSharp.dll içinde bulunamadı")
            all_members = fields | props | {m for m, _ in methods}
            self.assertIn(member_name, all_members, f"{type_name}.{member_name} bulunamadı")


class TestV390PerspectiveHealthBarsAndVanillaHarvestContracts(unittest.TestCase):
    """v3.9.0: 3B perspektif can barları (MobHealthBar v1.3.0 + CrewStatusHud v1.3.0) ve vanilla HarvestEverything v1.2.0 sözleşmeleri."""

    def test_mob_health_bar_v130_perspective_precision_ruler_and_lod_contract(self) -> None:
        mob_dir = PROJECT_ROOT / "mods" / "MobHealthBar"
        enums_src = _strip_cs_comments_preserving_literals((mob_dir / "Core" / "MobEnums.cs").read_text(encoding="utf-8"))
        self.assertIn("DetailedPrecision", enums_src)
        self.assertIn("Perspective3D", enums_src)
        self.assertIn("enum MobDetailLod", enums_src)
        for lod in ("ClosePrecision", "MidTactical", "FarSilhouette"):
            self.assertIn(lod, enums_src, f"MobDetailLod eksik kademe: {lod}")

        cfg_src = _strip_cs_comments_preserving_literals(
            (mob_dir / "Configuration" / "MobHealthBarConfig.cs").read_text(encoding="utf-8")
        )
        self.assertIn("MobScaleCurveMode.Perspective3D", cfg_src)
        self.assertIn("HpTextFormat.DetailedPrecision", cfg_src)
        self.assertIn("EnableFovCompensation", cfg_src)
        self.assertIn("ShowPrecisionRulerTicks", cfg_src)
        self.assertIn("ShowTacticalTelemetry", cfg_src)

        eval_src = _strip_cs_comments_preserving_literals(
            (mob_dir / "Core" / "MobVisibilityEvaluator.cs").read_text(encoding="utf-8")
        )
        self.assertIn("MobScaleCurveMode.Perspective3D", eval_src)
        self.assertIn("BodyScaleFactor", eval_src)
        self.assertIn("ResolveDetailLod", eval_src)

        species_src = _strip_cs_comments_preserving_literals(
            (mob_dir / "Core" / "SpeciesProfileCatalog.cs").read_text(encoding="utf-8")
        )
        self.assertIn("BodyScaleFactor", species_src)
        self.assertIn("ComputeBlendedHorizontalOffset", species_src)

        ruler_path = mob_dir / "Core" / "MobHpRulerLayout.cs"
        self.assertTrue(ruler_path.is_file(), f"MobHpRulerLayout.cs eksik: {ruler_path}")
        ruler_src = _strip_cs_comments_preserving_literals(ruler_path.read_text(encoding="utf-8"))
        self.assertIn("class MobHpRulerLayout", ruler_src)

        pool_src = _strip_cs_comments_preserving_literals(
            (mob_dir / "Core" / "WidgetSlotPool.cs").read_text(encoding="utf-8")
        )
        self.assertIn("FormatHpTenths", pool_src)
        self.assertIn("HpTextFormat.DetailedPrecision", pool_src)

        ctrl_src = _strip_cs_comments_preserving_literals(
            (mob_dir / "Runtime" / "MobHealthBarHudController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ResolveSmoothedWorldAnchor", ctrl_src)
        self.assertIn("fieldOfView", ctrl_src)

    def test_crew_status_hud_v130_perspective_fov_box_and_detail_lod_contract(self) -> None:
        crew_dir = PROJECT_ROOT / "mods" / "CrewStatusHud"
        enums_src = _strip_cs_comments_preserving_literals((crew_dir / "Core" / "CrewEnums.cs").read_text(encoding="utf-8"))
        self.assertIn("Perspective3D", enums_src)
        self.assertIn("CrewDetailLod", enums_src)
        for lod in ("ClosePrecision", "MidTactical", "FarSilhouette"):
            self.assertIn(lod, enums_src, f"CrewDetailLod eksik kademe: {lod}")

        cfg_src = _strip_cs_comments_preserving_literals(
            (crew_dir / "Configuration" / "CrewStatusHudConfig.cs").read_text(encoding="utf-8")
        )
        self.assertIn("CrewScaleCurveMode.Perspective3D", cfg_src)
        self.assertIn("EnableFovCompensation", cfg_src)
        self.assertIn("ShowNumericHpOnCloseOrAim", cfg_src)

        metrics_src = _strip_cs_comments_preserving_literals(
            (crew_dir / "Core" / "CrewWidgetMetrics.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ComputeScaledScreenBox", metrics_src)

        pool_src = _strip_cs_comments_preserving_literals(
            (crew_dir / "Core" / "CrewWidgetSlotPool.cs").read_text(encoding="utf-8")
        )
        self.assertIn("CrewNumericReadoutFormatter", pool_src)

        widget_src = _strip_cs_comments_preserving_literals(
            (crew_dir / "Runtime" / "CrewStatusWidget.cs").read_text(encoding="utf-8")
        )
        self.assertIn("HpTick25", widget_src)
        self.assertIn("HpTick50", widget_src)
        self.assertIn("HpTick75", widget_src)
        self.assertIn("_hpReadoutText", widget_src)
        self.assertIn("_distanceReadoutText", widget_src)

        ctrl_src = _strip_cs_comments_preserving_literals(
            (crew_dir / "Runtime" / "CrewStatusHudController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("CrewWidgetMetrics.ComputeScaledScreenBox", ctrl_src)
        self.assertIn("fieldOfView", ctrl_src)

    def test_harvest_everything_v120_coverage_tools_tiers_hud_and_sync_contract(self) -> None:
        harv_dir = PROJECT_ROOT / "mods" / "HarvestEverything"
        models_src = _strip_cs_comments_preserving_literals(
            (harv_dir / "Core" / "HarvestModels.cs").read_text(encoding="utf-8")
        )
        for mat in ("Fabric", "ClayAndCeramic", "TechScrap"):
            self.assertIn(mat, models_src, f"HarvestMaterialKind eksik tür: {mat}")
        self.assertIn("enum HarvestPropArchetype", models_src)
        archetype_matches = re.findall(r"^\s*[A-Z][A-Za-z0-9_]+\s*=\s*\d+\s*,?", models_src, flags=re.M)
        self.assertGreaterEqual(len(archetype_matches), 27, "En az 27 yerelleştirilmiş arketip/tür tanımlı olmalıdır")
        self.assertIn("GetYieldPreview", models_src)

        cfg_src = _strip_cs_comments_preserving_literals(
            (harv_dir / "Configuration" / "HarvestEverythingConfig.cs").read_text(encoding="utf-8")
        )
        self.assertIn("EnableSmartLandmarkPropFallback", cfg_src)
        self.assertIn("AllowHookCloseScrapeAboveWater", cfg_src)
        self.assertIn("EnableToolTierScaling", cfg_src)
        self.assertIn("ShowYieldPreviewOnHud", cfg_src)
        self.assertRegex(
            cfg_src,
            r'"SyncPropBreakInMultiplayer"\s*,\s*true',
            "HarvestEverything v1.2.0 SyncPropBreakInMultiplayer varsayılanı true olmalıdır.",
        )

        patches_src = _strip_cs_comments_preserving_literals(
            (harv_dir / "Patches" / "HarvestToolAndWorldPatches.cs").read_text(encoding="utf-8")
        )
        self.assertIn("ResourceCollector_Shear", patches_src)
        self.assertIn("CachedAllowHookCloseScrapeAboveWater", patches_src)

        hud_src = _strip_cs_comments_preserving_literals(
            (harv_dir / "Runtime" / "HarvestHudController.cs").read_text(encoding="utf-8")
        )
        self.assertIn("UpdateSegmentDividers", hud_src)
        self.assertIn("_yieldPreviewObject", hud_src)

        granter_src = _strip_cs_comments_preserving_literals(
            (harv_dir / "Runtime" / "SafeHarvestGranter.cs").read_text(encoding="utf-8")
        )
        self.assertIn("inventory.DropItem", granter_src)
        self.assertIn("Helper.DropItem", granter_src)

    @unittest.skipUnless(HAS_RAFT_INSTALL, "Yerel Steam Raft kurulumu bulunamadı (CI ortamı).")
    def test_v390_harvest_binary_targets_exist_in_raft(self) -> None:
        index = _ManagedBinaryIndex(config.RAFT_MANAGED_DIR)
        expected = [
            ("ResourceCollector_Shear", "er_shearUse"),
            ("ResourceCollector_Shear", "Animation_Shear"),
            ("ResourceCollector_Shear", "OnToolDeSelect"),
            ("Hook", "eventEmitter_gather"),
            ("Throwable", "er_Impact"),
            ("ParticleManager", "PlaySystem"),
            ("PlayerInventory", "DropItem"),
            ("Helper", "DropItem"),
        ]
        for type_name, member_name in expected:
            found, fields, methods, props = index.resolve_members(type_name, [])
            self.assertTrue(found, f"{type_name} Assembly-CSharp.dll içinde bulunamadı")
            all_members = fields | props | {m for m, _ in methods}
            self.assertIn(member_name, all_members, f"{type_name}.{member_name} bulunamadı")


if __name__ == "__main__":
    unittest.main()
