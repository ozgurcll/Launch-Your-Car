# Launch Your Car — UI / Erişilebilirlik / Performans Denetim Raporu

**Tarih:** 2026-12-17 · **Kapsam:** `Assets/Scripts/UI`, `ProjectSettings`, `GameFeelConfigSO` (kod seviyesinde inceleme; cihazda test edilmedi)
**Skor: 9/20 (Zayıf)** · P0: 0 · P1: 4 · P2: 4 · P3: 2

| # | Boyut | Skor | Ana bulgu |
|---|---|---|---|
| 1 | Erişilebilirlik | 1/4 | Ayarlar tanımlı ama kullanılmıyor; renk tek başına bilgi taşıyor |
| 2 | Performans | 2/4 | Hedef kare hızı set edilmemiş (muhtemelen 30 fps) |
| 3 | Görünüm / Tema | 2/4 | ~15 yerde sabit renk |
| 4 | Platform Uyumu | 2/4 | Safe area ve dikey kilit doğru; Android Geri tuşu bulunamadı |
| 5 | Uyarlanabilirlik | 2/4 | Yalnızca dikey (oyun için uygun); tablet/katlanabilir doğrulanmadı |

---

## P1 — Yayından önce düzeltilmeli

### 1. Erişilebilirlik ayarları kullanılmıyor
- **Yer:** `Assets/Scripts/Data/GameFeelConfigSO.cs` satır 72–74 (`defaultScreenShakeStrength`, `defaultReduceFlashing`, `maxFlashesPerSecond`)
- **Sorun:** Bu alanları `Assets/Scripts` içinde okuyan hiçbir kod yok. Kamera sarsıntısı, starburst, hit-stop ve slow-mo azaltılamıyor. `PauseModalView` yalnızca Ses ve Haptik toggle'ı içeriyor.
- **Etki:** Vestibüler hassasiyeti veya ışığa duyarlılığı olan oyuncular için rahatsız edici / riskli.
- **Çözüm:**
  1. Ayarlar (veya Pause) paneline şunları ekle: **Hareketi Azalt**, **Ekran Sarsıntısı (0–100%)**, **Yanıp Sönmeyi Azalt**.
  2. Değerleri `PlayerPrefs` veya mevcut Save sistemiyle kalıcı yap.
  3. Kamera sarsıntısı (trauma), starburst, flaş efektleri ve slow-mo kodu bu değerleri okusun. `maxFlashesPerSecond` gerçekten uygulansın.
  4. İlk açılışta varsayılanı işletim sistemi ayarından al (iOS Reduce Motion / Android Remove animations).
- **Kabul kriteri:** Hareketi Azalt açıkken sarsıntı, starburst ve slow-mo devre dışı; flaş azaltma açıkken saniyede en fazla 3 flaş.

### 2. Hedef kare hızı ayarlanmamış
- **Yer:** `Application.targetFrameRate` hiçbir script'te yok; `ProjectSettings/QualitySettings.asset` içinde `vSyncCount: 0`.
- **Sorun:** Unity mobilde bu durumda varsayılan 30 fps olur.
- **Etki:** Oyunun çekirdeği 3.75 sn'lik zamanlama kadranı. 30 fps'de ibre hassasiyeti ve hissiyat belirgin düşer.
- **Çözüm:** Açılışta (ör. `GameStateMachine` Awake) `Application.targetFrameRate = 60` set et. Destekleyen cihazlarda 120 seçeneği ve "pil tasarrufu (30)" seçeneği sun.
- **Kabul kriteri:** Orta seviye cihazda Profiler'da kararlı 60 fps; sarsıntı/VFX yoğun anlarda düşüş yok.

### 3. Durum bilgisi yalnızca renkle veriliyor
- **Yer:** `ChargeHUDView.cs` satır 46–48 (kademe renkleri), `DrivingHUDView.cs` satır 28–30 (yakıt yüksek/orta/düşük).
- **Sorun:** Yeşil bölge ve kırmızı limit bölgesi, yakıt seviyesi ve kademe barları renkle ayrışıyor. `x1.25 / x1.5 / x2.0` rozeti kademeyi sayısal veriyor, ama bölge ve yakıt ayrımı hâlâ renge bağlı.
- **Etki:** Kırmızı-yeşil renk körlüğü olan oyuncular (erkeklerin ~%8'i) kadranı ve yakıtı güvenle okuyamaz.
- **Çözüm:** Her duruma ikinci bir kanal ekle: kırmızı limit bölgesine çizgi deseni, yakıt düşükken uyarı ikonu/titreşim, kademe barlarına 1/2/3 işareti. İsteğe bağlı **Renk Körü Paleti** ayarı ekle.
- **Kabul kriteri:** Ekran görüntüsü gri tonlamaya çevrildiğinde bile tüm durumlar ayırt edilebilir.

### 4. Yerelleştirme altyapısı yok
- **Yer:** Metinler kodda birleştiriliyor, ör. `UIRootController.cs:300` (`$"{label} +{bonusCoins}"`), `SkillTreeView.cs:701` (`REBIRTH P…`), `ResultsModalView.cs:249`.
- **Sorun:** Dil sabit ve cümle birleştirme diğer dillerde bozulur.
- **Çözüm:** Unity **Localization** paketi + String Table kullan. Metinleri `{0}` / Smart String parametreli anahtarlara taşı. **Önce ürün kararı:** hangi diller (TR/EN/…) çıkacak? Bu kararı verene kadar yalnızca altyapıyı kur.
- **Kabul kriteri:** Koda gömülü oyuncu metni kalmaması; dil değişimi çalışma anında yansıyor.

---

## P2 — Sonraki turda

### 5. Sabit renkler
- **Yer:** `SkillTreeView.cs:111-115`, `GarageCarShopView.cs:142-143`, `HexNodeView.cs:167`, `HexLineView.cs:54`, `ChargeHUDView.cs:46-48`, `DrivingHUDView.cs:28-30` vb. (~15 yer)
- **Çözüm:** Tek bir `UIPaletteSO` ScriptableObject oluştur, tüm view'lar renkleri buradan okusun. Böylece renk körü paleti (madde 3) tek yerden eklenir. Oyun dengesi sayıları zaten veri odaklı; görsel değerler de öyle olsun.

### 6. Her view'da `Update()`
- **Yer:** 14 UI script'inin hepsi (`SkillTreeView`, `HexNodeView`, `UIRootController`, `ResultsModalView` vb.)
- **Sorun:** `ChargeHUDView.Update` yalnızca animasyon varken iş yapıyor (iyi). Diğerlerinin gizliyken de iş yapıp yapmadığı doğrulanmadı.
- **Çözüm:** Gizli/pasif view'larda `enabled = false` yap; animasyonları gerektiğinde başlat (coroutine/tween). Profiler ile ölç, tahminle değil.

### 7. Dokunma hedefleri doğrulanmadı
- **Sorun:** Butonlar prefab tabanlı; `HexNode`, Pause ikonu ve toggle'lar için minimum **44 pt (iOS) / 48 dp (Android)** ve 8 dp aralık garanti edilmiyor.
- **Çözüm:** Küçük görselli kontrollere görseli büyütmeden hit-area (transparan Raycast Graphic) ekle. Gerçek cihazda tek başparmakla test et.

### 8. Yazı boyutu sistem ayarını yok sayıyor
- **Sorun:** TextMeshPro metinleri sabit boyutlu.
- **Çözüm:** Oyun içi **Yazı Boyutu** seçeneği (ör. %100/%125/%150) ekle; Garage ve Results'ta taşma/kırpılma olmadığını doğrula (Auto Size + min/max).

---

## P3 — Zaman kalırsa
- **Android Geri tuşu:** UI'da Geri/Escape yönetimi bulunamadı. Geri → Pause aç / açık modalı kapat; Garaj'da ise çıkış onayı.
- **Tablet / katlanabilir:** `CanvasScaler` ayarlarını geniş en-boy oranlarında test et; dikey kilit kalsın, kenarlarda boşluk/arka plan dolgusu kontrol et.

---

## İyi çalışanlar (korunmalı)
- `SafeAreaFitter` HUD ve Overlay canvas'larına bağlı; çentik ve ana ekran göstergesi doğru işleniyor.
- Dikey kilit hem kodda (`GameStateMachine.cs:37`) hem `ProjectSettings`'te tutarlı.
- Hit-stop ve flaş koruma sınırları config'de tanımlı (`maxHitStopDurationSec`, `maxFlashesPerSecond`).
- UI animasyonları `Time.unscaledDeltaTime` kullanıyor; slow-mo'dan etkilenmiyor.

## Önerilen uygulama sırası
1. Kare hızı (madde 2) — küçük iş, büyük etki
2. Erişilebilirlik ayarları + Geri tuşu (madde 1, P3 Geri)
3. Palet SO + renk körü desteği (madde 5, 3)
4. Yerelleştirme (madde 4) — dil kararından sonra
5. Dokunma hedefleri, yazı boyutu, `Update()` temizliği (madde 7, 8, 6)
6. Tablet/katlanabilir testi ve son cila

> **Not:** Bu rapor kod incelemesine dayanır; frame rate, dokunma hedefi ve tablet maddeleri gerçek cihazda ölçülerek doğrulanmalıdır. Düzeltmelerden sonra `/impeccable audit` tekrar çalıştırılarak skor yeniden hesaplanabilir.
