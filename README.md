# Raft Simplified

**Raft** (Unity `2021.3.45f2` Mono) için **BepInEx 5 + HarmonyX** tabanlı, **Linux (Steam Proton)** üzerinde geliştirilip **Windows** kullanan oyun arkadaşlarına tek tıkla kurulabilir ZIP olarak dağıtılmak üzere tasarlanmış mod geliştirme platformu ve mod koleksiyonu.

---

## Mevcut Modlar

### `BarrelLootBoost` (`v1.0.0`) — [mods/BarrelLootBoost](mods/BarrelLootBoost/README.md)
Tüm varil çeşitleri (`Pickup_Floating_Barrel`, `Pickup_Floating_Box`, `LandmarkCrate*`) toplandığında (elle toplama, kanca ve toplama ağı dahil) bağımsız kademeli ganimet artışı ve ekstra eşya sağlar:

| Kademe | İhtimal | Çarpan | Pişmiş Sebze | Deri | İlişkili Pişmemiş Et | Metal Ingot | Tahta | Plastik |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Kademe 1** | `%5` | `5x` | `+5` (`Cooked_Potato` / `Cooked_Beet`) | — | — | `+1..2` | `+2` | `+3` |
| **Kademe 2** | `%3` | `7x` | `+5` (`Cooked_Potato` / `Cooked_Beet`) | `+2` (`Leather`) | `+3` (`Raw_GenericMeat`) | `+2..3` | `+3` | `+5` |
| **Kademe 3** | `%1` | `10x` | `+8` (`Cooked_Potato` / `Cooked_Beet`) | `+5` (`Leather`) | `+5` (`Raw_GenericMeat`) | `+5..8` | `+5` | `+8` |

---

## Klasör Yapısı

```text
Raft Simplified/
├── Makefile                    # Tek kelimelik geliştirme ve paketleme komutları
├── RaftSimplified.sln          # .NET çözüm dosyası (modlar + C# testleri)
├── Directory.Build.props       # Tüm modlar için ortak netstandard2.1 + BepInEx 5 build ayarları
├── nuget.config                # BepInEx + resmi NuGet paket kaynakları
├── .github/workflows/ci.yml    # Ubuntu & Windows otomatik C# + Python test hattı
├── docs/                       # Oyun teknik analizi, mimari, multiplayer rehberi, yol haritası
├── mods/                       # BepInEx 5 mod projeleri (`BarrelLootBoost`, `make new-mod NAME=...`)
├── templates/mod-skeleton/     # Yeni mod iskelet şablonları
├── scripts/                    # İnceleme, sağlık kontrolü, yedekleme, dağıtım, Windows paketleme
└── tests/                      # Python platform testleri ve xUnit C# mod çekirdek testleri
```

---

## Hızlı Başlangıç

```bash
# 1. Ortam sağlık durumunu kontrol et
make doctor

# 2. Raft Assembly-CSharp.dll içindeki sınıfları incele (dotnet/ilspycmd gerekmez)
make inspect
make inspect Q="Pickup|Dropper|ItemCollector"
python3 scripts/inspect-raft.py show PickupItem

# 3. Araç zinciri (.NET 8 SDK + ilspycmd, XDG yollarına rootsuz kurulum)
make setup-toolchain

# 4. Modları derle ve tüm testleri (Python + C#) çalıştır
make build
make test

# 5. Yerel Linux/Proton kurulumu ve Windows arkadaş paketi üretimi
make backup-saves
make fetch-bepinex
python3 scripts/install-bepinex.py
make deploy
make pack-win-full   # İlk kurulum (BepInEx 5 + Mod DLL'leri)
make pack-win        # Sonraki mod güncellemeleri (yalnız Mod DLL'leri)
```

> **Linux Steam Başlatma Seçeneği:** `WINEDLLOVERRIDES="winhttp=n,b" %command%` (Windows'ta gerekmez).

---

## Belgeler

- [docs/GAME-INSPECTION.md](docs/GAME-INSPECTION.md) — Yerel Raft kurulumu ve `Assembly-CSharp.dll` sınıf/metod haritası
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — Platform mimarisi ve mod yaşam döngüsü
- [docs/MULTIPLAYER-GUIDE.md](docs/MULTIPLAYER-GUIDE.md) — Linux/Proton + Windows eşzamanlı kurulum ve desync önleme rehberi
- [docs/ROADMAP.md](docs/ROADMAP.md) — Planlanan mod fikirleri
