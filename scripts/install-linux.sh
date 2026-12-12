#!/usr/bin/env bash
set -euo pipefail

# Raft Simplified — Linux / Steam Proton / Steam Deck otomatik kurucu ve kaldırıcı.
# Python veya .NET gerektirmez; çıkarılmış release ZIP içinden veya repo scripts/ içinden çalışır.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
RAFT_APP_ID="648800"
STEAM_LAUNCH_OPTS='WINEDLLOVERRIDES="winhttp=n,b" %command%'
BOX_WIDTH=68

RAFT_DIR_ARG="${RAFT_DIR:-}"
UNINSTALL=0
FULL_UNINSTALL=0
SKIP_BACKUP=0
FORCE_CONFIG=0
NON_INTERACTIVE=0
BACKUP_PATH=""

if [[ -t 1 && -z "${NO_COLOR:-}" ]]; then
  C_RESET=$'\033[0m'
  C_BOLD=$'\033[1m'
  C_DIM=$'\033[2m'
  C_CYAN=$'\033[36m'
  C_GREEN=$'\033[32m'
  C_YELLOW=$'\033[33m'
  C_RED=$'\033[31m'
else
  C_RESET=""
  C_BOLD=""
  C_DIM=""
  C_CYAN=""
  C_GREEN=""
  C_YELLOW=""
  C_RED=""
fi

repeat_char() {
  local ch="$1"
  local count="$2"
  local out=""
  local i
  for ((i = 0; i < count; i++)); do
    out+="$ch"
  done
  printf '%s' "$out"
}

BOX_RULE="$(repeat_char '─' "$BOX_WIDTH")"
DIV_RULE="$(repeat_char '─' $((BOX_WIDTH + 2)))"

print_box_line() {
  local text="$1"
  local color="$2"
  local content_width=$((BOX_WIDTH - 2))
  local len=${#text}
  if ((len > content_width)); then
    text="${text:0:$((content_width - 3))}..."
    len=${#text}
  fi
  local pad=$((content_width - len))
  local spaces
  spaces="$(repeat_char ' ' "$pad")"
  printf '%s│ %s%s │%s\n' "$color" "$text" "$spaces" "$C_RESET"
}

print_header_card() {
  local mode_label="$1"
  local purpose_line="$2"
  printf '\n'
  printf '%s┌%s┐%s\n' "$C_CYAN" "$BOX_RULE" "$C_RESET"
  print_box_line "RAFT SIMPLIFIED  |  Linux / Steam Proton Kurulum Yardimcisi" "${C_BOLD}${C_CYAN}"
  printf '%s├%s┤%s\n' "$C_CYAN" "$BOX_RULE" "$C_RESET"
  print_box_line "Islem Modu : $mode_label" "$C_DIM"
  print_box_line "Amac       : $purpose_line" "$C_DIM"
  printf '%s└%s┘%s\n' "$C_CYAN" "$BOX_RULE" "$C_RESET"
}

print_step_header() {
  local step="$1"
  local total="$2"
  local title="$3"
  printf '\n'
  printf '%s[%d/%d] %s%s\n' "${C_BOLD}${C_CYAN}" "$step" "$total" "$title" "$C_RESET"
  printf '%s%s%s\n' "$C_DIM" "$DIV_RULE" "$C_RESET"
}

print_kv() {
  local label="$1"
  local value="$2"
  printf '  %s%-18s:%s %s\n' "$C_DIM" "$label" "$C_RESET" "$value"
}

log_ok() {
  printf '%s[OK] %s%s\n' "$C_GREEN" "$1" "$C_RESET"
}

log_info() {
  printf '%s[BİLGİ] %s%s\n' "$C_DIM" "$1" "$C_RESET"
}

log_warn() {
  printf '%s[UYARI] %s%s\n' "$C_YELLOW" "$1" "$C_RESET"
}

log_err() {
  printf '%s[HATA] %s%s\n' "$C_RED" "$1" "$C_RESET" >&2
}

format_size_kb() {
  local file_path="$1"
  local bytes
  bytes="$(wc -c < "$file_path" | tr -d '[:space:]')"
  awk -v b="$bytes" 'BEGIN { printf "%6.1f KB", b / 1024.0 }'
}

usage() {
  cat <<'EOF'
Kullanım: bash install-linux.sh [seçenekler]

Seçenekler:
  --raft-dir <yol>   Raft oyun klasörünü elle belirtir (Raft.exe içeren klasör).
  --uninstall        Raft Simplified mod DLL'lerini kaldırır (oyunu vanilla'ya döndürür).
  --full-uninstall   Mod DLL'leri ile birlikte BepInEx 5 dosyalarını da kaldırır (config korunur).
  --skip-backup      Kurulum öncesi otomatik Proton kayıt yedeğini atlar.
  --force-config     Mevcut BepInEx/config/*.cfg dosyalarının üzerine yazar.
  --non-interactive  Kullanıcı girdisi beklemeden çalışır (CI/otomasyon için).
  --help, -h         Bu yardım mesajını gösterir.
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --raft-dir)
      [[ $# -ge 2 ]] || { log_err "--raft-dir için değer gerekli."; exit 2; }
      RAFT_DIR_ARG="$2"
      shift 2
      ;;
    --uninstall)
      UNINSTALL=1
      shift
      ;;
    --full-uninstall)
      UNINSTALL=1
      FULL_UNINSTALL=1
      shift
      ;;
    --skip-backup)
      SKIP_BACKUP=1
      shift
      ;;
    --force-config)
      FORCE_CONFIG=1
      shift
      ;;
    --non-interactive)
      NON_INTERACTIVE=1
      shift
      ;;
    --help|-h)
      usage
      exit 0
      ;;
    *)
      log_err "Bilinmeyen seçenek: $1"
      usage >&2
      exit 2
      ;;
  esac
done

is_valid_raft_dir() {
  local dir="$1"
  [[ -n "$dir" && ( -f "$dir/Raft.exe" || -f "$dir/Raft_Data/Managed/Assembly-CSharp.dll" ) ]]
}

collect_steam_libraries() {
  local -a roots=(
    "${STEAM_ROOT:-}"
    "$HOME/.local/share/Steam"
    "$HOME/.steam/steam"
    "$HOME/.steam/root"
    "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"
  )
  local -a libs=()
  local seen=""

  add_lib() {
    local p="$1"
    [[ -n "$p" ]] || return 0
    if [[ "$seen" != *"|$p|"* ]]; then
      seen="${seen}|$p|"
      libs+=("$p")
    fi
  }

  for r in "${roots[@]}"; do
    [[ -n "$r" ]] || continue
    add_lib "$r"
    local vdf="$r/steamapps/libraryfolders.vdf"
    if [[ -f "$vdf" ]]; then
      while IFS= read -r lib_path; do
        [[ -n "$lib_path" ]] && add_lib "$lib_path"
      done < <(tr -d '\r' < "$vdf" | grep -E '"path"[[:space:]]+"' | sed -E 's/.*"path"[[:space:]]+"([^"]+)".*/\1/' || true)
    fi
  done

  if [[ ${#libs[@]} -gt 0 ]]; then
    printf '%s\n' "${libs[@]}"
  fi
}

find_raft_dir() {
  if [[ -n "$RAFT_DIR_ARG" ]]; then
    if is_valid_raft_dir "$RAFT_DIR_ARG"; then
      cd "$RAFT_DIR_ARG" && pwd
      return 0
    fi
    log_err "Belirtilen Raft klasörü geçerli değil (Raft.exe yok): $RAFT_DIR_ARG"
    return 1
  fi

  local lib
  while IFS= read -r lib; do
    [[ -n "$lib" ]] || continue
    local candidate="$lib/steamapps/common/Raft"
    if is_valid_raft_dir "$candidate"; then
      cd "$candidate" && pwd
      return 0
    fi
  done < <(collect_steam_libraries)

  if [[ "$NON_INTERACTIVE" -eq 1 ]]; then
    log_err "Raft kurulum klasörü otomatik bulunamadı. --raft-dir ile belirtin."
    return 1
  fi

  printf '%s[UYARI] Raft kurulum klasörü otomatik bulunamadı.%s\n' "$C_YELLOW" "$C_RESET" >&2
  printf '        Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at yolunu kopyalayıp girin.\n' >&2
  while true; do
    local entered=""
    read -r -p "Raft klasör yolu (iptal için boş Enter): " entered
    [[ -n "$entered" ]] || { log_err "Kurulum iptal edildi."; return 1; }
    entered="${entered%\"}"
    entered="${entered#\"}"
    if is_valid_raft_dir "$entered"; then
      cd "$entered" && pwd
      return 0
    fi
    log_err "Bu klasörde Raft.exe bulunamadı: $entered"
  done
}

backup_proton_saves() {
  local save_dir=""
  local lib
  while IFS= read -r lib; do
    [[ -n "$lib" ]] || continue
    local cand="$lib/steamapps/compatdata/$RAFT_APP_ID/pfx/drive_c/users/steamuser/AppData/LocalLow/Redbeet Interactive/Raft/User"
    if [[ -d "$cand" ]]; then
      save_dir="$cand"
      break
    fi
  done < <(collect_steam_libraries)

  if [[ -z "$save_dir" ]]; then
    log_info "Proton kayıt klasörü bulunamadı (oyun henüz açılmamış olabilir); yedekleme atlandı."
    return 0
  fi

  local backup_dir="${XDG_DATA_HOME:-$HOME/.local/share}/raft-simplified/backups"
  mkdir -p "$backup_dir"
  local stamp
  stamp="$(date +%Y%m%d-%H%M%S)"
  local out_file="$backup_dir/raft-saves-$stamp.tar.gz"
  tar -czf "$out_file" -C "$(dirname "$save_dir")" "User"
  BACKUP_PATH="$out_file"
  log_ok "Proton kayıt yedeği alındı: $out_file"
}

copy_package_tree() {
  local src_root="$1"
  local dest_raft="$2"
  local copied=0
  local preserved=0

  for root_file in winhttp.dll doorstop_config.ini .doorstop_version changelog.txt; do
    if [[ -f "$src_root/$root_file" ]]; then
      cp -f "$src_root/$root_file" "$dest_raft/$root_file"
      copied=$((copied + 1))
    fi
  done

  if [[ -d "$src_root/BepInEx" ]]; then
    while IFS= read -r -d '' src_file; do
      local rel="${src_file#"$src_root/BepInEx/"}"
      local dest_file="$dest_raft/BepInEx/$rel"
      if [[ "$rel" == config/* && -f "$dest_file" && "$FORCE_CONFIG" -eq 0 ]]; then
        preserved=$((preserved + 1))
        continue
      fi
      mkdir -p "$(dirname "$dest_file")"
      cp -f "$src_file" "$dest_file"
      copied=$((copied + 1))
    done < <(find "$src_root/BepInEx" -type f -print0)
  fi

  log_ok "Paket dosyaları kopyalandı ($copied dosya)."
  if [[ "$preserved" -gt 0 ]]; then
    log_info "Mevcut $preserved yapılandırma (.cfg) dosyanız korundu (--force-config ile ezilebilir)."
  fi
}

install_from_repo() {
  local repo_root="$1"
  local dest_raft="$2"

  if [[ ! -f "$dest_raft/winhttp.dll" || ! -f "$dest_raft/BepInEx/core/BepInEx.dll" ]]; then
    if [[ -f "$repo_root/scripts/fetch-bepinex.py" && -f "$repo_root/scripts/install-bepinex.py" ]]; then
      shopt -s nullglob
      local cached=("$repo_root"/cache/bepinex/BepInEx_win_x64_*.zip)
      shopt -u nullglob
      if [[ ${#cached[@]} -eq 0 ]]; then
        python3 "$repo_root/scripts/fetch-bepinex.py"
      fi
      python3 "$repo_root/scripts/install-bepinex.py" --raft-dir "$dest_raft"
    else
      log_err "BepInEx 5 kurulumu için install-bepinex.py bulunamadı."
      return 1
    fi
  fi

  local plugin_dir="$dest_raft/BepInEx/plugins/RaftSimplified"
  mkdir -p "$plugin_dir"
  local count=0
  shopt -s nullglob
  for mod_dir in "$repo_root"/mods/*/; do
    local mod_name
    mod_name="$(basename "$mod_dir")"
    local dll="$mod_dir/bin/Release/${mod_name}.dll"
    if [[ -f "$dll" ]]; then
      cp -f "$dll" "$plugin_dir/${mod_name}.dll"
      count=$((count + 1))
    fi
  done
  shopt -u nullglob

  if [[ "$count" -eq 0 ]]; then
    log_err "Derlenmiş mod DLL'i bulunamadı. Önce 'make build' çalıştırın."
    return 1
  fi
  log_ok "$count mod DLL kopyalandı: $plugin_dir"
}

ensure_bepinex_core_config() {
  local raft_dir="$1"
  local cfg_dir="$raft_dir/BepInEx/config"
  local cfg_file="$cfg_dir/BepInEx.cfg"
  mkdir -p "$cfg_dir"

  if [[ ! -f "$cfg_file" ]]; then
    printf '[Chainloader]\n\nHideManagerGameObject = true\n' > "$cfg_file"
    log_ok "BepInEx.cfg oluşturuldu (HideManagerGameObject = true)."
  else
    local tmp_cfg
    tmp_cfg="$(mktemp)"
    local awk_rc=0
    awk '
      BEGIN {
        in_chain = 0
        seen_chain = 0
        seen_key = 0
        has_cr = 0
        last_blank = 0
        changed = 0
      }
      {
        raw = $0
        cr = (substr(raw, length(raw), 1) == "\r") ? "\r" : ""
        if (cr == "\r") { has_cr = 1 }
        clean = raw
        sub(/\r$/, "", clean)
        last_blank = (clean ~ /^[[:space:]]*$/)

        if (clean ~ /^[[:space:]]*\[[^]]+\][[:space:]]*([;#].*)?$/) {
          if (in_chain && !seen_key) {
            eol_cr = has_cr ? "\r" : ""
            print "HideManagerGameObject = true" eol_cr
            seen_key = 1
            changed = 1
          }
          sec = clean
          sub(/^[[:space:]]*\[/, "", sec)
          sub(/\][[:space:]]*([;#].*)?$/, "", sec)
          gsub(/^[[:space:]]+|[[:space:]]+$/, "", sec)
          in_chain = (tolower(sec) == "chainloader")
          if (in_chain) { seen_chain = 1 }
          print raw
          next
        }

        if (in_chain && clean ~ /^[[:space:]]*HideManagerGameObject[[:space:]]*=/) {
          seen_key = 1
          val = clean
          sub(/^[[:space:]]*HideManagerGameObject[[:space:]]*=[[:space:]]*/, "", val)
          gsub(/^[[:space:]]+|[[:space:]]+$/, "", val)
          if (tolower(val) == "true") {
            print raw
          } else {
            match(clean, /^[[:space:]]*HideManagerGameObject[[:space:]]*=[[:space:]]*/)
            prefix = substr(clean, 1, RLENGTH)
            print prefix "true" cr
            changed = 1
          }
          next
        }

        print raw
      }
      END {
        eol_cr = has_cr ? "\r" : ""
        if (in_chain && !seen_key) {
          print "HideManagerGameObject = true" eol_cr
          changed = 1
        } else if (!seen_chain) {
          if (NR > 0 && !last_blank) {
            print eol_cr
          }
          print "[Chainloader]" eol_cr
          print "HideManagerGameObject = true" eol_cr
          changed = 1
        }
        exit (changed ? 10 : 0)
      }
    ' "$cfg_file" > "$tmp_cfg" || awk_rc=$?

    if [[ "$awk_rc" -eq 10 ]]; then
      mv "$tmp_cfg" "$cfg_file"
      log_ok "BepInEx.cfg güncellendi (HideManagerGameObject = true)."
    elif [[ "$awk_rc" -eq 0 ]]; then
      rm -f "$tmp_cfg"
    else
      rm -f "$tmp_cfg"
      return "$awk_rc"
    fi
  fi

  local barrel_cfg="$cfg_dir/com.mo4tal.raft.barrel-loot-boost.cfg"
  if [[ -f "$barrel_cfg" ]] && grep -qE '^[[:space:]]*Chance[[:space:]]*=' "$barrel_cfg"; then
    local tmp_barrel
    tmp_barrel="$(mktemp)"
    awk '
      {
        clean = $0
        sub(/\r$/, "", clean)
        if (clean ~ /^[[:space:]]*Chance[[:space:]]*=/) {
          next
        }
        print $0
      }
    ' "$barrel_cfg" > "$tmp_barrel"
    mv "$tmp_barrel" "$barrel_cfg"
    log_ok "Eski BarrelLootBoost v1.0.0 Chance satırları temizlendi."
  fi
}

if [[ "$FULL_UNINSTALL" -eq 1 ]]; then
  print_header_card "Tam Kaldirma" "Mod DLL dosyalari ve BepInEx 5 cekirdegi kaldirilir"
  TOTAL_STEPS=3
elif [[ "$UNINSTALL" -eq 1 ]]; then
  print_header_card "Vanilla'ya Donus" "Mod DLL dosyalari kaldirilir, ayarlariniz korunur"
  TOTAL_STEPS=3
else
  print_header_card "Kurulum / Guncelleme" "BepInEx 5, mod kurulumu, yedekleme ve dogrulama"
  TOTAL_STEPS=5
fi

print_step_header 1 "$TOTAL_STEPS" "On Denetim"
if [[ "$UNINSTALL" -eq 0 ]]; then
  if [[ -d "$SCRIPT_DIR/BepInEx" ]]; then
    log_ok "Kurulum kaynağı hazır: paket dizini ($SCRIPT_DIR)"
  elif [[ -d "$SCRIPT_DIR/../mods" ]]; then
    log_ok "Kurulum kaynağı hazır: geliştirme deposu ($SCRIPT_DIR/..)"
  else
    log_info "Doğrudan Raft klasörü içi doğrulama/kurulum kontrol edilecek."
  fi
else
  log_ok "Kaldırma kipi ön denetimi tamamlandı."
fi

print_step_header 2 "$TOTAL_STEPS" "Raft Klasor Tespiti"
TARGET_RAFT="$(find_raft_dir)"
log_ok "Raft klasörü bulundu: $TARGET_RAFT"

if [[ "$UNINSTALL" -eq 0 ]] && pgrep -af "Raft\.exe" 2>/dev/null | grep -Fq "$TARGET_RAFT"; then
  log_warn "Raft şu anda çalışıyor görünüyor ($TARGET_RAFT)."
  if [[ "$NON_INTERACTIVE" -eq 1 ]]; then
    log_err "Raft çalışırken kurulum yapılamaz."
    exit 1
  fi
  read -r -p "Oyunu kapattıktan sonra devam etmek için Enter'a basın..."
fi

if [[ "$UNINSTALL" -eq 1 ]]; then
  print_step_header 3 "$TOTAL_STEPS" "Kaldirma Islemi"
  if [[ -d "$TARGET_RAFT/BepInEx/plugins/RaftSimplified" ]]; then
    rm -rf "$TARGET_RAFT/BepInEx/plugins/RaftSimplified"
    log_ok "Mod klasörü kaldırıldı: $TARGET_RAFT/BepInEx/plugins/RaftSimplified"
  else
    log_info "Mod klasörü zaten kurulu değil."
  fi
  if [[ "$FULL_UNINSTALL" -eq 1 ]]; then
    rm -f "$TARGET_RAFT/winhttp.dll" "$TARGET_RAFT/doorstop_config.ini" "$TARGET_RAFT/.doorstop_version" "$TARGET_RAFT/changelog.txt" "$TARGET_RAFT/BepInEx/LogOutput.log"
    rm -rf "$TARGET_RAFT/BepInEx/core" "$TARGET_RAFT/BepInEx/cache"
    log_ok "BepInEx altyapısı kaldırıldı (BepInEx/config ayarlarınız korundu)."
  fi

  printf '\n'
  printf '%s┌%s┐%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
  if [[ "$FULL_UNINSTALL" -eq 1 ]]; then
    print_box_line "TAM KALDIRMA TAMAMLANDI" "${C_BOLD}${C_GREEN}"
    printf '%s├%s┤%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
    print_box_line "Modlar ve BepInEx 5 cekirdegi kaldirildi." "$C_DIM"
  else
    print_box_line "VANILLA'YA DONUS TAMAMLANDI" "${C_BOLD}${C_GREEN}"
    printf '%s├%s┤%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
    print_box_line "Raft Simplified modlari kaldirildi; Raft vanilla acilacak." "$C_DIM"
  fi
  print_box_line "Kisisel ayarlariniz (BepInEx/config) guvenle korundu." "$C_DIM"
  printf '%s└%s┘%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
  exit 0
fi

print_step_header 3 "$TOTAL_STEPS" "Kayit Yedegi"
if [[ "$SKIP_BACKUP" -eq 1 ]]; then
  log_info "Proton kayıt yedeklemesi atlandı (--skip-backup)."
else
  backup_proton_saves
fi

print_step_header 4 "$TOTAL_STEPS" "Mod ve Cekirdek Dagitim"
if [[ "$SCRIPT_DIR" == "$TARGET_RAFT" ]]; then
  log_info "Kurucu doğrudan Raft klasörünün içinde; dosya kopyalama atlanıp doğrulanıyor..."
elif [[ -d "$SCRIPT_DIR/BepInEx" ]]; then
  copy_package_tree "$SCRIPT_DIR" "$TARGET_RAFT"
elif [[ -d "$SCRIPT_DIR/../mods" ]]; then
  REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
  install_from_repo "$REPO_ROOT" "$TARGET_RAFT"
else
  log_err "Kurulacak mod kaynağı bulunamadı (BepInEx/ veya ../mods/ mevcut değil)."
  exit 1
fi

print_step_header 5 "$TOTAL_STEPS" "Zirh ve Dogrulama"
ensure_bepinex_core_config "$TARGET_RAFT"

if [[ ! -f "$TARGET_RAFT/winhttp.dll" || ! -f "$TARGET_RAFT/BepInEx/core/BepInEx.dll" ]]; then
  log_err "BepInEx 5 çekirdeği eksik! İlk kurulum için 'ModOnly' yerine 'Full' ZIP paketini indirin."
  exit 1
fi

shopt -s nullglob
PLUGINS=("$TARGET_RAFT/BepInEx/plugins/RaftSimplified/"*.dll)
shopt -u nullglob
if [[ ${#PLUGINS[@]} -eq 0 ]]; then
  log_err "BepInEx/plugins/RaftSimplified içinde hiç mod DLL'i bulunamadı!"
  exit 1
fi

log_ok "BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)"
log_ok "BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)"
for p in "${PLUGINS[@]}"; do
  pname="$(basename "$p")"
  psize="$(format_size_kb "$p")"
  pad_len=$((32 - ${#pname}))
  if ((pad_len < 2)); then pad_len=2; fi
  pad_spaces="$(repeat_char ' ' "$pad_len")"
  printf '%s[OK] Yüklü mod: %s%s%s%s\n' "$C_GREEN" "$pname" "$pad_spaces" "$psize" "$C_RESET"
done

printf '\n'
printf '%s┌%s┐%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
print_box_line "KURULUM TAMAMLANDI  (${#PLUGINS[@]} mod aktif)" "${C_BOLD}${C_GREEN}"
printf '%s├%s┤%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"
print_box_line "SON ZORUNLU ADIM (Steam Proton / Steam Deck):" "$C_YELLOW"
print_box_line "Steam -> Raft -> Ozellikler -> Genel -> Baslatma Secenekleri" "$C_DIM"
print_box_line "alanina asagidaki komutu birebir yapistirin:" "$C_DIM"
printf '%s└%s┘%s\n' "$C_GREEN" "$BOX_RULE" "$C_RESET"

printf '\n'
printf '%s┌%s┐%s\n' "$C_CYAN" "$BOX_RULE" "$C_RESET"
print_box_line "$STEAM_LAUNCH_OPTS" "${C_BOLD}${C_CYAN}"
printf '%s└%s┘%s\n' "$C_CYAN" "$BOX_RULE" "$C_RESET"

printf '\n'
printf '%sOzet Yollar%s\n' "${C_BOLD}${C_CYAN}" "$C_RESET"
printf '%s%s%s\n' "$C_DIM" "$DIV_RULE" "$C_RESET"
print_kv "Log Dosyasi" "$TARGET_RAFT/BepInEx/LogOutput.log"
print_kv "Ayar Dosyalari" "$TARGET_RAFT/BepInEx/config/com.mo4tal.raft.*.cfg"
if [[ "$SKIP_BACKUP" -eq 1 ]]; then
  print_kv "Kayit Yedegi" "Atlandi (--skip-backup)"
elif [[ -n "$BACKUP_PATH" ]]; then
  print_kv "Kayit Yedegi" "$BACKUP_PATH"
else
  print_kv "Kayit Yedegi" "Olusturulmadi (Proton kayit klasoru henuz yok)"
fi

printf '\n'
printf '%sVarsayilan Oyun Ici Kisayollar%s\n' "${C_BOLD}${C_CYAN}" "$C_RESET"
printf '%s%s%s\n' "$C_DIM" "$DIV_RULE" "$C_RESET"
printf '  Insert=Türkçe dil geçişi       |  F9=Çevre hasadı\n'
printf '  F6=Can barları                 |  F10=Minimap menzil/gizle\n'
printf '  F7=Pusula                      |  F11=Ekip durum barları\n'
printf '  F8=Varil rehberi               |  M=Deniz Haritası\n'
