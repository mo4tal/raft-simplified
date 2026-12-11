#!/usr/bin/env bash
set -euo pipefail

# Raft Simplified — Linux / Steam Proton / Steam Deck otomatik kurucu ve kaldırıcı.
# Python veya .NET gerektirmez; çıkarılmış release ZIP içinden veya repo scripts/ içinden çalışır.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
RAFT_APP_ID="648800"
STEAM_LAUNCH_OPTS='WINEDLLOVERRIDES="winhttp=n,b" %command%'

RAFT_DIR_ARG="${RAFT_DIR:-}"
UNINSTALL=0
FULL_UNINSTALL=0
SKIP_BACKUP=0
FORCE_CONFIG=0
NON_INTERACTIVE=0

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
      [[ $# -ge 2 ]] || { echo "[HATA] --raft-dir için değer gerekli." >&2; exit 2; }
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
      echo "[HATA] Bilinmeyen seçenek: $1" >&2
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
    echo "[HATA] Belirtilen Raft klasörü geçerli değil (Raft.exe yok): $RAFT_DIR_ARG" >&2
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
    echo "[HATA] Raft kurulum klasörü otomatik bulunamadı. --raft-dir ile belirtin." >&2
    return 1
  fi

  echo "[UYARI] Raft kurulum klasörü otomatik bulunamadı."
  echo "Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at yolunu kopyalayıp girin."
  while true; do
    read -r -p "Raft klasör yolu (iptal için boş Enter): " entered
    [[ -n "$entered" ]] || { echo "Kurulum iptal edildi." >&2; return 1; }
    entered="${entered%\"}"
    entered="${entered#\"}"
    if is_valid_raft_dir "$entered"; then
      cd "$entered" && pwd
      return 0
    fi
    echo "[HATA] Bu klasörde Raft.exe bulunamadı: $entered"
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
    echo "[BİLGİ] Proton kayıt klasörü bulunamadı (oyun henüz açılmamış olabilir); yedekleme atlandı."
    return 0
  fi

  local backup_dir="${XDG_DATA_HOME:-$HOME/.local/share}/raft-simplified/backups"
  mkdir -p "$backup_dir"
  local stamp
  stamp="$(date +%Y%m%d-%H%M%S)"
  local out_file="$backup_dir/raft-saves-$stamp.tar.gz"
  tar -czf "$out_file" -C "$(dirname "$save_dir")" "User"
  echo "[OK] Proton kayıt yedeği alındı -> $out_file"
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

  echo "[OK] Paket dosyaları kopyalandı ($copied dosya)."
  if [[ "$preserved" -gt 0 ]]; then
    echo "[BİLGİ] Mevcut $preserved yapılandırma (.cfg) dosyanız korundu (--force-config ile ezilebilir)."
  fi
}

install_from_repo() {
  local repo_root="$1"
  local dest_raft="$2"

  if [[ ! -f "$dest_raft/winhttp.dll" || ! -f "$dest_raft/BepInEx/core/BepInEx.dll" ]]; then
    if [[ -f "$repo_root/scripts/fetch-bepinex.py" && -f "$repo_root/scripts/install-bepinex.py" ]]; then
      local has_cached=0
      shopt -s nullglob
      local cached=("$repo_root"/cache/bepinex/BepInEx_win_x64_*.zip)
      shopt -u nullglob
      if [[ ${#cached[@]} -eq 0 ]]; then
        python3 "$repo_root/scripts/fetch-bepinex.py"
      fi
      python3 "$repo_root/scripts/install-bepinex.py" --raft-dir "$dest_raft"
    else
      echo "[HATA] BepInEx 5 kurulumu için install-bepinex.py bulunamadı." >&2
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
    echo "[HATA] Derlenmiş mod DLL'i bulunamadı. Önce 'make build' çalıştırın." >&2
    return 1
  fi
  echo "[OK] $count mod DLL kopyalandı -> $plugin_dir"
}

echo "=========================================================="
echo "  Raft Simplified — Linux / Steam Proton Kurulum Yardimcisi"
echo "=========================================================="
echo ""

if pgrep -f "Raft.exe" >/dev/null 2>&1; then
  echo "[UYARI] Raft şu anda çalışıyor görünüyor."
  if [[ "$NON_INTERACTIVE" -eq 1 ]]; then
    echo "[HATA] Raft çalışırken kurulum yapılamaz." >&2
    exit 1
  fi
  read -r -p "Oyunu kapattıktan sonra devam etmek için Enter'a basın..."
fi

TARGET_RAFT="$(find_raft_dir)"
echo "[OK] Raft klasörü bulundu: $TARGET_RAFT"

if [[ "$UNINSTALL" -eq 1 ]]; then
  if [[ -d "$TARGET_RAFT/BepInEx/plugins/RaftSimplified" ]]; then
    rm -rf "$TARGET_RAFT/BepInEx/plugins/RaftSimplified"
    echo "[OK] Mod klasörü kaldırıldı: $TARGET_RAFT/BepInEx/plugins/RaftSimplified"
  else
    echo "[BİLGİ] Mod klasörü zaten kurulu değil."
  fi
  if [[ "$FULL_UNINSTALL" -eq 1 ]]; then
    rm -f "$TARGET_RAFT/winhttp.dll" "$TARGET_RAFT/doorstop_config.ini" "$TARGET_RAFT/.doorstop_version" "$TARGET_RAFT/changelog.txt" "$TARGET_RAFT/BepInEx/LogOutput.log"
    rm -rf "$TARGET_RAFT/BepInEx/core" "$TARGET_RAFT/BepInEx/cache"
    echo "[OK] BepInEx altyapısı kaldırıldı (BepInEx/config ayarlarınız korundu)."
  fi
  exit 0
fi

if [[ "$SKIP_BACKUP" -eq 0 ]]; then
  backup_proton_saves
fi

if [[ "$SCRIPT_DIR" == "$TARGET_RAFT" ]]; then
  echo "[BİLGİ] Kurucu doğrudan Raft klasörünün içinde; dosya kopyalama atlanıp doğrulanıyor..."
elif [[ -d "$SCRIPT_DIR/BepInEx" ]]; then
  copy_package_tree "$SCRIPT_DIR" "$TARGET_RAFT"
elif [[ -d "$SCRIPT_DIR/../mods" ]]; then
  REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
  install_from_repo "$REPO_ROOT" "$TARGET_RAFT"
else
  echo "[HATA] Kurulacak mod kaynağı bulunamadı (BepInEx/ veya ../mods/ mevcut değil)." >&2
  exit 1
fi

echo ""
echo "--- Kurulum Doğrulaması ---"
if [[ ! -f "$TARGET_RAFT/winhttp.dll" || ! -f "$TARGET_RAFT/BepInEx/core/BepInEx.dll" ]]; then
  echo "[HATA] BepInEx 5 çekirdeği eksik! İlk kurulum için 'ModOnly' yerine 'Full' ZIP paketini indirin." >&2
  exit 1
fi

shopt -s nullglob
PLUGINS=("$TARGET_RAFT/BepInEx/plugins/RaftSimplified/"*.dll)
shopt -u nullglob
if [[ ${#PLUGINS[@]} -eq 0 ]]; then
  echo "[HATA] BepInEx/plugins/RaftSimplified içinde hiç mod DLL'i bulunamadı!" >&2
  exit 1
fi

echo "[OK] BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)"
for p in "${PLUGINS[@]}"; do
  echo "[OK] Yüklü mod: $(basename "$p")"
done

echo ""
echo "=========================================================="
echo "  KURULUM TAMAMLANDI! SON ZORUNLU ADIM (Steam Proton)"
echo "=========================================================="
echo "Steam -> Raft (Sağ Tık) -> Özellikler -> Genel -> Başlatma Seçenekleri"
echo "alanına aşağıdaki satırı birebir yapıştırın:"
echo ""
echo "  +-----------------------------------------------------+"
echo "  |  $STEAM_LAUNCH_OPTS  |"
echo "  +-----------------------------------------------------+"
echo ""
echo "Doğrulama logu (oyun açılınca): $TARGET_RAFT/BepInEx/LogOutput.log"
echo "Ayar dosyası (oyun açılınca):    $TARGET_RAFT/BepInEx/config/com.mo4tal.raft.barrel-loot-boost.cfg"
