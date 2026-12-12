#!/usr/bin/env python3
"""Windows ve Linux (Steam Proton) için kuruluma hazır Raft Simplified ZIP paketi üretir."""

from __future__ import annotations

import argparse
import hashlib
import os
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


def _render_banner_box(title: str, metadata: list[tuple[str, str]], min_width: int = 72) -> str:
    label_w = max(len(label) for label, _ in metadata)
    rows = [f"{label.ljust(label_w)} : {value}" for label, value in metadata]
    inner_w = max(min_width, len(title), *(len(r) for r in rows)) + 2
    rule = "─" * inner_w
    lines = [
        f"┌{rule}┐",
        f"│ {title.ljust(inner_w - 2)} │",
        f"├{rule}┤",
    ]
    for row in rows:
        lines.append(f"│ {row.ljust(inner_w - 2)} │")
    lines.append(f"└{rule}┘")
    return "\n".join(lines)


def _render_command_box(command: str, min_width: int = 64) -> str:
    inner_w = max(min_width, len(command) + 4)
    rule = "─" * inner_w
    return "\n".join(
        [
            f"  ┌{rule}┐",
            f"  │  {command.ljust(inner_w - 4)}  │",
            f"  └{rule}┘",
        ]
    )


def render_hotkey_table() -> str:
    key_w = max(len("Tuş"), *(len(key) for key, _, _ in DEFAULT_HOTKEYS))
    mod_w = max(len("Mod"), *(len(mod) for _, mod, _ in DEFAULT_HOTKEYS))
    header = f"  {'Tuş'.ljust(key_w)}  {'Mod'.ljust(mod_w)}  İşlev"
    divider = f"  {'─' * key_w}  {'─' * mod_w}  {'─' * 44}"
    rows = [f"  {key.ljust(key_w)}  {mod.ljust(mod_w)}  {desc}" for key, mod, desc in DEFAULT_HOTKEYS]
    return "\n".join([header, divider, *rows])


def render_mod_list(dlls: list[Path]) -> str:
    if not dlls:
        return "  (yok)"
    name_w = max(len(dll.name) for dll in dlls)
    lines: list[str] = []
    for dll in dlls:
        size_kb = dll.stat().st_size / 1024.0 if dll.is_file() else 0.0
        lines.append(f"  - {dll.name.ljust(name_w)}   ({size_kb:6.1f} KB)")
    return "\n".join(lines)


WINDOWS_README_TEMPLATE = """{banner}

1. HIZLI KURULUM (ONERILEN)
──────────────────────────────────────────────────────────────────────────
  1) Bu ZIP dosyasını bir klasöre çıkarın (ör. Masaüstü\\RaftSimplified).
     Windows'ta ZIP üzerine sağ tıklayıp "Tümünü Ayıkla..." seçeneğini kullanın.
  2) Çıkarılan klasördeki `KUR-WINDOWS.bat` dosyasına çift tıklayın.
     - Windows Defender SmartScreen uyarı verirse: "Ek bilgi" -> "Yine de çalıştır".
     - Kurucu Steam/Raft klasörünü (tüm mevcut diskler dahil) otomatik bulur,
       kayıt yedeğinizi `Belgeler\\RaftSimplified-Backups` altına alır ve
       BepInEx yaşam döngüsü zırhı dahil tüm dosyaları doğrular.
  3) Windows'ta Steam Başlatma Seçeneği (Launch Options) eklemenize GEREK YOKTUR.
  4) Steam'den Raft'ı normal şekilde başlatın.

2. MANUEL KURULUM
──────────────────────────────────────────────────────────────────────────
  1) Kayıt yedeği alın (Win + R):
       %USERPROFILE%\\AppData\\LocalLow\\Redbeet Interactive\\Raft\\User
  2) Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at.
  3) Bu ZIP içindeki `winhttp.dll` (Full paketse), `doorstop_config.ini` ve
     `BepInEx` klasörünü doğrudan `Raft.exe` dosyasının bulunduğu klasöre kopyalayın.
     (Klasör içinde iç içe fazladan alt klasör oluşmamasına dikkat edin.)

3. PAKET ICERIGI & KISAYOL TABLOSU
──────────────────────────────────────────────────────────────────────────
Mod DLL'leri ({mod_count}):
{mod_list}

Varsayılan Oyun İçi Kısayollar:
{hotkeys}

Not: RaftQoL ve StackSizeBoost kısayol gerektirmez; envanter Sırala butonu
ve 2.5x yığın limiti otomatik olarak etkinleşir.

4. CO-OP MULTIPLAYER NOTLARI
──────────────────────────────────────────────────────────────────────────
  - Aynı dünyada co-op oynayan tüm oyuncuların aynı paket sürümünü
    ({version_label}) ve aynı `.cfg` oyun denge ayarlarını kullanması önerilir.
  - Windows ve Linux / Steam Proton oyuncuları aynı oturumda birlikte oynayabilir.
  - Paket bütünlüğü için `SHA256SUMS.txt` dosyasındaki özet değerleri doğrulayabilirsiniz.

5. DOGRULAMA & AYARLAR
──────────────────────────────────────────────────────────────────────────
  - Kurulum logu  : Raft\\BepInEx\\LogOutput.log
                    (Oyun açıldıktan sonra yüklü mod satırlarını burada görebilirsiniz.)
  - Ayar dosyaları: Raft\\BepInEx\\config\\com.mo4tal.raft.*.cfg
                    (İlk açılış sonrası oluşur; tüm kısayollar ve oranlar buradan düzenlenir.)
  - Yaşam döngüsü : `BepInEx\\config\\BepInEx.cfg` içindeki `HideManagerGameObject = true`
                    ayarı kurucu tarafından otomatik olarak güvence altına alınır.

6. KALDIRMA / VANILLA'YA DONUS
──────────────────────────────────────────────────────────────────────────
  - Hızlı kaldırma (Vanilla): `KALDIR-WINDOWS.bat` dosyasına çift tıklayın.
  - Manuel kaldırma         : `BepInEx\\plugins\\RaftSimplified` klasörünü silin.
  - Tam kaldırma (BepInEx)  : `KUR-WINDOWS.bat -FullUninstall` çalıştırın veya
                              `winhttp.dll`, `doorstop_config.ini` ve `BepInEx` klasörünü silin.
  - Kaldırma sırasında kişisel `.cfg` ayarlarınız ve kayıtlarınız korunur.
"""

LINUX_README_TEMPLATE = """{banner}

1. HIZLI KURULUM (ONERILEN)
──────────────────────────────────────────────────────────────────────────
  1) Bu ZIP dosyasını bir klasöre çıkarın ve o klasörde terminal açın.
  2) Aşağıdaki komutu çalıştırın:
       bash install-linux.sh
     (Native Steam, Flatpak Steam, ikinci diskler ve Steam Deck SD kartı
      otomatik bulunur; Proton kayıt yedeğiniz
      `~/.local/share/raft-simplified/backups/` altına alınır.)
  3) ZORUNLU SON ADIM — Steam Proton Başlatma Seçeneği:
     Steam -> Raft (Sağ Tık) -> Özellikler -> Genel -> Başlatma Seçenekleri
     alanına aşağıdaki satırı BİREBİR yapıştırın:

{launch_box}

     (Bu satır olmadan Proton, `winhttp.dll` dosyasını yüklemez ve modlar çalışmaz.)

2. MANUEL KURULUM
──────────────────────────────────────────────────────────────────────────
  1) Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at.
  2) ZIP içindeki `winhttp.dll` (Full paketse), `doorstop_config.ini` ve
     `BepInEx` klasörünü doğrudan `Raft.exe` dosyasının yanına kopyalayın.
  3) Yukarıdaki Steam Başlatma Seçeneğini (`{launch_options}`) ekleyin.

3. PAKET ICERIGI & KISAYOL TABLOSU
──────────────────────────────────────────────────────────────────────────
Mod DLL'leri ({mod_count}):
{mod_list}

Varsayılan Oyun İçi Kısayollar:
{hotkeys}

Not: Steam Deck kullanıcıları kısayolları Steam Input ile bir tuşa atayabilir
veya `BepInEx/config/com.mo4tal.raft.*.cfg` içinden değiştirebilir.

4. CO-OP MULTIPLAYER NOTLARI
──────────────────────────────────────────────────────────────────────────
  - Aynı dünyada co-op oynayan tüm oyuncuların aynı paket sürümünü
    ({version_label}) ve aynı `.cfg` oranlarını kullanması önerilir.
  - Linux / Steam Proton, Steam Deck ve Windows oyuncuları birlikte oynayabilir.
  - Paket bütünlüğü için `SHA256SUMS.txt` dosyasını `sha256sum -c` ile doğrulayabilirsiniz.

5. DOGRULAMA & AYARLAR
──────────────────────────────────────────────────────────────────────────
  - Kurulum logu  : Raft/BepInEx/LogOutput.log
  - Ayar dosyaları: Raft/BepInEx/config/com.mo4tal.raft.*.cfg
  - Yaşam döngüsü : `BepInEx/config/BepInEx.cfg` içindeki `HideManagerGameObject = true`
                    ayarı kurucu tarafından otomatik olarak güvence altına alınır.

6. KALDIRMA / VANILLA'YA DONUS
──────────────────────────────────────────────────────────────────────────
  - Vanilla'ya dönüş : `bash install-linux.sh --uninstall`
  - Tam kaldırma     : `bash install-linux.sh --full-uninstall`
  - Kaldırma sırasında kişisel `BepInEx/config/*.cfg` dosyalarınız korunur.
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
    banner = _render_banner_box(
        "RAFT SIMPLIFIED  |  Windows Kurulum Rehberi",
        [
            ("Paket Türü", package_kind),
            ("Sürüm", version_label),
            ("Üretim Zamanı", generated_at),
            ("Yapılandırma", config_note),
        ],
    )
    return WINDOWS_README_TEMPLATE.format(
        banner=banner,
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
    banner = _render_banner_box(
        "RAFT SIMPLIFIED  |  Linux / Steam Proton / Steam Deck Rehberi",
        [
            ("Paket Türü", package_kind),
            ("Sürüm", version_label),
            ("Üretim Zamanı", generated_at),
            ("Yapılandırma", config_note),
        ],
    )
    return LINUX_README_TEMPLATE.format(
        banner=banner,
        package_kind=package_kind,
        version_label=version_label,
        generated_at=generated_at,
        mod_count=len(dlls),
        mod_list=render_mod_list(dlls),
        hotkeys=render_hotkey_table(),
        config_note=config_note,
        launch_options=STEAM_LAUNCH_OPTIONS,
        launch_box=_render_command_box(STEAM_LAUNCH_OPTIONS),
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
            f"[HATA] Paketlenecek mod DLL'i bulunamadı: {args.source_dir} (config={args.config})",
            file=sys.stderr,
        )
        return 1

    if args.config_dir is not None and not args.config_dir.is_dir():
        print(f"[HATA] Belirtilen config dizini bulunamadı: {args.config_dir}", file=sys.stderr)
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
                    print(f"[HATA] BepInEx zip bulunamadı: {args.bepinex_zip}", file=sys.stderr)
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

    use_color = sys.stdout.isatty() and not os.environ.get("NO_COLOR")
    c_ok = "\033[32m" if use_color else ""
    c_dim = "\033[2m" if use_color else ""
    c_reset = "\033[0m" if use_color else ""

    zip_kb = out_path.stat().st_size / 1024.0
    print(f"{c_ok}[OK] Paket oluşturuldu: {out_path} ({zip_kb:.1f} KB){c_reset}")
    print(f"  {c_dim}{'Sürüm':<14}:{c_reset} {version_label}")
    print(
        f"  {c_dim}{'İçerik':<14}:{c_reset} {len(dlls)} mod DLL + {len(configs)} config + "
        "KUR-WINDOWS.bat / install-linux.sh + KURULUM-*.txt + SHA256SUMS.txt"
    )
    if args.bepinex_zip:
        print(f"  {c_dim}{'BepInEx 5':<14}:{c_reset} {args.bepinex_zip.name}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
