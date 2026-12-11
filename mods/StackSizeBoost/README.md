# StackSizeBoost

**GUID:** `com.mo4tal.raft.stack-size-boost`  
**Sürüm:** `1.0.0`  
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

- **Oyun İçi Komut:** Sohbete `/stackstats` yazdığınızda yalnızca size çarpanı, güncellenen eşya sayısını ve örnek dönüşümleri (`Plank 20->50` vb.) gösterir.
- **Kayıt & Multiplayer Güvenliği:** `RGD_Slot.itemAmount` `short` (`32767`) sınırı içindedir ve varsayılan tavan `250` ile taşma riski sıfırdır. Host ve Client aynı `.dll` ve `.cfg` ile sorunsuz oynar.
- **Temiz Geri Dönüş:** Mod kaldırıldığında (`KALDIR-WINDOWS.bat` / `--uninstall`) yeni gelen eşyalar otomatik olarak vanilla limitine döner; mevcut `>20` stack'li eşyalar da güvenle kullanılabilir.

## Yapılandırma (`BepInEx/config/com.mo4tal.raft.stack-size-boost.cfg`)

- `[General]`: `Enabled`, `StackMultiplier` (`"2.5"`, nokta veya virgül destekli), `RoundToMultipleOfFive` (`true`), `MaxStackSize` (`250`), `MinimumBoostedStackSize` (`0`), `ExcludeMultiUseItems` (`true`), `LogModifiedSummary` (`true`)
- `[Categories]`: `ResourceMultiplier`, `FoodMultiplier`, `PlaceableMultiplier`, `AmmunitionMultiplier`
- `[Overrides]`: `ExcludedItems` (virgülle ayrılmış istisna eşyaları), `ItemOverrides` (örn. `Plank:100,Plastic:100`)
