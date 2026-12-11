# Platform Mimarisi (`ARCHITECTURE.md`)

**Raft Simplified**, **Windows** ve **Linux (Steam Proton / Steam Deck)** üzerinde aynı `BepInEx 5 + HarmonyX` altyapısıyla çalışan, tek tıkla kurulabilir evrensel ZIP paketleri üreten bir Raft mod geliştirme ve dağıtım platformudur.

---

## 1. Katmanlı Mimari

```text
┌──────────────────────────────────────────────────────────────────────┐
│ Keşif & Sağlık Katmanı (scripts/inspect-raft.py, scripts/doctor.py)  │
│  • Saf Python ECMA-335 metadata okuyucu + opsiyonel ilspycmd         │
│  • Windows Registry & VDF + Linux Native/Flatpak/VDF otomatik tespit │
├──────────────────────────────────────────────────────────────────────┤
│ Mod Kaynak & Build Katmanı (Directory.Build.props, nuget.config,     │
│                             templates/mod-skeleton/, mods/*)         │
│  • netstandard2.1 hedefi (Raft Unity 2021.3.45f2 ile birebir uyumlu) │
│  • Oyun DLL'leri repo dışından okunur (Private="false")              │
├──────────────────────────────────────────────────────────────────────┤
│ Dağıtım & Kurulum Katmanı (pack-windows.py, KUR-WINDOWS.bat,         │
│                            install-windows.ps1, install-linux.sh)    │
│  • Oyuncular için sıfır bağımlılıklı Windows & Linux kurucular       │
│  • Otomatik kayıt yedeği + mevcut .cfg koruma + SHA256SUMS doğrulama │
└──────────────────────────────────────────────────────────────────────┘
```

---

## 2. Dizin Sözleşmesi

- **`mods/`**: Her mod kendi klasöründe (`mods/<ModAdi>/`) bağımsız bir `.csproj` olarak yaşar. Ortak derleme kurallarını kökteki `Directory.Build.props` dosyasından devralır.
- **`templates/mod-skeleton/`**: `scripts/new-mod.py` tarafından kullanılan standart BepInEx 5 + HarmonyX mod şablonu.
- **`scripts/`**: Sıfır dış bağımlılıklı Windows (`.bat`/`.ps1`), Linux (`.sh`) kurucuları ve çapraz platform Python geliştirme araçları.
- **`docs/`**: Gerçek oyun analizi (`GAME-INSPECTION.md`), mimari (`ARCHITECTURE.md`), multiplayer rehberi (`MULTIPLAYER-GUIDE.md`) ve mod fikirleri (`ROADMAP.md`).
- **`cache/`, `dist/`, `backups/`, `decompiled/`**: Tümü `.gitignore` altındadır; üretilen arşivler ve oyun yedekleri Git geçmişine girmez.

---

## 3. Referans ve Derleme Modeli

1. **Oyun DLL'leri asla repoya kopyalanmaz.** `Directory.Build.props`, `RAFT_DIR` ortam değişkeninden (veya Windows/Linux standart Steam kütüphane yollarından) `Raft_Data/Managed/*.dll` dosyalarını `Private="false"` olarak referanslar.
2. **NuGet paketleri** (`BepInEx.Core 5.4.21`, `BepInEx.Analyzers 1.0.8`) kökteki `nuget.config` üzerinden `nuget.bepinex.dev` ve `api.nuget.org` kaynaklarından çekilir.
3. **Home kökü temizliği (Linux):** `scripts/setup-toolchain.sh --xdg` kullanıldığında `.NET SDK` `~/.local/share/dotnet`, NuGet önbelleği `~/.cache/nuget/packages`, araçlar `~/.local/share/dotnet-tools` altında tutulur; `~` köküne gizli klasör saçılmaz.

---

## 4. Mod Yaşam Döngüsü

1. **Analiz:** `python3 scripts/inspect-raft.py` ile hedef sınıflar ve metodlar doğrulanır.
2. **İskelet:** `make new-mod NAME=<ModAdi>` ile `mods/<ModAdi>/` oluşturulur.
3. **Geliştirme:** `ConfigEntry` tabanlı yapılandırılabilir ayarlar ve güvenli Harmony patch'leri yazılır.
4. **Derleme & Test:** `make build` ve `make test` (xUnit C# + Python birim testleri) çalıştırılır.
5. **Yedek & Yerel Test:** `make backup-saves`, `make deploy`, oyun testi ve `BepInEx/LogOutput.log` doğrulaması yapılır.
6. **Evrensel Release Paketleme:** `make pack-release VERSION=x.y.z` ile `dist/` altında hem Windows hem Linux'ta tek tıkla kurulabilir `Full` ve `ModOnly` ZIP paketleri üretilir.
