# TurkishLocalization (`v1.2.0` — `com.mo4tal.raft.turkish-localization`)

Raft için hem **Windows** hem de **Linux (Proton / Steam Deck)** üzerinde birebir aynı netlikte çalışan kapsamlı **Türkçe dil desteği ve keskin Unicode tipografi motoru**.

## Öne Çıkan Özellikler

- **%100 `I2Languages` Kapsamı (`1.838 / 1.838` Metin Terimi — Toplam `1.840` Sözlük Kaydı):**
  - Ana menü, duraklatma menüsü, dünya kayıt/yükleme/katılma pencereleri ve tüm ayar sekmeleri (Genel, Kontroller, Ses, Grafik) için doğal `sen` üslubunda kısa ve net çeviriler.
  - Tüm oyun içi etkileşim ipuçları, HUD uyarıları, araştırma masası, üretim kategorileri, alıcı/radar, ticaret noktası ve ölüm/bayılma ekranları.
  - Oyundaki tüm eşyalar (`Item/*`), taslaklar, yemek tarifleri, görev eşyaları (`QuestItem/*`), özel mod harita terimi (`Item/SeaChart_Parchment`) ve sal yapı blokları (`Block/*`) için doğal Türkçe **Ad ve Açıklama** çevirileri.
  - Not Defteri (`T`) içindeki Öncü Gözcü kuralları, tüm hikâye adası günlükleri (Radyo Kulesi, Vasagatan, Balboa Adası, Karavan Kasabası, Tangaroa, Varuna Noktası, Temperance, Utopia) ve tüm `660` sesli not/NPC diyalog altyazıları (`Story/*/Voiceline/*`).
- **Çapraz Platform Keskin Türkçe Font Motoru ve `0 B/kare` Önbellekler (`FontFallbackManager`, `I2IntegrationManager`):**
  - `ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü, â, Â, î, Î, û, Û` ve tipografik noktalama işaretlerinde (`’ ‘ “ ” – — …`) asla `□` (kutu) karakteri oluşmaz.
  - Dinamik SDF `TMP_FontAsset` yedeğini `TMP_Settings.fallbackFontAssets`, yüklü tüm TMP font tablolarına ve 3B ahşap/trofe tabelalarına (`TextWriterObject`) bağlar (`Font.CreateDynamicFontFromOSFont` kullanmaz; çıkışta tüm dinamik font ve abonelikleri temizler). Yükseltilen `BestFit` başlıklarında `ComputeAdjustedBestFitMinSize` ile minimum puntoyu `12`'ye çekerek kesilmeyi önler; yükseltilmiş metinleri ve statik slot/sayaç kutularını O(1) önbellekle takip ederek `[Tab]` envanter/sandık açılışlarında tekrarlayan `GetComponentsInParent` çağrılarını ve `0 B/kare` tahsisatı korur.
  - Aktif dil denetimi (`I2IntegrationManager.IsTurkishCurrentlyActive`) ham `mCurrentLanguage` referans eşitliğiyle O(1) önbelleklenir; `TurkishTextCasing` tüm dönüşüm modlarında (`ToUpper`, `ToLower`, `ToUpperFirst`, `ToTitle`) hazır dizelerde sıfır tahsisatla aynı dize referansını döndürür.
- **`CultureInfo` Güvenli `tr-TR` Görünüm Dönüşümü (`TurkishTextCasing`):**
  - Oyun motorunun dahili İngilizce sabit/varlık aramalarını (`"I".ToLower()`) bozmamak için global `CultureInfo.CurrentCulture` **asla** değiştirilmez.
  - Yalnızca kullanıcıya çizilen başlıklarda `i -> İ` ve `ı -> I` dönüşümü uygulanır; `<color=...>` / `<size=...>` etiketleri ve `{[ItemX]}` yer tutucuları korunur.
- **Doğal `I2.Loc` Dil Seçici + Özel Çeviri Desteği:**
  - Oyun içi **Ayarlar -> Genel -> Dil** açılır menüsüne doğrudan `Türkçe` seçeneğini ekler.
  - `Insert` kısayolu (yapılandırılabilir) ile anlık dil geçişi ve `BepInEx/config/TurkishLocalization.overrides.tsv` (veya `.json`) üzerinden özel çeviri geçersiz kılma desteği sunar.
