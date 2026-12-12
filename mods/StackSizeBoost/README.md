# StackSizeBoost (`v1.3.6`)

**GUID:** `com.mo4tal.raft.stack-size-boost`  
**Sürüm:** `1.3.6`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

## Özellikler

Envanter, hotbar, sırt çantası ve tüm sandıklardaki istiflenebilir (`StackSize > 1`) eşyaların yığın limitini güvenli şekilde artırır; alet, silah, zırh, ekipman, pil, matara, plan ve tarifleri (`StackSize = 1`) **asla** bozmaz.

### Varsayılan Ölçekleme (`2.5x`, 5'in katına yuvarlama, tavan `250`)
| Vanilla Yığın | Yeni Yığın | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `CopperIngot`, `TitaniumIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük yığınlı yiyecek / bileşenler |
| `30` | **`75`** | Yüksek yığınlı ok/mühimmat vb. |
| `1` | **`1`** _(Korunur)_ | Kanca, balta, yay, kask/zırh, sırt çantası, pil, matara, plan (`Blueprint_*`), tarif (`Recipe_*`) |

- **Türkçe Unicode Uyumlu Oyun İçi Komutlar (`v1.3.6`):** `TurkishLocalization` veya dinamik Unicode sohbet fontu aktifken doğal Türkçe karakterlerle (`ç, ğ, ı, İ, ö, ş, ü`), aksi halde kutu (`□`) oluşturmayan temiz okunaklı Türkçe ile geri bildirim verir; örnek eşya ve eldeki eşya adlarında yerelleştirilmiş `DisplayName` önceliklendirilir:
  - `/stackstats`: Aktif yığın çarpanı, güncellenen/taranan eşya sayısı, örnek dönüşümler ve eldeki eşyanın yığın limitini yerel sohbette gösterir.
  - `/stackstats reload`: Yapılandırma dosyasını (`.cfg`) oyundan çıkmadan yeniden yükler ve açık sahne slotlarını anında senkronize eder.
  - `/stackstats help`: Komut özeti gösterir.
- **Hızlı Slot Senkronizasyonu, Sıcak Etiket & Yaşam Döngüsü Koruması (`v1.3.5`–`v1.3.6`):** Klonlanmış `Slot.itemInstance` kopyaları sıfır gereksiz C++ nesne sorgusuyla katalog limitiyle senkronize edilir; `/stackstats` sohbet etiketi vanilla sıcak parşömen rengine (`#E6B86A`) uyarlandı, `CachedEnabled` / `CachedLogModifiedSummary` önbelleği, sohbet prefix'lerinde `O(1)` güvenli çıkış ve `ClearCacheOnQuit` ile bellek temizliği sağlanır. `RaftQoL` oyuncu envanteri sıralama (`Sort`) motoruyla %100 uyumludur.
- **Kayıt & Multiplayer Güvenliği:** `RGD_Slot.itemAmount` `short` (`32767`) sınırı içindedir ve varsayılan tavan `250` ile taşma riski sıfırdır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.stack-size-boost.cfg`)

- `[General]`: `Enabled`, `StackMultiplier` (`"2.5"`, nokta veya virgül destekli), `RoundToMultipleOfFive` (`true`), `MaxStackSize` (`250`), `MinimumBoostedStackSize` (`0`), `ExcludeMultiUseItems` (`true`), `LogModifiedSummary` (`true`)
- `[Categories]`: `ResourceMultiplier`, `FoodMultiplier`, `PlaceableMultiplier`, `AmmunitionMultiplier`
- `[Overrides]`: `ExcludedItems` (virgülle ayrılmış istisna eşyaları), `ItemOverrides` (örn. `Plank:100,Plastic:100`)
