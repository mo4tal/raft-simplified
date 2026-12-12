SHELL := /usr/bin/env bash
PYTHON := python3
VERSION ?= 3.3.0
DOTNET ?= $(shell ([ -x "$(HOME)/.local/bin/dotnet" ] && echo "$(HOME)/.local/bin/dotnet") || command -v dotnet 2>/dev/null || ([ -x "$(HOME)/.local/share/dotnet/dotnet" ] && echo "$(HOME)/.local/share/dotnet/dotnet"))

.PHONY: help doctor inspect new-mod build deploy pack-win pack-win-full pack-release backup-saves logs setup-toolchain fetch-bepinex test test-py test-cs clean

help:
	@echo "Raft Simplified — Geliştirme Komutları"
	@echo "  make doctor                   Ortam ve araç zinciri sağlık kontrolü"
	@echo "  make inspect Q=PickupItem     Assembly-CSharp.dll içinde sınıf ara"
	@echo "  make new-mod NAME=OrnekMod    Yeni BepInEx 5 mod iskeleti oluştur"
	@echo "  make build                    mods/ altındaki tüm modları Release derle"
	@echo "  make deploy                   Derlenmiş DLL'leri yerel BepInEx'e kopyala"
	@echo "  make pack-win                 Windows/Linux mod güncelleme paketi (.zip) üret"
	@echo "  make pack-win-full            BepInEx 5 dahil tam kurulum paketi (.zip) üret"
	@echo "  make pack-release             GitHub Release için v$(VERSION) Full + ModOnly ZIP üret"
	@echo "  make backup-saves             Yerel Raft kayıtlarını yedekle"
	@echo "  make logs                     BepInEx/Player logunu canlı izle"
	@echo "  make setup-toolchain          Rootsuz XDG .NET SDK + ilspycmd kurulumu"
	@echo "  make fetch-bepinex            Resmi BepInEx 5 win_x64 sürümünü önbelleğe al"
	@echo "  make test                     Python + C# tüm birim testlerini çalıştır"
	@echo "  make test-py                  Yalnızca Python platform testlerini çalıştır"
	@echo "  make test-cs                  Yalnızca C# mod çekirdek testlerini çalıştır"
	@echo "  make clean                    Derleme çıktılarını (bin/obj) temizle"

doctor:
	@$(PYTHON) scripts/doctor.py

inspect:
	@if [ -z "$(Q)" ]; then \
		$(PYTHON) scripts/inspect-raft.py summary; \
	else \
		$(PYTHON) scripts/inspect-raft.py types --query "$(Q)"; \
	fi

new-mod:
	@if [ -z "$(NAME)" ]; then \
		echo "Kullanım: make new-mod NAME=ModAdi [DESC='Açıklama']" >&2; exit 2; \
	fi
	@$(PYTHON) scripts/new-mod.py "$(NAME)" $(if $(DESC),--description "$(DESC)",)

build:
	@set -e; \
	shopt -s nullglob; \
	projs=(mods/*/*.csproj); \
	if [ $${#projs[@]} -eq 0 ]; then \
		echo "mods/ altında henüz derlenecek mod yok."; exit 0; \
	fi; \
	if [ -z "$(DOTNET)" ]; then \
		echo "dotnet bulunamadı. Önce 'make setup-toolchain' çalıştırın." >&2; exit 1; \
	fi; \
	for p in "$${projs[@]}"; do \
		echo "Derleniyor: $$p"; \
		"$(DOTNET)" build "$$p" -c Release; \
	done

deploy:
	@$(PYTHON) scripts/deploy-local.py

pack-win:
	@$(PYTHON) scripts/pack-windows.py

pack-win-full:
	@shopt -s nullglob; \
	zips=(cache/bepinex/BepInEx_win_x64_*.zip); \
	if [ $${#zips[@]} -eq 0 ]; then \
		echo "Önbellekte BepInEx 5 arşivi yok. Önce 'make fetch-bepinex' çalıştırın." >&2; exit 1; \
	fi; \
	stamp=$$(date +%Y%m%d-%H%M%S); \
	$(PYTHON) scripts/pack-windows.py --bepinex-zip "$${zips[-1]}" --out "dist/RaftSimplified-Windows-Full-$$stamp.zip"

pack-release: build
	@shopt -s nullglob; \
	zips=(cache/bepinex/BepInEx_win_x64_*.zip); \
	if [ $${#zips[@]} -eq 0 ]; then \
		echo "Önbellekte BepInEx 5 arşivi yok. Önce 'make fetch-bepinex' çalıştırın." >&2; exit 1; \
	fi; \
	$(PYTHON) scripts/pack-windows.py --version "$(VERSION)" --bepinex-zip "$${zips[-1]}" --out "dist/RaftSimplified-v$(VERSION)-Full.zip"; \
	$(PYTHON) scripts/pack-windows.py --version "$(VERSION)" --out "dist/RaftSimplified-v$(VERSION)-ModOnly.zip"; \
	(cd dist && sha256sum "RaftSimplified-v$(VERSION)-Full.zip" "RaftSimplified-v$(VERSION)-ModOnly.zip" > "SHA256SUMS-v$(VERSION).txt"); \
	echo "Release doğrulama özetleri: dist/SHA256SUMS-v$(VERSION).txt"

backup-saves:
	@$(PYTHON) scripts/backup-saves.py

logs:
	@$(PYTHON) scripts/deploy-local.py --watch-log || true

setup-toolchain:
	@bash scripts/setup-toolchain.sh --xdg

fetch-bepinex:
	@$(PYTHON) scripts/fetch-bepinex.py

test-py:
	@$(PYTHON) -m unittest discover -s tests -v

test-cs:
	@set -e; \
	shopt -s nullglob; \
	test_projs=(tests/*/*.csproj); \
	if [ $${#test_projs[@]} -eq 0 ]; then \
		echo "tests/ altında C# test projesi yok."; exit 0; \
	fi; \
	if [ -z "$(DOTNET)" ]; then \
		echo "dotnet bulunamadı. Önce 'make setup-toolchain' çalıştırın." >&2; exit 1; \
	fi; \
	for tp in "$${test_projs[@]}"; do \
		"$(DOTNET)" test "$$tp" -c Release; \
	done

test: test-py test-cs

clean:
	@rm -rf mods/*/bin mods/*/obj tests/*/bin tests/*/obj
