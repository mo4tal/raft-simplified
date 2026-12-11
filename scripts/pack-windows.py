#!/usr/bin/env python3
"""Windows kullanan arkadaş için tek tıkla kurulabilir Raft Simplified ZIP paketi üretir."""

from __future__ import annotations

import argparse
import hashlib
import sys
import zipfile
from datetime import datetime
from pathlib import Path

from config import DIST_DIR, MODS_DIR

WINDOWS_README_TEMPLATE = """Raft Simplified — Windows Kurulum Rehberi
=========================================
Paket Türü:     {package_kind}
Üretim Zamanı:  {generated_at}
Mod DLL'leri:   {mod_list}
Yapılandırma:   {config_note}

1. ÖNCE KAYIT YEDEĞİ ALIN (Önerilir)
   Win + R tuşlarına basın, şunu yazıp Enter'a basın:
   %USERPROFILE%\\AppData\\LocalLow\\Redbeet Interactive\\Raft\\User
   Bu klasörün bir kopyasını güvenli bir yere alın.

2. KURULUM
   - Steam kütüphanesinde Raft'a sağ tıklayın -> Yönet -> Yerel dosyalara göz at.
   - Açılan Raft klasörüne (Raft.exe dosyasının bulunduğu klasör) bu ZIP içindeki
     tüm dosya ve klasörleri doğrudan çıkarın.
   - Windows'ta Steam başlatma seçeneği (Launch Options) eklemenize GEREK YOKTUR.

3. KONTROL
   - Oyunu normal şekilde Steam'den başlatın.
   - İlk çalıştırmada Raft klasöründe `BepInEx\\LogOutput.log` ve
     `BepInEx\\config\\com.mo4tal.raft.*.cfg` dosyaları otomatik oluşacaktır.
   - Multiplayer oynarken tüm oyuncuların aynı mod sürümüne ve aynı yapılandırmaya
     sahip olması önerilir.

4. KALDIRMA / VANILLA'YA DÖNME
   - Modları geçici kapatmak için `BepInEx\\plugins\\RaftSimplified` klasörünü taşıyın
     veya silin.
   - BepInEx'i tamamen kaldırmak için Raft klasöründen `winhttp.dll`,
     `doorstop_config.ini` ve `BepInEx` klasörünü silin.
"""


def render_windows_readme(
    dlls: list[Path],
    configs: list[Path],
    bepinex_zip: Path | None,
    generated_at: str,
) -> str:
    package_kind = (
        f"Tam Kurulum (BepInEx 5 [{bepinex_zip.name}] + Modlar)"
        if bepinex_zip is not None
        else "Mod Güncellemesi (Mevcut BepInEx 5 üzerine)"
    )
    mod_list = ", ".join(dll.name for dll in dlls)
    config_note = (
        f"{len(configs)} hazır .cfg dahil (BepInEx\\config\\)"
        if configs
        else "İlk açılışta BepInEx\\config\\com.mo4tal.raft.*.cfg otomatik oluşur"
    )
    return WINDOWS_README_TEMPLATE.format(
        package_kind=package_kind,
        generated_at=generated_at,
        mod_list=mod_list,
        config_note=config_note,
    )


def collect_dlls(source_dir: Path, config: str) -> list[Path]:
    # Hem `mods/<Mod>/bin/<Config>/<Mod>.dll` hem de doğrudan DLL içeren klasörleri destekler.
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


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Windows için kuruluma hazır Raft Simplified ZIP paketi üretir.")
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

    try:
        with zipfile.ZipFile(tmp_path, "w", compression=zipfile.ZIP_DEFLATED) as zout:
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

            for dll in dlls:
                arcname = f"BepInEx/plugins/RaftSimplified/{dll.name}"
                raw = dll.read_bytes()
                zout.writestr(arcname, raw)
                hashes.append((hashlib.sha256(raw).hexdigest(), arcname))

            for cfg in configs:
                arcname = f"BepInEx/config/{cfg.name}"
                raw = cfg.read_bytes()
                zout.writestr(arcname, raw)
                hashes.append((hashlib.sha256(raw).hexdigest(), arcname))

            readme_bytes = render_windows_readme(dlls, configs, args.bepinex_zip, generated_at).encode("utf-8")
            zout.writestr("KURULUM-WINDOWS.txt", readme_bytes)
            hashes.append((hashlib.sha256(readme_bytes).hexdigest(), "KURULUM-WINDOWS.txt"))

            sums_text = "".join(f"{digest}  {name}\n" for digest, name in sorted(hashes, key=lambda x: x[1]))
            zout.writestr("SHA256SUMS.txt", sums_text.encode("utf-8"))

        tmp_path.replace(out_path)
    except Exception:
        if tmp_path.exists():
            tmp_path.unlink()
        raise
    print(f"Windows paketi oluşturuldu: {out_path}")
    print(f"  İçerik: {len(dlls)} mod DLL + {len(configs)} config + KURULUM-WINDOWS.txt + SHA256SUMS.txt")
    if args.bepinex_zip:
        print(f"  BepInEx 5 dahil edildi: {args.bepinex_zip.name}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
