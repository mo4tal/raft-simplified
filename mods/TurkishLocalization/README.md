# TurkishLocalization (`v1.0.2` — `com.mo4tal.raft.turkish-localization`)

Raft için hem **Windows** hem de **Linux (Proton / Steam Deck)** üzerinde birebir aynı netlikte çalışan kapsamlı **Türkçe dil desteği ve keskin Unicode tipografi motoru**.

## Öne Çıkan Özellikler

- **1.170+ Gerçek Raft `I2.Loc` Terimi:**
  - Ana menü, duraklatma menüsü, dünya kayıt/yükleme/katılma pencereleri ve tüm ayar sekmeleri (Genel, Kontroller, Ses, Grafik).
  - Tüm oyun içi etkileşim ipuçları, HUD uyarıları, araştırma masası, üretim kategorileri, alıcı/radar, ticaret noktası ve ölüm/bayılma ekranları.
  - Oyundaki tüm eşyalar (`Item/*`), taslaklar, yemek tarifleri, görev eşyaları (`QuestItem/*`) ve sal yapı blokları (`Block/*`) için doğal Türkçe **Ad ve Açıklama** çevirileri.
  - Not Defteri (`T`) içindeki Öncü Gözcü kuralları ve tüm hikâye adası günlükleri (Radyo Kulesi, Vasagatan, Balboa, Karavan Kasabası, Tangaroa, Varuna Point, Temperance, Utopia).
- **Çapraz Platform Keskin Türkçe Font Motoru (`FontFallbackManager`):**
  - `ç, ğ, ı, İ, ö, ş, ü, Ç, Ğ, Ö, Ş, Ü` harflerinde asla `□` (kutu) karakteri oluşmaz.
  - Dinamik SDF `TMP_FontAsset` yedeğini `TMP_Settings.fallbackFontAssets` ve yüklü tüm TMP font tablolarına tek seferde bağlar; klasik `UnityEngine.UI.Text` bileşenlerindeki eksik glifli statik fontları O(1) önbellekle keskin vektör fontlara yükseltir (`0 B/kare` tahsisat).
- **`CultureInfo` Güvenli `tr-TR` Görünüm Dönüşümü (`TurkishTextCasing`):**
  - Oyun motorunun dahili İngilizce sabit/varlık aramalarını (`"I".ToLower()`) bozmamak için global `CultureInfo.CurrentCulture` **asla** değiştirilmez.
  - Yalnızca kullanıcıya çizilen başlıklarda `i -> İ` ve `ı -> I` dönüşümü uygulanır; `<color=...>` / `<size=...>` etiketleri ve `{[ItemX]}` yer tutucuları korunur.
- **Doğal `I2.Loc` Dil Seçici + Özel Çeviri Desteği:**
  - Oyun içi **Ayarlar -> Genel -> Dil** açılır menüsüne doğrudan `Türkçe` seçeneğini ekler.
  - `Insert` kısayolu (yapılandırılabilir) ile anlık dil geçişi ve `BepInEx/config/TurkishLocalization.overrides.tsv` (veya `.json`) üzerinden özel çeviri geçersiz kılma desteği sunar.
