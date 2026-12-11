#!/usr/bin/env bash
set -euo pipefail

# Raft Simplified — .NET SDK ve ilspycmd araç zinciri kurulum yardımcısı.
# Home kökünü kirletmeden XDG dizinlerine (~/.local/share/dotnet) rootsuz kurulum yapar
# veya Arch/CachyOS paket yöneticisi seçeneğini gösterir.

XDG_DATA_HOME="${XDG_DATA_HOME:-$HOME/.local/share}"
XDG_CACHE_HOME="${XDG_CACHE_HOME:-$HOME/.cache}"
DOTNET_DIR="$XDG_DATA_HOME/dotnet"
DOTNET_CLI_DIR="$XDG_DATA_HOME/dotnet-cli"
DOTNET_TOOLS_DIR="$XDG_DATA_HOME/dotnet-tools"
NUGET_DIR="$XDG_CACHE_HOME/nuget/packages"
LOCAL_BIN="$HOME/.local/bin"

usage() {
  cat <<'EOF'
Kullanım: bash scripts/setup-toolchain.sh [--xdg | --arch-hint | --help]

Seçenekler:
  --xdg        Root gerekmeden ~/.local/share/dotnet içine .NET 8 LTS SDK ve
               ~/.local/share/dotnet-tools içine ilspycmd kurar; ~/.local/bin altına
               sarmalayıcı/bağlantı ekler (Home kökü temiz kalır).
  --arch-hint  CachyOS/Arch üzerinde sistem paketiyle kurulum komutunu gösterir.
  --help       Bu yardımı gösterir.
EOF
}

install_xdg() {
  mkdir -p "$DOTNET_DIR" "$DOTNET_CLI_DIR" "$DOTNET_TOOLS_DIR" "$NUGET_DIR" "$LOCAL_BIN"

  local installer=""
  installer="$(mktemp)"
  trap 'rm -f "${installer:-}"' EXIT

  echo "[1/3] Microsoft resmi dotnet-install.sh indiriliyor..."
  curl -fsSL "https://dot.net/v1/dotnet-install.sh" -o "$installer"
  chmod +x "$installer"

  echo "[2/3] .NET 8.0 LTS SDK kuruluyor -> $DOTNET_DIR"
  DOTNET_CLI_HOME="$DOTNET_CLI_DIR" \
  NUGET_PACKAGES="$NUGET_DIR" \
  bash "$installer" --channel 8.0 --install-dir "$DOTNET_DIR" --no-path

  cat > "$LOCAL_BIN/dotnet" <<EOF
#!/usr/bin/env bash
export DOTNET_ROOT="$DOTNET_DIR"
export DOTNET_CLI_HOME="$DOTNET_CLI_DIR"
export NUGET_PACKAGES="$NUGET_DIR"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
exec "$DOTNET_DIR/dotnet" "\$@"
EOF
  chmod +x "$LOCAL_BIN/dotnet"

  echo "[3/3] ilspycmd (9.1.0.7988, .NET 8 uyumlu) kuruluyor -> $DOTNET_TOOLS_DIR"
  "$LOCAL_BIN/dotnet" tool install ilspycmd --version 9.1.0.7988 --tool-path "$DOTNET_TOOLS_DIR" || \
  "$LOCAL_BIN/dotnet" tool update ilspycmd --version 9.1.0.7988 --tool-path "$DOTNET_TOOLS_DIR"

  cat > "$LOCAL_BIN/ilspycmd" <<EOF
#!/usr/bin/env bash
export DOTNET_ROOT="$DOTNET_DIR"
export DOTNET_CLI_HOME="$DOTNET_CLI_DIR"
export NUGET_PACKAGES="$NUGET_DIR"
exec "$DOTNET_TOOLS_DIR/ilspycmd" "\$@"
EOF
  chmod +x "$LOCAL_BIN/ilspycmd"

  echo ""
  echo "Kurulum tamamlandı:"
  echo "  dotnet:   $("$LOCAL_BIN/dotnet" --version)"
  echo "  ilspycmd: $LOCAL_BIN/ilspycmd"
}

show_arch_hint() {
  cat <<'EOF'
CachyOS / Arch Linux üzerinde sistem paketi olarak kurmak isterseniz:
  sudo pacman -S --needed dotnet-sdk

Ardından ilspycmd için (Home kökünü temiz tutarak):
  DOTNET_CLI_HOME="$HOME/.local/share/dotnet-cli" \
  NUGET_PACKAGES="$HOME/.cache/nuget/packages" \
  dotnet tool install ilspycmd --tool-path "$HOME/.local/share/dotnet-tools"
  ln -sf "$HOME/.local/share/dotnet-tools/ilspycmd" "$HOME/.local/bin/ilspycmd"
EOF
}

case "${1:---help}" in
  --xdg)
    install_xdg
    ;;
  --arch-hint)
    show_arch_hint
    ;;
  --help|-h)
    usage
    ;;
  *)
    echo "Bilinmeyen seçenek: $1" >&2
    usage >&2
    exit 2
    ;;
esac
