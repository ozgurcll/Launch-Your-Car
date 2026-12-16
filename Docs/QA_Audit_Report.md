# Launch Your Car — QA & Technical Audit Raporu

**Tarih:** 2026-12-15  
**Denetim Türü:** Read-Only Teknik, Mimari, UI/UX, Sahne/Prefab ve Tasarım Tutarlılığı Denetimi  
**Kapsam:** `Assets/Scripts/**`, `Assets/Scenes/MainGame.unity`, `Assets/Art/Prefabs/**`, `Assets/ScriptableObjects/**`, `ProjectSettings/**`, `Docs/GDD_MVP.md`, `Docs/UI_Spec.md`, `Docs/ArtBible.md`

---

## 1. Özet Tablo

| Öncelik | Adet | Durum |
|---|---|---|
| **Kritik (K)** | 5 | Çekirdek döngüyü veya görsel/etkileşim bütünlüğünü doğrudan kırar — **Release Blocker** |
| **Yüksek (Y)** | 9 | Ekonomi/veri kaybı, state desenkronizasyonu, mobil girdi ve ekran oranı çakışmaları |
| **Orta (O)** | 7 | Mobil performans darboğazları, kayıt güvenliği, zaman ölçeği ve kamera akışı |
| **Düşük (D)** | 4 | Build temizliği, cilalama, ölü kod ve küçük GC/hijyen iyileştirmeleri |

> **Pozitif Bulgu:** Tüm 16 runtime scriptte `OnEnable` / `OnDisable` event abonelik dengesi (`+=` / `-=` ve `AddListener` / `RemoveListener`) eksiksiz korunmuştur. ScriptableObject event channel mimarisi temiz kurulmuştur.

---

## 2. Birim Bazlı Sorumluluk Dağılımı (Kim Neyi Çözecek?)

### 2.1 Game Designer (Tasarım Kararları — Önce Netleştirilmeli)
Geliştirme başlamadan önce aşağıdaki **tasarım çelişkileri** karara bağlanıp `Docs/GDD_MVP.md` güncellenmelidir:

| ID | Karar / Görev | Etkilenen Birimler |
|---|---|---|
| **Y-4** | `1000 m` sınırında hem Milestone (`+250`) hem Desert ilk giriş (`+250`) çakışıyor (toplam `+500`). Tek ödül mü (`250`), çift ödül mü (`500`) netleştirilmeli. | Unity Dev |
| **Y-5 (Nitro Lv.0)** | GDD §4.2 formülü `1 + floor(lvl/3)` Lv.0'da `1` şarj verir; kod `lvl == 0` için `0` şarj veriyor. Oyuncu ilk turda nitro kullanabilmeli mi, yoksa 200 coinle ekipmanı açınca mı başlamalı? | Unity Dev, UI/UX |
| **K-2 (Kural)** | `RollOut` fazında `fuel_can` alınırsa motor yeniden çalışıp `Driving`'e mi dönmeli, yoksa Roll-Out'ta pickup alınmamalı mı? | Unity Dev |
| **Y-3 (Kural)** | Ödüllü reklam (`+5s Extra Fuel`) mevcut yakıtla birlikte `_maxFuel` üstüne taşabilmeli mi? | Unity Dev |
| **Y-5 (Refill & Launcher)** | Sürüş ortasında `Nitro Refill` UX'i (onaysız tek dokunuş vs başka akış) ve `launch_station` objesinde `3-2-1` geri sayımın MVP'de kalıp kalmayacağı onaylanmalı. | UI/UX, Unity Dev |

---

### 2.2 Unity Developer (Gameplay, Sistemler, Sahne/Kod)
En yüksek teknik düzeltme yükü bu birimdedir:

| ID | Öncelik | Görev Özeti | Hedef Dosyalar |
|---|---|---|---|
| **K-1** | Kritik | `MainGameSetupUtility.BuildAndWireUI()` içindeki çift UI prefab üretimini kaldır; `PF_UI_CanvasRoot` içindeki mevcut nested ekranları bağla ve hayalet `HUD_Driving` kopyasını temizle. | `Assets/Scripts/Editor/MainGameSetupUtility.cs`, `Assets/Scenes/MainGame.unity` |
| **K-2** | Kritik | `CarController.AddFuel()` içinde `RollOut` fazında yakıt eklendiğinde `ResumeDrivingFromRollOut()` çağırarak kalıcı soft-lock'u çöz. | `Assets/Scripts/Vehicle/CarController.cs` |
| **K-3** | Kritik | `ChargeHUDView.ConfigureZonesFromStats()` içinde yay döndürmeyi kaldır (`green.fillAmount = 1f - greenMin`, `red.fillAmount = 1f - greenMax`); `needleRoot` bağlantısını `IMG_Needle` objesine yönlendir. | `Assets/Scripts/UI/ChargeHUDView.cs`, `Assets/Scripts/Editor/MainGameSetupUtility.cs` |
| **K-4** | Kritik | Garaj'dan Ayarlar açılabilmesi için `SettingsRequested` / bağlam duyarlı modal akışı ekle (`GameStateMachine.SetPaused` şu an Garage'da reddediyor). | `Assets/Scripts/Core/GameStateMachine.cs`, `Assets/Scripts/UI/GarageView.cs`, `Assets/Scripts/UI/PauseModalView.cs` |
| **K-5** | Kritik | `TierPopup` kontrolünü `ChargeHUDView`'dan ayırıp `Canvas_Overlay` / `UIRootController` altında 0.85 sn görünür kalacak şekilde taşı. | `Assets/Scripts/UI/ChargeHUDView.cs`, `Assets/Scripts/UI/UIRootController.cs` |
| **Y-1** | Yüksek | `RunEconomyTracker`'da kilometre taşı ve bölge ödüllerini tur bitmeden `SaveData`'ya kilitleme; `_pending` listesiyle yalnızca `FinalizeRun()` anında işle (veya anında cüzdana yatır + kaydet). | `Assets/Scripts/Economy/RunEconomyTracker.cs` |
| **Y-2** | Yüksek | `DrivingHUDView.OnEnable()` içinde mesafe, yakıt, nitro şarj/aktiflik durumunu sıfırla ve mevcut araç/ekonomi verisinden senkronize et. | `Assets/Scripts/UI/DrivingHUDView.cs`, `Assets/Scripts/Vehicle/CarController.cs` |
| **Y-3** | Yüksek | Reklam için Pause modalı açmayan ayrı `SetAdPaused(bool)` ekle; `ShowRewardedAd` callback'lerinde `this == null` ve aktif faz kontrolü yap; reklam yakıtı kırpılmasını düzelt. | `Assets/Scripts/Vehicle/CarController.cs`, `Assets/Scripts/Core/GameStateMachine.cs` |
| **Y-4** | Yüksek | `UIRootController`'a Toast kuyruğu (Queue) ekle (aynı karede gelen Milestone + Zone toast'ları birbirini ezmesin). | `Assets/Scripts/UI/UIRootController.cs` |
| **Y-5** | Yüksek | `UpgradeCardView` içine efekt etiketi (`+0.8s`, `+8%` — yüzde çarpımı düzeltilerek) ekle; `DrivingHUDView`'a `NitroCooldownUpdated` aboneliği, `ChargeHUDView`'a Pause butonu, `ResultsModalView`'a `BestRow` ekle; localization altyapısı kur. | `UpgradeCardView.cs`, `UpgradeCatalogSO.cs`, `DrivingHUDView.cs`, `ChargeHUDView.cs`, `ResultsModalView.cs` |
| **Y-6** | Yüksek | `UIRootController.TriggerQuickFadeIn()` içinde `screenFadeImage.gameObject.SetActive(true)` (bitince `false`) ekle; `HoldToConfirmButton.progressFillImage` ve `DistanceSignView.distanceLabel` bağlantılarını tamamla. | `UIRootController.cs`, `MainGameSetupUtility.cs` |
| **Y-7** | Yüksek | `ProjectSettings.asset` içinde Default Orientation'ı `Portrait` olarak kilitle (`allowedAutorotateToLandscape* = 0`). | `ProjectSettings/ProjectSettings.asset` |
| **Y-8** | Yüksek | `GameplayInputReader`'da sürükleme/swipe eşiklerini `Screen.width`/`Screen.dpi` ile normalize et; çift dokunuşa mesafe + kısa dokunuş filtresi ekle; `IsPointerOverGameObject` mobil doğrulaması ve `OnApplicationPause` state sıfırlaması yap. | `Assets/Scripts/Input/GameplayInputReader.cs` |
| **Y-9** | Yüksek | `ZoneTracker.HandleDistanceChanged` içinde yalnızca `Driving`/`RollOut` fazındayken (veya `meters > 0`) `ZoneEntered` yayınla. | `Assets/Scripts/World/ZoneTracker.cs` |
| **O-1** | Orta | `DrivingHUDView.Update()` içinde her kare `localScale`/`color` yazımını durdur (yalnızca değişimde/animasyonda yaz; nitro nabzını ikon üstünde yap ki `UIButtonFeedback` ezilmesin). | `Assets/Scripts/UI/DrivingHUDView.cs` |
| **O-2** | Orta | `WorldInteractable`'da statik objelerde `enabled = false` yaparak boş `Update()` çağrılarını kaldır; `farClipPlane` ile `visibleChunksAhead` değerlerini hizala. | `Assets/Scripts/World/WorldInteractable.cs`, `Assets/Scenes/MainGame.unity` |
| **O-3** | Orta | `Time.timeScale` yönetimini tek merkezde topla; `FollowCameraController` Pause sırasında durmalı ve `Garage`/`Charging` geçişinde araca anında snap etmeli. | `FollowCameraController.cs`, `GameStateMachine.cs` |
| **O-4** | Orta | `JsonSaveService`'i `File.Replace` / `.bak` kurtarmalı gerçek atomik yapıya geçir; `SaveData` listelerine null-coalescing ekle. | `JsonSaveService.cs`, `SaveData.cs` |
| **O-5** | Orta | `HoldToConfirmButton`'a `Time.timeScale <= 0f` iptali ve `_activePointerId` takibi ekle. | `Assets/Scripts/UI/HoldToConfirmButton.cs` |
| **O-6** | Orta | `WorldChunkSpawner` başlangıçtaki çift `ResetTrack()` ve `Garage → Charging` gereksiz pist yenilemesini kaldır; `ChunkDefinitionSO.LengthMeters` değerini oku. | `Assets/Scripts/World/WorldChunkSpawner.cs` |
| **O-7** | Orta | `ChargeController`'da `step = Mathf.Min(dt, _timeRemaining)` ile lag şişmesini önle; null config için `Debug.LogError` + fallback ekle. | `Assets/Scripts/Gameplay/ChargeController.cs` |
| **D-1..D-4** | Düşük | `EditorBuildSettings.asset`'ten eksik `SampleScene.unity` kaydını sil; Android Back/Escape tuşunu bağla; `GameObjectPool` Editor `collectionCheck` aç; `GarageView` çift `RefreshCards` ve string alloc (`SetText`) temizliği yap. | `EditorBuildSettings.asset`, `PauseModalView.cs`, `GameObjectPool.cs`, `GarageView.cs`, `ResultsModalView.cs`, `DrivingHUDView.cs`, `ChargeHUDView.cs` |

---

### 2.3 UI/UX Designer (Doküman & Akış Hizalaması)

| ID | Öncelik | Görev Özeti | Hedef Dosyalar |
|---|---|---|---|
| **Y-5** | Yüksek | `Docs/UI_Spec.md` §5.1'deki çelişkiyi düzelt: Ödüllü Reklam (`Extra Fuel`) GDD §4.4 & §8'e göre MVP kapsamındadır, yerleşim ve durum kurallarını speke ekle. | `Docs/UI_Spec.md` |
| **Y-5 / K-4** | Yüksek | Garaj Ayarlar akışı (Pause modalından farkı), `Nitro Refill` onay/görünüm kuralı, Sürüş HUD'ında `CoinBadge` kalacak mı kalkacak mı (Art Bible A7 vs mevcut prefab) kararlarını dokümante et. | `Docs/UI_Spec.md` |
| **Y-5 (Lokalizasyon)** | Orta | Tüm UI sabit metinleri için TR/EN anahtar tablosunu çıkar (`END RUN HERE` kuralı dahil). | `Docs/UI_Spec.md` |

---

### 2.4 UI Artist / Technical UI (Prefab, Yerleşim, Atlas)

| ID | Öncelik | Görev Özeti | Hedef Dosyalar |
|---|---|---|---|
| **K-1** | Kritik | `PF_UI_CanvasRoot.prefab` içindeki ekran hiyerarşisini Developer ile tek kaynak olacak şekilde sadeleştir (`HUD_Driving` varsayılan kapalı). | `Assets/Art/Prefabs/UI/PF_UI_CanvasRoot.prefab` |
| **K-5** | Kritik | `TierPopup` yapısını `PF_HUD_Charge` içinden `Canvas_Overlay` altına taşı. | `PF_HUD_Charge.prefab`, `PF_UI_CanvasRoot.prefab` |
| **Y-6** | Yüksek | `BTN_EndRunHere` içine 0.4s basılı-tut dolum görseli (`IMG_HoldProgress`, Filled) ekle. | `Assets/Art/Prefabs/UI/PF_HUD_Driving.prefab` |
| **Y-7** | Yüksek | **Aspect Ratio düzeltmeleri:** `PF_Screen_Garage/TopBar` (20:9 & 21:9'da `CoinBadge`–`BestBadge` 18px çakışması), `PF_HUD_Driving` (`CoinBadge`–`TXT_Distance` 69px çakışması & `BTN_Nitro`/`BTN_NitroRefill` çakışması), `PF_Modal_Results/Panel_Results` (3:4 iPad/Foldable dikey taşma ve 21:9 yan boşluk); tüm `21–28px` metinleri `≥30px` yap. | `PF_Screen_Garage.prefab`, `PF_HUD_Driving.prefab`, `PF_Modal_Results.prefab` |
| **Y-5 (Eksik UI)** | Yüksek | `PF_HUD_Charge`'a `BTN_Pause`, `PF_HUD_Driving/BTN_Nitro`'ya `IMG_CooldownFill` (Radial360), `PF_Modal_Results`'a `BestRow`, `PF_Screen_Garage`'a `TabBar` (`GELİŞTİR`/`EKİPMAN`) ekle. | İlgili UI Prefabları |
| **O-1** | Orta | `IMG_FuelFill`, `IMG_FuelCan` ve `VFX_GreenZoneGlow` objelerini `Static_Layer`'dan `Dynamic_SubCanvas`'a taşı. `UI_Common`, `UI_Icons`, `VFX_Sprites` Sprite Atlaslarını oluştur. | `PF_HUD_Driving.prefab`, `PF_HUD_Charge.prefab`, `Assets/Art/UI/` |
| **D-2 / D-3** | Düşük | `PF_Modal_Pause` toggle'larını kayan knob + renk değiştiren track (`#39D353`/`#333C4A`) yapısına geçir; `Toast_Banner`'ı `SafeArea` içine ve proje outline fontuyla prefablaştır. | `PF_Modal_Pause.prefab`, `PF_UI_CanvasRoot.prefab` |

---

### 2.5 3D / 2D Artist & Technical Art (Dünya, VFX, Render)

| ID | Öncelik | Görev Özeti | Hedef Dosyalar |
|---|---|---|---|
| **Y-6** | Yüksek | `PF_DistanceSign.prefab` içine tabela yüzeyine hizalı world-space `TextMeshPro` alt objesi ekle ve `DistanceSignView.distanceLabel`'a bağla. | `Assets/Art/Prefabs/World/PF_DistanceSign.prefab` |
| **Y-5 (VFX)** | Orta | `crate` kırılma partikülü, nitro alevi, egzoz dumanı, iniş tozu ve yeni rekor konfeti VFX'lerini (havuzlu, mobil bütçeli) ekle; `wall_low` çarpışma tepkisini (havaya uçmak yerine sabit/sarsıntılı) düzenle. | `Assets/Art/Prefabs/World/`, `Assets/Art/Prefabs/Vehicle/` |
| **O-2** | Orta | `Mobile_RPAsset.asset` içinde mobilde kullanılmayan `m_MainLightShadowsSupported` ve `m_SupportsHDR` ayarlarını Art Bible §3 & GDD §6'ya göre kapat. | `Assets/Settings/Mobile_RPAsset.asset` |
| **D-4** | Düşük | `ArtBible.md` §10 Audit A1–A4 kalemlerini (palet atlası magenta temizliği, su doygunluğu) tamamla. | `Assets/Art/Textures/TEX_PaletteAtlas.png`, `Assets/Art/Materials/MAT_Water_Stylized.mat` |

---

### 2.6 Audio & Haptics (Ses Tasarımı & Entegrasyon)

| ID | Öncelik | Görev Özeti | Hedef Dosyalar |
|---|---|---|---|
| **Y-5** | Yüksek | `SaveData.soundEnabled` ve `SaveData.hapticsEnabled` değerlerini dinleyen `AudioManager` ve `HapticsService` sistemlerini kur. GDD §2 & §6 SFX listesi: şarj motor devri (pitch ↑) + rev-limiter, fırlatma, nitro sonic, coin zincir pitch, yakıt ding, engel çarpma, iniş, motor sönme, sonuç sayacı tık sesi, UI buton tık sesi. | `Assets/Scripts/Audio/` (yeni), `Assets/Audio/` (yeni) |

---

## 3. Önerilen Uygulama Sırası (Bağımlılık Planı)

```mermaid
flowchart LR
    A["1. Game Designer + UI/UX\n(Y-4, Y-5, K-2, Y-3 kararları)"] --> B["2. UI Artist + Unity Dev\n(K-1..K-5 Kritik Blockerlar)"]
    B --> C["3. Unity Dev + UI Artist + Tech Art\n(Y-1..Y-9 Yüksek + Prefab/Aspect)"]
    C --> D["4. Performans + Audio/VFX + QA\n(O-1..D-4 + E-01..E-13 Regresyon)"]
```

---

## 4. Bulguların Detaylı Listesi

### Kritik (K-1 – K-5)
- **K-1 (Çift UI / Hayalet HUD_Driving):** `PF_UI_CanvasRoot.prefab` zaten 5 nested ekran içeriyor (`HUD_Driving` aktif); `MainGameSetupUtility.cs` (L750–767) ikinci kez instantiate ediyor. Hayalet `HUD_Driving` her fazda ekranda kalıyor.
- **K-2 (Roll-Out `fuel_can` Soft-Lock):** `CarController.AddFuel()` (L589–597) Roll-Out fazında yakıt ekleyince `ResumeDrivingFromRollOut()` çağırmıyor; araç 0 m/s'de duruyor, yakıt azalmıyor ve tur bitmiyor.
- **K-3 (Şarj Kadranı Kırık):** `ChargeHUDView.cs` (L64–85) `(0.5, 0.5)` pivotlu `fillClockwise=0` yayları `-99°/-135°` döndürüp koparıyor; `needleRoot` `IMG_Needle` (`0.5, 0.125`) yerine `Needle_Root` (`0.5, 0.5`) objesine bağlı.
- **K-4 (Garaj Settings Ölü Buton):** `GarageView.cs` (L136–139) `RaisePause()` çağırıyor; `GameStateMachine.SetPaused()` (L119–124) `Garage` fazında direkt `return` ediyor.
- **K-5 (Tier Popup 0 Kare):** `LaunchExecuted` aynı karede `GamePhase.Driving`'e geçip `chargeHud.SetActive(false)` yaptığı için `TierPopup` hiç görünmüyor.

### Yüksek (Y-1 – Y-9)
- **Y-1:** `RunEconomyTracker.cs` (L94–118) milestone/zone kilidini anında `SaveData`'ya yazıyor; Pause→Restart/Garage yapılınca ödül coin'i yanıyor ama kilit kalıcı oluyor.
- **Y-2:** `DrivingHUDView.cs` (L62–103) `ResetForRun` sırasında inaktif olduğu için mesafe/yakıt/nitro eventlerini kaçırıyor.
- **Y-3:** `CarController.TryRequestExtraFuelAd()` (L477–512) normal `SetPaused(true)` ile Pause modalını açıyor, async callback'te yaşam/faz kontrolü yok, `AddFuel` reklam yakıtını `_maxFuel` ile kırpıyor.
- **Y-4:** `1000 m`'de hem Milestone (`+250`) hem Desert (`+250`) ödeniyor ve iki Toast aynı karede çakışıyor.
- **Y-5:** GDD ↔ UI Spec ↔ Kod çelişkileri (Extra Fuel kapsam hatası, sıfır Audio/Haptics, Nitro Lv.0=0, eksik efekt etiketleri, Charge Pause, NitroCooldownFill, Results BestRow, Garage TabBar, Localization).
- **Y-6:** `PF_DistanceSign.prefab` (`distanceLabel = null` & TMP yok), `HoldToConfirmButton.progressFillImage = null`, `IMG_ScreenFade` inaktif kaldığı için fade çalışmıyor.
- **Y-7:** Aspect ratio çakışmaları (`TopBar` 18px, `DrivingHUD` 69px, `BTN_Nitro/Refill` üst üste, `Panel_Results` Foldable/iPad taşması, <30px fontlar, `ProjectSettings` AutoRotation açık).
- **Y-8:** `GameplayInputReader.cs` çözünürlükten bağımsız ham piksel eşikleri, mesafe kontrolsüz çift dokunuş nitrosu, UI üstü kaydırma engeli, `InputSystemUIInputModule` touch ID riski.
- **Y-9:** `ZoneTracker.cs` (L46–72) Çöl/Kar sonrası yeni turda event sırasına bağlı olarak `Sunny Meadow` banner'ını hatalı tetikliyor.

### Orta (O-1 – O-7) & Düşük (D-1 – D-4)
- **O-1:** Static/Dynamic Canvas ayrımı ihlali + `DrivingHUDView.Update()` her kare scale/color yazımı + `UIButtonFeedback` ezilmesi + Sprite Atlas eksikliği.
- **O-2:** Tüm `WorldInteractable` nesnelerinde boş `Update()` + `farClipPlane (280)` vs `visibleChunksAhead (400m)` + `Mobile_RPAsset` gölge/HDR açık.
- **O-3:** Çift `Time.timeScale` sahibi + kamera Pause'da hareket ediyor + tur sıfırlanınca 2500m geri uçuyor.
- **O-4:** `JsonSaveService` delete-before-move veri kaybı riski + `.tmp`/`.bak` kurtarma eksikliği + `SaveData` null-list riski.
- **O-5:** `HoldToConfirmButton` Pause sırasında dolmaya devam ediyor + multi-touch pointer ID kontrolü yok.
- **O-6:** `WorldChunkSpawner` açılışta 2x ve Garaj→Şarj'da 1x gereksiz `ResetTrack()`.
- **O-7:** `ChargeController` lag spike'ında `greenTime` şişmesi + null config kilitlenmesi.
- **D-1..D-4:** Eksik `SampleScene.unity` build kaydı, Pause toggle görseli & Android Back tuşu, `Toast_Banner` font/SafeArea, `GameObjectPool` Editor check, çift `RefreshCards`, ölü kod ve `SetText` GC temizliği.

---

## 5. Edge-Case (Uç Senaryo) QA Doğrulama Matrisi

| Test ID | Senaryo | Sorumlu Doğrulama | Mevcut Durum |
|---|---|---|---|
| **E-01** | Sürüşte `END RUN HERE` (0.4s) tutarken ikinci parmakla `Pause` basmak | Unity Dev / QA | **FAIL (O-5)** |
| **E-02** | Garaj'da `LAUNCH!` ve `BTN_Buy` butonlarına aynı karede basmak | Unity Dev / QA | Doğrulanmalı |
| **E-03** | `NITRO` ve `EXTRA FUEL` butonlarına aynı anda basmak | Unity Dev / QA | **RİSK (Y-3)** |
| **E-04** | Sürüşte sol ve sağ tarafa hızlı ardışık dokunuşla yön düzeltmek | Unity Dev / QA | **FAIL (Y-8)** |
| **E-05** | `RollOut` fazında yoldaki `fuel_can` üzerinden geçmek | Unity Dev / QA | **FAIL (K-2)** |
| **E-06** | Büyük rampa slow-mo (`0.7x`) sırasında `Pause → Restart / Garage` | Unity Dev / QA | **RİSK (O-3)** |
| **E-07** | `250 m` / `1000 m` geçip `Pause → Restart / Garage` yapmak, sonra yeni tur bitirmek | Unity Dev / QA | **FAIL (Y-1)** |
| **E-08** | İnternet kopukken veya reklam ortasında kapatarak `EXTRA FUEL` denemek | Unity Dev / QA | **RİSK (Y-3)** |
| **E-09** | Şarj veya satın alma sırasında uygulamayı arka plana atmak / force-kill etmek | Unity Dev / QA | **RİSK (O-4, Y-8)** |
| **E-10** | Çöl'de Nitro aktifken `END RUN` → `LAUNCH AGAIN` (Tur-2 state temizliği) | Unity Dev / QA | **FAIL (Y-2, Y-9)** |
| **E-11** | `16:9`, `19.5:9`, `21:9`, `3:4` iPad ve Foldable'da tüm 5 ekran + SafeArea | UI Artist / QA | **FAIL (Y-7)** |
| **E-12** | Tüm yükseltmeler MAX iken `5000 m+` uzun tur ve havuz dayanıklılığı | Unity Dev / QA | Doğrulanmalı |
| **E-13** | Şarjda 10 sn hiç dokunmamak, sonra 1 dokunup bırakarak `WEAK` fırlatma | Unity Dev / UI Artist / QA | **FAIL (K-3, K-5)** |
