# StackSizeBoost (`v1.2.0`)

**GUID:** `com.mo4tal.raft.stack-size-boost`  
**Sürüm:** `1.2.0`  
**Hedef:** Raft (`netstandard2.1`, BepInEx 5 + HarmonyX)

## Özellikler

Envanter, hotbar, sırt çantası ve tüm sandıklardaki istiflenebilir (`StackSize > 1`) eşyaların yığın limitini güvenli şekilde artırır; alet, silah, zırh, ekipman, pil, matara, plan ve tarifleri (`StackSize = 1`) **asla** bozmaz.

### Varsayılan Ölçekleme (`2.5x`, 5'in katına yuvarlama, tavan `250`)
| Vanilla Stack | Yeni Stack | Örnek Eşyalar |
| :---: | :---: | :--- |
| `20` | **`50`** | `Plank`, `Plastic`, `Scrap`, `Thatch`, `Stone`, `MetalIngot`, `CopperIngot`, `TitaniumIngot`, `Cooked_Potato` |
| `10` | **`25`** | İkinci kademe yiyecek ve yardımcı malzemeler |
| `5` | **`15`** | Küçük stack'li yiyecek / bileşenler |
| `30` | **`75`** | Yüksek stack'li ok/mühimmat vb. |
| `1` | **`1`** _(Korunur)_ | Kanca, balta, yay, kask/zırh, sırt çantası, pil, matara, plan (`Blueprint_*`), tarif (`Recipe_*`) |

- **ASCII Türkçe Oyun İçi Komutlar (`v1.2.0`):** Raft'ın sohbet fontunda kutu (`□`) karakter oluşmaması için tüm oyun içi geri bildirimler temiz İngilizce alfabeli Türkçe ile yazılır:
  - `/stackstats`: Aktif çarpan, güncellenen/taranan eşya sayısı, örnek dönüşümler ve elinizdeki aktif hotbar eşyasının stack limitini yerel sohbette gösterir.
  - `/stackstats reload`: Yapılandırma dosyasını (`.cfg`) oyundan çıkmadan yeniden yükler, tüm katalog ve açık sahne slotlarını anında senkronize eder.
- **Canlı Slot Senkronizasyonu & Yaşam Döngüsü Koruması:** Klonlanmış `Slot.itemInstance` kopyaları (`SetItem` ve kayıt yükleme dahil) katalog limitiyle anlık senkronize edilir; `RaftQoL` oyuncu envanteri sıralama (`Sort`) motoruyla %100 uyumludur.
- **Kayıt & Multiplayer Güvenliği:** `RGD_Slot.itemAmount` `short` (`32767`) sınırı içindedir ve varsayılan tavan `250` ile taşma riski sıfırdır.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.stack-size-boost.cfg`)

- `[General]`: `Enabled`, `StackMultiplier` (`"2.5"`, nokta veya virgül destekli), `RoundToMultipleOfFive` (`true`), `MaxStackSize` (`250`), `MinimumBoostedStackSize` (`0`), `ExcludeMultiUseItems` (`true`), `LogModifiedSummary` (`true`)
- `[Categories]`: `ResourceMultiplier`, `FoodMultiplier`, `PlaceableMultiplier`, `AmmunitionMultiplier`
- `[Overrides]`: `ExcludedItems` (virgülle ayrılmış istisna eşyaları), `ItemOverrides` (örn. `Plank:100,Plastic:100`)
