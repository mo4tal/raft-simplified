#!/usr/bin/env python3
"""Raft Simplified platformu için sıfır yan etkili birim ve bütünlük testleri."""

from __future__ import annotations

import hashlib
import json
import subprocess
import sys
import tempfile
import unittest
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
