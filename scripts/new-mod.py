#!/usr/bin/env python3
"""templates/mod-skeleton üzerinden yeni BepInEx 5 mod iskeleti üretir."""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

from config import MODS_DIR, TEMPLATES_DIR

VALID_IDENT = re.compile(r"^[A-Za-z][A-Za-z0-9_]*$")


def slugify(name: str) -> str:
    s = re.sub(r"([a-z0-9])([A-Z])", r"\1-\2", name)
    s = re.sub(r"[^a-zA-Z0-9]+", "-", s).strip("-").lower()
    return s or "mod"


def render_template(content: str, mapping: dict[str, str]) -> str:
    for key, value in mapping.items():
        content = content.replace(f"{{{{{key}}}}}", value)
    return content


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Yeni BepInEx 5 + HarmonyX Raft mod iskeleti oluşturur.")
    parser.add_argument("name", help="Mod adı (geçerli C# tanımlayıcısı, ör. BarrelLootBoost).")
    parser.add_argument("--description", default="Raft Simplified modülü.", help="Kısa mod açıklaması.")
    parser.add_argument("--version", default="0.1.0", help="Başlangıç sürümü (SemVer).")
    parser.add_argument("--id", dest="mod_id", default=None, help="BepInEx Plugin GUID (varsayılan: com.mo4tal.raft.<slug>).")
    parser.add_argument("--output-dir", type=Path, default=MODS_DIR, help="Modların yazılacağı üst dizin.")
    parser.add_argument("--dry-run", action="store_true", help="Dosya yazmadan planlanan çıktıyı göster.")
    args = parser.parse_args(argv)

    if not VALID_IDENT.match(args.name):
        print(
            f"Geçersiz mod adı: '{args.name}'. Harfle başlamalı ve yalnız harf/rakam/alt çizgi içermelidir.",
            file=sys.stderr,
        )
        return 2

    mod_id = args.mod_id or f"com.mo4tal.raft.{slugify(args.name)}"
    target_dir = args.output_dir / args.name

    if target_dir.exists():
        print(f"Hedef klasör zaten mevcut: {target_dir}", file=sys.stderr)
        return 1

    mapping = {
        "MOD_NAME": args.name,
        "MOD_ID": mod_id,
        "MOD_VERSION": args.version,
        "MOD_DESCRIPTION": args.description,
    }

    plan = [
        (TEMPLATES_DIR / "Mod.csproj.tmpl", target_dir / f"{args.name}.csproj"),
        (TEMPLATES_DIR / "Plugin.cs.tmpl", target_dir / "Plugin.cs"),
        (TEMPLATES_DIR / "README.md.tmpl", target_dir / "README.md"),
    ]

    if args.dry_run:
        print(f"[DRY-RUN] Oluşturulacak mod: {args.name} ({mod_id})")
        for _src, dst in plan:
            print(f"  + {dst}")
        return 0

    target_dir.mkdir(parents=True, exist_ok=False)
    for src, dst in plan:
        rendered = render_template(src.read_text(encoding="utf-8"), mapping)
        dst.write_text(rendered, encoding="utf-8")

    print(f"Mod iskeleti oluşturuldu: {target_dir}")
    print(f"  GUID: {mod_id}")
    print(f"  Derleme: dotnet build \"{target_dir / f'{args.name}.csproj'}\" -c Release")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
