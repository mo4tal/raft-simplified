#!/usr/bin/env python3
"""Raft Assembly-CSharp.dll için saf Python ECMA-335 PE/CLI metadata okuyucu ve ilspycmd köprüsü."""

from __future__ import annotations

import argparse
import json
import re
import struct
import subprocess
import sys
from dataclasses import dataclass
from pathlib import Path

from config import RAFT_MANAGED_DIR, find_ilspycmd


@dataclass(frozen=True)
class FieldInfo:
    name: str
    flags: int

    @property
    def visibility(self) -> str:
        access = self.flags & 0x0007
        return {
            0x0001: "private",
            0x0003: "internal",
            0x0004: "protected",
            0x0005: "protected internal",
            0x0006: "public",
        }.get(access, "private")

    @property
    def is_static(self) -> bool:
        return bool(self.flags & 0x0010)


@dataclass(frozen=True)
class MethodInfo:
    name: str
    flags: int
    rva: int

    @property
    def visibility(self) -> str:
        access = self.flags & 0x0007
        return {
            0x0001: "private",
            0x0003: "internal",
            0x0004: "protected",
            0x0005: "protected internal",
            0x0006: "public",
        }.get(access, "private")

    @property
    def is_static(self) -> bool:
        return bool(self.flags & 0x0010)

    @property
    def is_virtual(self) -> bool:
        return bool(self.flags & 0x0040)


@dataclass(frozen=True)
class TypeInfo:
    namespace: str
    name: str
    flags: int
    fields: list[FieldInfo]
    methods: list[MethodInfo]

    @property
    def full_name(self) -> str:
        return f"{self.namespace}.{self.name}" if self.namespace else self.name

    @property
    def kind(self) -> str:
        if self.flags & 0x00000020:
            return "interface"
        if self.flags & 0x00000080:
            return "abstract class"
        return "class"


class Ecma335Reader:
    """PE/CLI .NET assembly içinden TypeDef, Field ve MethodDef tablolarını okur."""

    def __init__(self, path: Path) -> None:
        self.path = path
        self.data = path.read_bytes()
        self.sections: list[tuple[int, int, int, int]] = []
        self.cli_version = ""
        self.types: list[TypeInfo] = []
        self._parse()

    def _rva_to_offset(self, rva: int) -> int:
        for vaddr, vsize, raw_size, raw_ptr in self.sections:
            span = max(vsize, raw_size)
            if vaddr <= rva < vaddr + span:
                return raw_ptr + (rva - vaddr)
        raise ValueError(f"RVA 0x{rva:x} hiçbir PE bölümüne eşlenemedi.")

    @staticmethod
    def _read_cstr(buf: bytes, offset: int) -> str:
        end = buf.find(b"\x00", offset)
        if end == -1:
            end = len(buf)
        return buf[offset:end].decode("utf-8", errors="replace")

    def _parse(self) -> None:
        data = self.data
        if len(data) < 0x40 or data[:2] != b"MZ":
            raise ValueError("Geçerli PE (MZ) dosyası değil.")

        pe_off = struct.unpack_from("<I", data, 0x3C)[0]
        if data[pe_off : pe_off + 4] != b"PE\x00\x00":
            raise ValueError("PE imzası bulunamadı.")

        num_sections = struct.unpack_from("<H", data, pe_off + 6)[0]
        opt_hdr_size = struct.unpack_from("<H", data, pe_off + 20)[0]
        opt_off = pe_off + 24
        magic = struct.unpack_from("<H", data, opt_off)[0]

        if magic == 0x10B:  # PE32
            dd_off = opt_off + 96
        elif magic == 0x20B:  # PE32+
            dd_off = opt_off + 112
        else:
            raise ValueError(f"Desteklenmeyen PE OptionalHeader magic: 0x{magic:x}")

        # Section headers
        sec_off = opt_off + opt_hdr_size
        for i in range(num_sections):
            off = sec_off + i * 40
            vsize, vaddr, raw_size, raw_ptr = struct.unpack_from("<IIII", data, off + 8)
            self.sections.append((vaddr, vsize, raw_size, raw_ptr))

        # DataDirectory[14] = CLR Runtime Header
        cli_rva, cli_size = struct.unpack_from("<II", data, dd_off + 14 * 8)
        if cli_rva == 0 or cli_size == 0:
            raise ValueError("Dosyada .NET CLI başlığı (DataDirectory[14]) yok.")

        cli_off = self._rva_to_offset(cli_rva)
        meta_rva, meta_size = struct.unpack_from("<II", data, cli_off + 8)
        meta_off = self._rva_to_offset(meta_rva)

        if data[meta_off : meta_off + 4] != b"BSJB":
            raise ValueError("ECMA-335 Metadata Root (BSJB) bulunamadı.")

        ver_len = struct.unpack_from("<I", data, meta_off + 12)[0]
        self.cli_version = data[meta_off + 16 : meta_off + 16 + ver_len].rstrip(b"\x00").decode(
            "utf-8", errors="replace"
        )
        ver_padded = (ver_len + 3) & ~3
        pos = meta_off + 16 + ver_padded
        _flags, num_streams = struct.unpack_from("<HH", data, pos)
        pos += 4

        streams: dict[str, tuple[int, int]] = {}
        for _ in range(num_streams):
            s_off, s_size = struct.unpack_from("<II", data, pos)
            pos += 8
            name_end = data.find(b"\x00", pos)
            s_name = data[pos:name_end].decode("ascii", errors="replace")
            pos = ((name_end + 1) + 3) & ~3
            streams[s_name] = (meta_off + s_off, s_size)

        table_stream_name = "#~" if "#~" in streams else "#-" if "#-" in streams else None
        if table_stream_name is None or "#Strings" not in streams:
            raise ValueError("Gerekli #~/#- veya #Strings akışları bulunamadı.")

        str_off, str_size = streams["#Strings"]
        strings_heap = data[str_off : str_off + str_size]

        tbl_off, _tbl_size = streams[table_stream_name]
        _res0, _maj, _min, heap_sizes, _res1 = struct.unpack_from("<IBBBB", data, tbl_off)
        valid_mask, _sorted_mask = struct.unpack_from("<QQ", data, tbl_off + 8)
        cursor = tbl_off + 24

        row_counts: dict[int, int] = {}
        for tid in range(64):
            if (valid_mask >> tid) & 1:
                row_counts[tid] = struct.unpack_from("<I", data, cursor)[0]
                cursor += 4
            else:
                row_counts[tid] = 0

        str_sz = 4 if (heap_sizes & 0x01) else 2
        guid_sz = 4 if (heap_sizes & 0x02) else 2
        blob_sz = 4 if (heap_sizes & 0x04) else 2

        def idx_sz(tid: int) -> int:
            return 4 if row_counts.get(tid, 0) >= 65536 else 2

        def coded_sz(tables: tuple[int, ...], tag_bits: int) -> int:
            limit = 1 << (16 - tag_bits)
            max_rows = max(row_counts.get(t, 0) for t in tables)
            return 4 if max_rows >= limit else 2

        def read_u(sz: int) -> int:
            nonlocal cursor
            if sz == 2:
                val = struct.unpack_from("<H", data, cursor)[0]
            else:
                val = struct.unpack_from("<I", data, cursor)[0]
            cursor += sz
            return val

        # Table 0x00: Module
        mod_row = 2 + str_sz + 3 * guid_sz
        cursor += row_counts[0x00] * mod_row

        # Table 0x01: TypeRef
        res_scope_sz = coded_sz((0x00, 0x1A, 0x23, 0x01), 2)
        typeref_row = res_scope_sz + str_sz + str_sz
        cursor += row_counts[0x01] * typeref_row

        # Table 0x02: TypeDef
        extends_sz = coded_sz((0x02, 0x01, 0x1B), 2)
        field_idx_sz = idx_sz(0x04)
        method_idx_sz = idx_sz(0x06)
        raw_typedefs: list[tuple[int, str, str, int, int]] = []
        for _ in range(row_counts[0x02]):
            flags = struct.unpack_from("<I", data, cursor)[0]
            cursor += 4
            name_i = read_u(str_sz)
            ns_i = read_u(str_sz)
            _extends = read_u(extends_sz)
            field_list = read_u(field_idx_sz)
            method_list = read_u(method_idx_sz)
            raw_typedefs.append(
                (
                    flags,
                    self._read_cstr(strings_heap, ns_i),
                    self._read_cstr(strings_heap, name_i),
                    field_list,
                    method_list,
                )
            )

        # Table 0x03: FieldPtr (optional in #-)
        cursor += row_counts[0x03] * field_idx_sz

        # Table 0x04: Field
        fields: list[FieldInfo] = []
        for _ in range(row_counts[0x04]):
            flags = struct.unpack_from("<H", data, cursor)[0]
            cursor += 2
            name_i = read_u(str_sz)
            _sig = read_u(blob_sz)
            fields.append(FieldInfo(name=self._read_cstr(strings_heap, name_i), flags=flags))

        # Table 0x05: MethodPtr (optional in #-)
        cursor += row_counts[0x05] * method_idx_sz

        # Table 0x06: MethodDef
        param_idx_sz = idx_sz(0x08)
        methods: list[MethodInfo] = []
        for _ in range(row_counts[0x06]):
            rva, _impl_flags, flags = struct.unpack_from("<IHH", data, cursor)
            cursor += 8
            name_i = read_u(str_sz)
            _sig = read_u(blob_sz)
            _param_list = read_u(param_idx_sz)
            methods.append(MethodInfo(name=self._read_cstr(strings_heap, name_i), flags=flags, rva=rva))

        # Assemble TypeInfo entries
        total_types = len(raw_typedefs)
        total_fields = len(fields)
        total_methods = len(methods)
        for idx, (flags, ns, name, f_start, m_start) in enumerate(raw_typedefs):
            f_end = raw_typedefs[idx + 1][3] if idx + 1 < total_types else total_fields + 1
            m_end = raw_typedefs[idx + 1][4] if idx + 1 < total_types else total_methods + 1
            f_slice = fields[max(0, f_start - 1) : max(0, f_end - 1)]
            m_slice = methods[max(0, m_start - 1) : max(0, m_end - 1)]
            self.types.append(
                TypeInfo(
                    namespace=ns,
                    name=name,
                    flags=flags,
                    fields=f_slice,
                    methods=m_slice,
                )
            )


def resolve_dll(dll_arg: str) -> Path:
    candidate = Path(dll_arg)
    if candidate.is_file():
        return candidate
    managed_candidate = RAFT_MANAGED_DIR / dll_arg
    if managed_candidate.is_file():
        return managed_candidate
    raise FileNotFoundError(
        f"DLL bulunamadı: '{dll_arg}' (aranan konum: {managed_candidate})"
    )


def cmd_types(reader: Ecma335Reader, query: str, limit: int, include_compiler: bool) -> int:
    pattern = re.compile(query, re.IGNORECASE)
    matches = []
    for t in reader.types:
        if not include_compiler and (t.name.startswith("<") or "d__" in t.name):
            continue
        if pattern.search(t.full_name):
            matches.append(t)
    for t in matches[:limit]:
        print(f"{t.full_name}  [{t.kind}, {len(t.fields)} alan, {len(t.methods)} metod]")
    if len(matches) > limit:
        print(f"... toplam {len(matches)} eşleşme (--limit ile artırılabilir)")
    else:
        print(f"Toplam {len(matches)} eşleşme.")
    return 0


def cmd_show(reader: Ecma335Reader, type_name: str, as_json: bool) -> int:
    exact = [t for t in reader.types if t.full_name == type_name or t.name == type_name]
    if not exact:
        ci = [t for t in reader.types if t.full_name.lower() == type_name.lower() or t.name.lower() == type_name.lower()]
        exact = ci
    if not exact:
        print(f"Tip bulunamadı: {type_name}", file=sys.stderr)
        return 1

    if as_json:
        payload = [
            {
                "full_name": t.full_name,
                "kind": t.kind,
                "fields": [{"name": f.name, "visibility": f.visibility, "static": f.is_static} for f in t.fields],
                "methods": [
                    {"name": m.name, "visibility": m.visibility, "static": m.is_static, "virtual": m.is_virtual}
                    for m in t.methods
                ],
            }
            for t in exact
        ]
        print(json.dumps(payload, indent=2, ensure_ascii=False))
        return 0

    for t in exact:
        print(f"=== {t.full_name} ({t.kind}) ===")
        print(f"Alanlar ({len(t.fields)}):")
        for f in t.fields:
            st = " static" if f.is_static else ""
            print(f"  - {f.visibility}{st} {f.name}")
        print(f"Metodlar ({len(t.methods)}):")
        for m in t.methods:
            st = " static" if m.is_static else ""
            vt = " virtual" if m.is_virtual else ""
            print(f"  - {m.visibility}{st}{vt} {m.name}()")
    return 0


def cmd_methods(reader: Ecma335Reader, query: str, limit: int) -> int:
    pattern = re.compile(query, re.IGNORECASE)
    hits: list[tuple[str, MethodInfo]] = []
    for t in reader.types:
        if t.name.startswith("<"):
            continue
        for m in t.methods:
            if pattern.search(m.name):
                hits.append((t.full_name, m))
    for owner, m in hits[:limit]:
        st = " static" if m.is_static else ""
        print(f"{owner}.{m.name}()  [{m.visibility}{st}]")
    if len(hits) > limit:
        print(f"... toplam {len(hits)} eşleşme (--limit ile artırılabilir)")
    else:
        print(f"Toplam {len(hits)} eşleşme.")
    return 0


def cmd_summary(reader: Ecma335Reader, as_json: bool) -> int:
    user_types = [t for t in reader.types if not t.name.startswith("<") and t.name != "<Module>"]
    total_fields = sum(len(t.fields) for t in user_types)
    total_methods = sum(len(t.methods) for t in user_types)
    subsystems = {
        "loot_and_pickup": [
            t.full_name
            for t in user_types
            if re.search(
                r"^(Pickup|RandomDropper|SO_RandomDropper|YieldHandler|ItemCollector|Hook|ItemManager|Item_Base|Inventory|Slot)",
                t.name,
            )
        ],
        "multiplayer_and_network": [
            t.full_name
            for t in user_types
            if re.search(
                r"^(Raft_Network|Semih_Network|Network_Player|Network_Entity|RAPI|NetworkIDManager|Message_)",
                t.name,
            )
        ],
    }
    summary = {
        "dll": str(reader.path),
        "cli_version": reader.cli_version,
        "total_typedefs": len(reader.types),
        "user_types": len(user_types),
        "total_fields": total_fields,
        "total_methods": total_methods,
        "loot_and_pickup_count": len(subsystems["loot_and_pickup"]),
        "multiplayer_and_network_count": len(subsystems["multiplayer_and_network"]),
        "sample_loot_types": subsystems["loot_and_pickup"][:25],
        "sample_network_types": subsystems["multiplayer_and_network"][:25],
    }
    if as_json:
        print(json.dumps(summary, indent=2, ensure_ascii=False))
    else:
        print(f"DLL: {summary['dll']}")
        print(f"CLI Sürümü: {summary['cli_version']}")
        print(f"Toplam TypeDef: {summary['total_typedefs']} (kullanıcı tipi: {summary['user_types']})")
        print(f"Toplam Alan: {summary['total_fields']} | Toplam Metod: {summary['total_methods']}")
        print(f"Loot/Pickup ilgili tip: {summary['loot_and_pickup_count']}")
        print(f"Network/Multiplayer ilgili tip: {summary['multiplayer_and_network_count']}")
    return 0


def cmd_decompile(dll_path: Path, type_name: str) -> int:
    ilspy = find_ilspycmd()
    if ilspy is None:
        print(
            "ilspycmd kurulu değil. Tam C# decompile için önce araç zincirini kurun:\n"
            "  bash scripts/setup-toolchain.sh --xdg\n"
            "Metadata düzeyinde sınıf/alan/metod incelemek için `show` komutunu kullanabilirsiniz:\n"
            f"  python3 scripts/inspect-raft.py show {type_name}",
            file=sys.stderr,
        )
        return 2
    cmd = [str(ilspy), "-t", type_name, str(dll_path)]
    proc = subprocess.run(cmd, check=False)
    return proc.returncode


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        description="Raft Managed DLL'lerini (ECMA-335 metadata + opsiyonel ilspycmd) inceleme aracı."
    )
    parser.add_argument(
        "--dll",
        default="Assembly-CSharp.dll",
        help="İncelenecek DLL adı (Raft_Data/Managed içinde) veya tam dosya yolu.",
    )
    sub = parser.add_subparsers(dest="command", required=True)

    p_types = sub.add_parser("types", help="Regex ile sınıf/tip ara.")
    p_types.add_argument("--query", "-q", required=True, help="Aranacak regex.")
    p_types.add_argument("--limit", type=int, default=50, help="Maksimum satır.")
    p_types.add_argument("--include-compiler", action="store_true", help="Derleyici üretimi tipleri dahil et.")

    p_show = sub.add_parser("show", help="Bir sınıfın tüm alan ve metodlarını göster.")
    p_show.add_argument("type_name", help="Sınıf adı veya tam ad (Namespace.Type).")
    p_show.add_argument("--json", action="store_true", help="JSON çıktısı ver.")

    p_methods = sub.add_parser("methods", help="Tüm sınıflarda regex ile metod ara.")
    p_methods.add_argument("--query", "-q", required=True, help="Aranacak metod regex'i.")
    p_methods.add_argument("--limit", type=int, default=50, help="Maksimum satır.")

    p_summary = sub.add_parser("summary", help="Assembly özet istatistiklerini göster.")
    p_summary.add_argument("--json", action="store_true", help="JSON çıktısı ver.")

    p_dec = sub.add_parser("decompile", help="ilspycmd ile tek sınıfı C# olarak decompile et.")
    p_dec.add_argument("type_name", help="Tam tip adı.")

    args = parser.parse_args(argv)
    dll_path = resolve_dll(args.dll)

    if args.command == "decompile":
        return cmd_decompile(dll_path, args.type_name)

    reader = Ecma335Reader(dll_path)
    if args.command == "types":
        return cmd_types(reader, args.query, args.limit, args.include_compiler)
    if args.command == "show":
        return cmd_show(reader, args.type_name, args.json)
    if args.command == "methods":
        return cmd_methods(reader, args.query, args.limit)
    if args.command == "summary":
        return cmd_summary(reader, args.json)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
