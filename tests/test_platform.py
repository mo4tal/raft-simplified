#!/usr/bin/env python3
"""Raft Simplified platformu için sıfır yan etkili birim ve bütünlük testleri."""

from __future__ import annotations

import hashlib
import json
import os
import re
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
        self.assertIn("BarrelLootBoost", names)
        self.assertIn("StackSizeBoost", names)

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


if __name__ == "__main__":
    unittest.main()
