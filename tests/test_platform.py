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
        self.assertIn("RaftQoL", names)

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

    def test_in_game_ui_and_chat_files_contain_no_unfiltered_turkish_box_glyphs(self) -> None:
        # Oyun içi UI ve sohbet katmanındaki metin sabitlerinde kutu (□) oluşturan Türkçe özel harf bulunmamalı.
        ui_and_feedback_files = [
            PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "ProgressionEvaluator.cs",
            PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "LoreCatalog.cs",
            PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Core" / "GlobalSyncProtocol.cs",
            PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Runtime" / "BarrelStatusUiController.cs",
            PROJECT_ROOT / "mods" / "BarrelLootBoost" / "Runtime" / "LootFeedbackNotifier.cs",
            PROJECT_ROOT / "mods" / "StackSizeBoost" / "Runtime" / "StackSizeApplier.cs",
            PROJECT_ROOT / "mods" / "RaftQoL" / "Patches" / "ArmoredBlockDefensePatches.cs",
            PROJECT_ROOT / "mods" / "RaftQoL" / "Runtime" / "PlayerInventorySorterRuntime.cs",
        ]
        box_chars = set("çÇğĞıİöÖşŞüÜ")
        string_literal_re = re.compile(r'\$?"(?:\\.|[^"\\])*"')

        for cs_path in ui_and_feedback_files:
            self.assertTrue(cs_path.is_file(), f"UI/Sohbet C# dosyası bulunamadı: {cs_path}")
            for lineno, raw_line in enumerate(cs_path.read_text(encoding="utf-8").splitlines(), 1):
                stripped = raw_line.lstrip()
                if stripped.startswith("//") or "Log." in stripped:
                    continue
                for lit in string_literal_re.findall(raw_line):
                    bad = sorted(ch for ch in set(lit) if ch in box_chars)
                    self.assertEqual(
                        bad,
                        [],
                        f"{cs_path.name}:{lineno} oyun içi metinde kutu karakter riski ({bad}): {lit}",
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
        ]
        members_cache: dict[str, set[str]] = {}
        for type_name, member_name in expected_targets:
            if type_name not in members_cache:
                proc = run_script("inspect-raft.py", "show", type_name, "--json")
                self.assertEqual(proc.returncode, 0, f"{type_name}: {proc.stderr}")
                entries = json.loads(proc.stdout)
                exact = [e for e in entries if e["full_name"] == type_name or e["name"] == type_name]
                self.assertTrue(exact, f"{type_name} tam eşleşmesi bulunamadı")
                names: set[str] = set()
                for entry in exact:
                    names |= {f["name"] for f in entry["fields"]} | {m["name"] for m in entry["methods"]}
                members_cache[type_name] = names
            self.assertIn(member_name, members_cache[type_name], f"{type_name}.{member_name} Assembly-CSharp.dll içinde yok")


if __name__ == "__main__":
    unittest.main()
