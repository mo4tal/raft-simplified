# Platform Mimarisi (`ARCHITECTURE.md`)

**Raft Simplified**, Linux (CachyOS / Steam Proton) üzerinde geliştirilip test edilen ve Windows kullanan oyun arkadaşına tek tıkla kurulabilir ZIP paketi olarak dağıtılan **BepInEx 5 + HarmonyX** tabanlı bir Raft mod geliştirme platformudur.

---

## 1. Katmanlı Mimari

```text
┌──────────────────────────────────────────────────────────────────────┐
│ Keşif & Sağlık Katmanı (scripts/inspect-raft.py, scripts/doctor.py)  │
│  • Saf Python ECMA-335 metadata okuyucu + opsiyonel ilspycmd         │
│  • Yerel Raft / Proton / Toolchain sağlık denetimi                   │
├──────────────────────────────────────────────────────────────────────┤
│ Mod Kaynak & Build Katmanı (Directory.Build.props, nuget.config,     │
│                             templates/mod-skeleton/, mods/*)         │
│  • netstandard2.1 hedefi (Raft Unity 2021.3.45f2 ile birebir uyumlu) │
│  • Oyun DLL'leri repo dışından okunur (Private="false")              │
├──────────────────────────────────────────────────────────────────────┤
│ Dağıtım & Eşlik Katmanı (scripts/install-bepinex.py, deploy-local.py,│
│                          pack-windows.py, backup-saves.py)           │
│  • Linux/Proton yerel dağıtım + geri alınabilir BepInEx manifesti    │
│  • Windows arkadaş paketi (.zip + KURULUM-WINDOWS.txt + SHA256SUMS)  │
└──────────────────────────────────────────────────────────────────────┘
```

---

## 2. Dizin Sözleşmesi

- **`mods/`**: Her mod kendi klasöründe (`mods/<ModAdi>/`) bağımsız bir `.csproj` olarak yaşar. Ortak derleme kurallarını kökteki `Directory.Build.props` dosyasından devralır.
- **`templates/mod-skeleton/`**: `scripts/new-mod.py` tarafından kullanılan standart BepInEx 5 + HarmonyX mod şablonu.
- **`scripts/`**: Sıfır dış Python bağımlılıklı yönetim, inceleme, yedekleme, dağıtım ve paketleme araçları.
- **`docs/`**: Gerçek oyun analizi (`GAME-INSPECTION.md`), mimari (`ARCHITECTURE.md`), multiplayer rehberi (`MULTIPLAYER-GUIDE.md`) ve mod fikirleri (`ROADMAP.md`).
- **`cache/`, `dist/`, `backups/`, `decompiled/`**: Tümü `.gitignore` altındadır; üretilen arşivler ve oyun yedekleri Git geçmişine girmez.

---

## 3. Referans ve Derleme Modeli

1. **Oyun DLL'leri asla repoya kopyalanmaz.** `Directory.Build.props`, `RAFT_DIR` ortam değişkeninden (varsayılan `~/.local/share/Steam/steamapps/common/Raft`) `Raft_Data/Managed/*.dll` dosyalarını `Private="false"` olarak referanslar.
2. **NuGet paketleri** (`BepInEx.Core 5.4.21`, `BepInEx.Analyzers 1.0.8`) kökteki `nuget.config` üzerinden `nuget.bepinex.dev` ve `api.nuget.org` kaynaklarından çekilir.
3. **Home kökü temizliği:** `scripts/setup-toolchain.sh --xdg` kullanıldığında `.NET SDK` `~/.local/share/dotnet`, NuGet önbelleği `~/.cache/nuget/packages`, araçlar `~/.local/share/dotnet-tools` altında tutulur; `~` köküne gizli klasör saçılmaz.

---

## 4. Mod Yaşam Döngüsü

1. **Analiz:** `python3 scripts/inspect-raft.py` ile hedef sınıflar ve metodlar doğrulanır.
2. **İskelet:** `make new-mod NAME=<ModAdi>` ile `mods/<ModAdi>/` oluşturulur.
3. **Geliştirme:** `ConfigEntry` tabanlı yapılandırılabilir ayarlar ve güvenli Harmony patch'leri yazılır.
4. **Derleme:** `make build` ile `Release` DLL üretilir.
5. **Yedek & Yerel Test:** `make backup-saves`, `make deploy`, oyun testi ve `BepInEx/LogOutput.log` doğrulaması.
6. **Windows Paketleme:** `make pack-win` ile `dist/` altında arkadaşa gönderilecek doğrulanmış ZIP üretilir.
