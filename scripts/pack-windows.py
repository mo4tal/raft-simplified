#!/usr/bin/env python3
"""Windows ve Linux (Steam Proton) için kuruluma hazır Raft Simplified ZIP paketi üretir."""

from __future__ import annotations

import argparse
import hashlib
import sys
import zipfile
from datetime import datetime
from pathlib import Path

from config import DIST_DIR, MODS_DIR, PROJECT_ROOT, STEAM_LAUNCH_OPTIONS

SCRIPTS_DIR = PROJECT_ROOT / "scripts"

# Varsayılan oyun içi kısayollar (BepInEx/config/com.mo4tal.raft.*.cfg içinden değiştirilebilir).
# tests/test_platform.py bu tabloyu mods/*/Configuration/*.cs içindeki gerçek varsayılanlarla karşılaştırır.
DEFAULT_HOTKEYS: tuple[tuple[str, str, str], ...] = (
    ("Insert", "TurkishLocalization", "Türkçe <-> önceki dil anlık geçişi"),
    ("F6", "MobHealthBar", "Yaratık can barlarını aç/kapat"),
    ("F7", "PlayerCompass", "Üst HUD pusulasını aç/kapat"),
    ("F8", "BarrelLootBoost", "Varil rehberi / ilerleme panelini aç/kapat"),
    ("F9", "HarvestEverything", "Çevre hasadı kipini aç/kapat"),
    ("F10", "SeaChart", "HUD yarı-3D minimap menzil/gizle geçişi"),
    ("F11", "CrewStatusHud", "Co-op oyuncu baş üstü durum barlarını aç/kapat"),
    ("M", "SeaChart", "Tam ekran Parşömen Deniz Haritasını aç/kapat"),
)


def render_hotkey_table() -> str:
    width = max(len(key) for key, _, _ in DEFAULT_HOTKEYS)
    return "\n".join(f"  {key.ljust(width)}  {mod}: {desc}" for key, mod, desc in DEFAULT_HOTKEYS)


def render_mod_list(dlls: list[Path]) -> str:
    return "\n".join(f"  - {dll.name}" for dll in dlls)

WINDOWS_README_TEMPLATE = """Raft Simplified — Windows Kurulum Rehberi
=========================================
Paket Türü:     {package_kind}
Sürüm:          {version_label}
Üretim Zamanı:  {generated_at}
Yapılandırma:   {config_note}
Mod DLL'leri ({mod_count}):
{mod_list}

KISAYOL TUŞLARI (varsayılan)
----------------------------
{hotkeys}
(RaftQoL ve StackSizeBoost kısayol gerektirmez; envanter Sırala butonu ve 2.5x yığın limiti otomatik eklenir.)

YÖNTEM 1 — TEK TIK OTOMATİK KURULUM (ÖNERİLEN)
----------------------------------------------
1. Bu ZIP dosyasını bir klasöre çıkarın (örneğin Masaüstü\\RaftSimplified).
   (Windows'ta sağ tık -> "Tümünü Ayıkla...")
2. Çıkan klasördeki `KUR-WINDOWS.bat` dosyasına çift tıklayın.
   - Windows Defender SmartScreen uyarı verirse: "Ek bilgi" -> "Yine de çalıştır".
   - Kurucu Steam/Raft klasörünü (tüm mevcut diskler dahil) otomatik bulur, kayıt yedeğinizi
     Belgeler\\RaftSimplified-Backups altına alır ve kurulumu doğrular.
3. Windows'ta Steam Başlatma Seçeneği (Launch Options) eklemenize GEREK YOKTUR.
4. Steam'den Raft'ı normal şekilde başlatın.

YÖNTEM 2 — MANUEL KURULUM (Script kullanmadan)
----------------------------------------------
1. Kayıt yedeği alın (Win + R):
   %USERPROFILE%\\AppData\\LocalLow\\Redbeet Interactive\\Raft\\User
2. Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at.
3. Bu ZIP içindeki `winhttp.dll` (Full paketse), `doorstop_config.ini` ve `BepInEx`
   klasörünü doğrudan Raft.exe'nin bulunduğu klasöre kopyalayın.
   (Klasör içinde iç içe alt klasör oluşmamasına dikkat edin!)

DOĞRULAMA & AYARLAR
-------------------
- Oyun açıldıktan sonra `Raft\\BepInEx\\LogOutput.log` dosyasında
  yüklü modların ("... yüklendi") satırlarını görmelisiniz.
- Ayarlar ilk açılışta `Raft\\BepInEx\\config\\com.mo4tal.raft.*.cfg` içinde oluşur.
- Multiplayer oynarken tüm oyuncular aynı mod sürümünü ve aynı .cfg oranlarını kullanmalıdır.

KALDIRMA / VANILLA'YA DÖNME
---------------------------
- Hızlı kaldırma: `KALDIR-WINDOWS.bat` dosyasına çift tıklayın (oyun vanilla'ya döner).
- Manuel kaldırma: `BepInEx\\plugins\\RaftSimplified` klasörünü silin.
- Tam kaldırma: `winhttp.dll`, `doorstop_config.ini` ve `BepInEx` klasörünü silin.
"""

LINUX_README_TEMPLATE = """Raft Simplified — Linux / Steam Proton / Steam Deck Kurulum Rehberi
====================================================================
Paket Türü:     {package_kind}
Sürüm:          {version_label}
Üretim Zamanı:  {generated_at}
Yapılandırma:   {config_note}
Mod DLL'leri ({mod_count}):
{mod_list}

KISAYOL TUŞLARI (varsayılan)
----------------------------
{hotkeys}
(Steam Deck: kısayolları Steam Input ile bir tuşa atayabilir veya .cfg içinden değiştirebilirsiniz.)

YÖNTEM 1 — OTOMATİK KURULUM (ÖNERİLEN)
--------------------------------------
1. Bu ZIP'i bir klasöre çıkarın ve o klasörde terminal açın.
2. Şu komutu çalıştırın:
     bash install-linux.sh
   (Native Steam, Flatpak Steam, ikinci diskler ve Steam Deck SD kartı otomatik bulunur;
    Proton kayıt yedeğiniz ~/.local/share/raft-simplified/backups/ altına alınır.)

YÖNTEM 2 — MANUEL KURULUM
-------------------------
1. Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at.
2. ZIP içindeki `winhttp.dll`, `doorstop_config.ini` ve `BepInEx` klasörünü
   doğrudan `Raft.exe` dosyasının yanına kopyalayın.

ZORUNLU SON ADIM (STEAM PROTON BAŞLATMA SEÇENEĞİ)
------------------------------------------------
Steam -> Raft (Sağ Tık) -> Özellikler -> Genel -> Başlatma Seçenekleri alanına
şu satırı BİREBİR yapıştırın:

  {launch_options}

(Bu satır olmadan Proton, winhttp.dll dosyasını yüklemez ve modlar çalışmaz.)

DOĞRULAMA & KALDIRMA
--------------------
- Doğrulama: Oyun açıldıktan sonra `Raft/BepInEx/LogOutput.log` dosyasını kontrol edin.
- Kaldırma (Vanilla): `bash install-linux.sh --uninstall`
- Tam kaldırma:       `bash install-linux.sh --full-uninstall`
"""

BUNDLED_INSTALLERS: tuple[tuple[str, bool], ...] = (
    ("KUR-WINDOWS.bat", False),
    ("KALDIR-WINDOWS.bat", False),
    ("install-windows.ps1", False),
    ("install-linux.sh", True),
)


def render_windows_readme(
    dlls: list[Path],
    configs: list[Path],
    bepinex_zip: Path | None,
    generated_at: str,
    version_label: str,
) -> str:
    package_kind = (
        f"Tam Kurulum (BepInEx 5 [{bepinex_zip.name}] + Modlar)"
        if bepinex_zip is not None
        else "Mod Güncellemesi (Mevcut BepInEx 5 üzerine)"
    )
    config_note = (
        f"{len(configs)} hazır .cfg dahil (BepInEx\\config\\)"
        if configs
        else "İlk açılışta BepInEx\\config\\com.mo4tal.raft.*.cfg otomatik oluşur"
    )
    return WINDOWS_README_TEMPLATE.format(
        package_kind=package_kind,
        version_label=version_label,
        generated_at=generated_at,
        mod_count=len(dlls),
        mod_list=render_mod_list(dlls),
        hotkeys=render_hotkey_table(),
        config_note=config_note,
    )


def render_linux_readme(
    dlls: list[Path],
    configs: list[Path],
    bepinex_zip: Path | None,
    generated_at: str,
    version_label: str,
) -> str:
    package_kind = (
        f"Tam Kurulum (BepInEx 5 [{bepinex_zip.name}] + Modlar)"
        if bepinex_zip is not None
        else "Mod Güncellemesi (Mevcut BepInEx 5 üzerine)"
    )
    config_note = (
        f"{len(configs)} hazır .cfg dahil (BepInEx/config/)"
        if configs
        else "İlk açılışta BepInEx/config/com.mo4tal.raft.*.cfg otomatik oluşur"
    )
    return LINUX_README_TEMPLATE.format(
        package_kind=package_kind,
        version_label=version_label,
        generated_at=generated_at,
        mod_count=len(dlls),
        mod_list=render_mod_list(dlls),
        hotkeys=render_hotkey_table(),
        config_note=config_note,
        launch_options=STEAM_LAUNCH_OPTIONS,
    )


def collect_dlls(source_dir: Path, config: str) -> list[Path]:
    # Hem `mods/<Mod>/bin/<Config>/<Mod>.dll` hem de doğrudan DLL içeren klasörleri destekler.
    # Bağımlılık DLL'leri (ör. 0Harmony.dll) ve obj/ ara çıktıları pakete girmez: yalnızca <Mod>/bin/<Config>/<Mod>.dll.
    built = sorted(source_dir.glob(f"*/bin/{config}/*.dll"))
    if built:
        return [p for p in built if p.stem == p.parent.parent.parent.name]
    direct = sorted(source_dir.glob("*.dll"))
    return direct


def collect_configs(config_dir: Path | None) -> list[Path]:
    if config_dir is None or not config_dir.is_dir():
        return []
    prefixed = sorted(config_dir.glob("com.mo4tal.raft.*.cfg"))
    return prefixed if prefixed else sorted(config_dir.glob("*.cfg"))


def _write_zip_entry(zout: zipfile.ZipFile, arcname: str, src_path: Path, executable: bool = False) -> None:
    data = src_path.read_bytes()
    if executable:
        info = zipfile.ZipInfo.from_file(src_path, arcname)
        info.create_system = 3  # Unix permissions preserved when unzipping on Linux
        info.external_attr = 0o100755 << 16
        info.compress_type = zipfile.ZIP_DEFLATED
        zout.writestr(info, data)
    else:
        zout.writestr(arcname, data)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Windows ve Linux için kuruluma hazır Raft Simplified ZIP paketi üretir."
    )
    parser.add_argument("--source-dir", type=Path, default=MODS_DIR, help="Derlenmiş mod DLL'lerinin aranacağı dizin.")
    parser.add_argument("--config", default="Release", choices=("Release", "Debug"), help="Derleme yapılandırması.")
    parser.add_argument(
        "--bepinex-zip",
        type=Path,
        default=None,
        help="Opsiyonel BepInEx 5 win_x64 zip dosyası (ilk kurulum tam paketi için).",
    )
    parser.add_argument(
        "--config-dir",
        type=Path,
        default=None,
        help="Opsiyonel BepInEx config dizini (*.cfg dosyalarını BepInEx/config/ altına ekler).",
    )
    parser.add_argument("--version", default=None, help="Paket sürüm etiketi (ör. 1.0.0).")
    parser.add_argument("--out", type=Path, default=None, help="Çıktı ZIP dosya yolu.")
    args = parser.parse_args(argv)

    dlls = collect_dlls(args.source_dir, args.config)
    if not dlls:
        print(
            f"Paketlenecek mod DLL'i bulunamadı: {args.source_dir} (config={args.config})",
            file=sys.stderr,
        )
        return 1

    if args.config_dir is not None and not args.config_dir.is_dir():
        print(f"Belirtilen config dizini bulunamadı: {args.config_dir}", file=sys.stderr)
        return 1

    configs = collect_configs(args.config_dir)
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    out_path = args.out or (DIST_DIR / f"RaftSimplified-Windows-{stamp}.zip")
    out_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = out_path.with_suffix(".zip.tmp")

    hashes: list[tuple[str, str]] = []
    generated_at = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    version_label = f"v{args.version.lstrip('v')}" if args.version else stamp

    try:
        with zipfile.ZipFile(tmp_path, "w", compression=zipfile.ZIP_DEFLATED) as zout:
            written_arcnames: set[str] = set()

            if args.bepinex_zip is not None:
                if not args.bepinex_zip.is_file():
                    print(f"BepInEx zip bulunamadı: {args.bepinex_zip}", file=sys.stderr)
                    return 1
                with zipfile.ZipFile(args.bepinex_zip, "r") as zin:
                    for info in zin.infolist():
                        if info.is_dir():
                            continue
                        raw = zin.read(info.filename)
                        zout.writestr(info.filename, raw)
                        hashes.append((hashlib.sha256(raw).hexdigest(), info.filename))
                        written_arcnames.add(info.filename.replace("\\", "/"))

            for dll in dlls:
                arcname = f"BepInEx/plugins/RaftSimplified/{dll.name}"
                raw = dll.read_bytes()
                zout.writestr(arcname, raw)
                hashes.append((hashlib.sha256(raw).hexdigest(), arcname))
                written_arcnames.add(arcname)

            config_entries = list(configs)
            if args.config_dir is not None:
                explicit_bep_cfg = args.config_dir / "BepInEx.cfg"
                if explicit_bep_cfg.is_file() and all(c.name != "BepInEx.cfg" for c in config_entries):
                    config_entries.append(explicit_bep_cfg)

            for cfg in config_entries:
                arcname = f"BepInEx/config/{cfg.name}"
                raw = cfg.read_bytes()
                zout.writestr(arcname, raw)
                hashes.append((hashlib.sha256(raw).hexdigest(), arcname))
                written_arcnames.add(arcname)

            if "BepInEx/config/BepInEx.cfg" not in written_arcnames:
                core_cfg_arcname = "BepInEx/config/BepInEx.cfg"
                core_cfg_raw = b"[Chainloader]\r\nHideManagerGameObject = true\r\n"
                zout.writestr(core_cfg_arcname, core_cfg_raw)
                hashes.append((hashlib.sha256(core_cfg_raw).hexdigest(), core_cfg_arcname))
                written_arcnames.add(core_cfg_arcname)

            for script_name, is_exec in BUNDLED_INSTALLERS:
                src_script = SCRIPTS_DIR / script_name
                if src_script.is_file():
                    raw = src_script.read_bytes()
                    _write_zip_entry(zout, script_name, src_script, executable=is_exec)
                    hashes.append((hashlib.sha256(raw).hexdigest(), script_name))

            win_readme = render_windows_readme(
                dlls, configs, args.bepinex_zip, generated_at, version_label
            ).encode("utf-8")
            zout.writestr("KURULUM-WINDOWS.txt", win_readme)
            hashes.append((hashlib.sha256(win_readme).hexdigest(), "KURULUM-WINDOWS.txt"))

            linux_readme = render_linux_readme(
                dlls, configs, args.bepinex_zip, generated_at, version_label
            ).encode("utf-8")
            zout.writestr("KURULUM-LINUX.txt", linux_readme)
            hashes.append((hashlib.sha256(linux_readme).hexdigest(), "KURULUM-LINUX.txt"))

            sums_text = "".join(f"{digest}  {name}\n" for digest, name in sorted(hashes, key=lambda x: x[1]))
            zout.writestr("SHA256SUMS.txt", sums_text.encode("utf-8"))

        tmp_path.replace(out_path)
    except Exception:
        if tmp_path.exists():
            tmp_path.unlink()
        raise
    print(f"Paket oluşturuldu: {out_path}")
    print(
        f"  İçerik: {len(dlls)} mod DLL + {len(configs)} config + "
        "KUR-WINDOWS.bat / install-linux.sh + KURULUM-*.txt + SHA256SUMS.txt"
    )
    if args.bepinex_zip:
        print(f"  BepInEx 5 dahil edildi: {args.bepinex_zip.name}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
