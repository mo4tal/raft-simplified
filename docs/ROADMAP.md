# Mod Yol Haritası (`ROADMAP.md`)

Bu belge, **Raft Simplified** platformu üzerinde uygulanan mod koleksiyonunu ve ileride geliştirilmesi planlanan mod fikirlerini takip eder.

---

## Uygulanan Modlar (`v3.2.0` Koleksiyonu — 8 Mod)

### 1. Tam Türkçe Dil Desteği & Dinamik SDF Font Motoru — `TurkishLocalization` (`v1.0.4`) _(Uygulandı)_
- **Durum:** Uygulandı; `130` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/TurkishLocalization](../mods/TurkishLocalization/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.4`):**
  - **Slot / Maliyet Miktar Sayısı Koruması (`LegacyTextFontPolicy` + `FontFallbackManager`):** Dar yuvalardaki (`Slot`, `Hotbar`, `BingoMenuItem`, `ItemCostBox.costLabel`, `BuildingUI_CostBox.label`, `UI_Cost.amount`, `Inventory.draggingText`, `SelectedRecipeBox.craftAmountText`) `UI.Text` bileşenlerinin orijinal bitmap fontu korunarak `Noto*` satır yüksekliği kaynaklı `VerticalWrapMode.Truncate` kırpılması önlenir; metin sığmayan dar kutularda `VerticalWrapMode.Overflow` uygulanıp dil değiştirildiğinde eksiksiz geri yüklenir.
  - **`I2Languages` Tam Çevirisi, Dil Seçici & `Insert` Kısayolu:** `PreloadAllItems` sonrası yeniden yerelleştirme ve `CachedEnabled` / `CachedToggleLanguageKey` önbelleğiyle `0 B/frame` çalışır.

### 2. Saf ADD Varil Ganimeti, Sağ Üst Toast UI & Keskin SDF Arayüz — `BarrelLootBoost` (`v3.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `92` C# xUnit testi (`BarrelUiLayoutMathTests` & `ToastNotificationQueueTests` dâhil) + Python ikili sözleşme testleriyle doğrulandı ([mods/BarrelLootBoost](../mods/BarrelLootBoost/README.md)).
- **Gerçekleştirilen Davranış (`v3.1.1`):**
  - **`BarrelUiLayoutMath` Canlı Ekran Düzeni & `CachedUiOptions`:** `Tab` envanter kartı ve sağ üst Toast yığını `4:3`, `16:10` Steam Deck, `16:9` ve ultra-geniş ekranlarda envanter/sırt çantası/Research panelleri ve `RaftQoL` Sırala butonunu `GetWorldCorners` ile ölçerek sıkıştırılır; `OnDestroy` GPU kaynak temizliği ve `%100 Saf ADD` korundu.

### 3. Kompakt/Saydam RPG × Vanilla Yaratık Can Barı — `MobHealthBar` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `62` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/MobHealthBar](../mods/MobHealthBar/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - `_canvasRect.rect` kenar kırpması (hasar farkı `HitDeltaGroup` dâhil), kompakt `BarOpacity = 0.78`, tek geçişli SDF `Underlay` ve `DestroyIfQuitting` GPU temizliğiyle `0 B/frame` takip (`F6`).

### 4. Hikâye ve Sal Güvenli Çevre Hasadı — `HarvestEverything` (`v1.0.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `93` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/HarvestEverything](../mods/HarvestEverything/README.md)).
- **Gerçekleştirilen Davranış (`v1.0.3`):**
  - `_cachedHarvestMask`, `CachedEnabled`/`CachedHarvestRange`, `autoSize` HUD pill + Y kırpma, `OnDestroy` abonelik temizliği ve sıfır `.rgd` mutasyonu (`F9`).

### 5. Üst HUD Pusulası & Harita Pinleri — `PlayerCompass` (`v1.1.1`) _(Uygulandı)_
- **Durum:** Uygulandı; `38` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/PlayerCompass](../mods/PlayerCompass/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.1`):**
  - `ResolveSafeCompassLayout` ile yan HUD öğelerinin (`SeaChart_MinimapRoot`, `CompactHudBadge`, `TopRightToastStack`) gerçek genişliğini hesaba katan üst-orta SDF pusula ve `SeaChart` pin köprüsü (`F7`).

### 6. Yarı-3D HUD Minimap & Parşömen Deniz Haritası — `SeaChart` (`v1.1.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `25` C# xUnit testi (`MapViewportMath` dâhil) + Python ikili/sözleşme testleriyle doğrulandı ([mods/SeaChart](../mods/SeaChart/README.md)).
- **Gerçekleştirilen Davranış (`v1.1.0`):**
  - **Tam Araştırma Masası & `CraftingMenu` Senkronu:** `ItemInstance_Equipment.slotType` düzeltmesi, `EnsureResearchTableAndCraftingMenuSynced` ve yeşil `BingoMenuItem` tik + yüzde sıralama (`SortMenuItems`) + **`Öğren`** buton senkronu.
  - **Tam Opak `M` Haritası, Yarı-3D Kabartma & Kontrol İzolasyonu:** `%100` opak parşömen kağıdı + ızgara, `nearClipPlane = 1.0f` + `24-bit` derinlik RT + `LayerMasks.MASK_GroundMask*` + `(1 << 0)`, `MouseLook`/`Hotbar`/`Player`/alet giriş izolasyonu ve `MapViewportMath` (`1920×1080` CanvasScaler dönüşümü).

### 7. Bildirim Birleştirici, 2x Zırh Savunması & Envanter Sırala — `RaftQoL` (`v1.3.0`) _(Uygulandı)_
- **Durum:** Uygulandı; `20` C# xUnit testi (`InventoryHeaderLayoutMathTests` dâhil) + Python ikili sözleşme testleriyle doğrulandı ([mods/RaftQoL](../mods/RaftQoL/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.0`):**
  - `InventoryHeaderLayoutMath` ile gerçek kahverengi **"Envanter"** panelini ebeveyn alan, sandık **"Depo"** butonu stiliyle sağ üst başlığa oturan Sırala (`[↓≡]`) butonu (`0 B/frame`, `ReleaseAssets()`), `+N` birleştirme ve `2.0x` zırh savunması.

### 8. Güvenli Envanter & Sandık Yığın Limiti — `StackSizeBoost` (`v1.3.3`) _(Uygulandı)_
- **Durum:** Uygulandı; `44` C# xUnit testi + Python ikili sözleşme testleriyle doğrulandı ([mods/StackSizeBoost](../mods/StackSizeBoost/README.md)).
- **Gerçekleştirilen Davranış (`v1.3.3`):**
  - `CachedEnabled`/`CachedLogModifiedSummary` önbellekli slot senkronizasyonu, `ClearCacheOnQuit` yaşam döngüsü temizliği ve güvenli `2.5x` (`20 → 50`, tavan `250`) istifleme.

---

## Gelecek Mod Fikirleri

1. **Yakın Sandıklara Hızlı İstifleme (`NearbyChestStash`):** Tek tuşla oyuncu çantasındaki malzemeleri sal üzerindeki yakındaki sandıklarda zaten bulunan eşleşen yığınlara otomatik aktarma.
2. **Akıllı Pişirme ve Arıtma Zamanlayıcısı (`CookingTimerHud`):** `CookingStand`, `CookingPot` ve `DrinkingWaterPurifier` istasyonları için kalan pişme/arıtma süresini nişangâh üzerinde hafif SDF etiketle gösterme.
3. **Denizcilik Rüzgâr & Yelken Telemetrisi Genişletmesi:** `SeaChart` ve `PlayerCompass` üzerine yelken verimlilik açısı ve akıntı sürüklenme göstergesi ekleme.
