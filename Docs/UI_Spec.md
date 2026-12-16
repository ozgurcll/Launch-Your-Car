# Launch Your Car — UI/UX Spec v1.1 (Full Game + Skill Tree & Prestige · uGUI + TMP · Mobil Portrait)

Kaynaklar: `Docs/ArtBible.md` (v2.0 — Toybox Stunt Arcade), `Docs/GDD_FullGame_v1.md` (v1.0), `Skill Tree & Prestige Spec v1.0`, `Assets/Concepts/ConceptV2_SkillTree_Blueprint.png`. Bu belge **yalnızca sunum katmanını** tanımlar; oyun mekaniği, ekonomi formülleri veya denge sayıları değiştirilmez, UI bunları veri/event üzerinden okur.

> Platform kilidi: **Portrait 1080×1920 kilitli** (`ProjectSettings` → Default Orientation Portrait, Landscape autorotate kapalı).
> Görsel dil: Parlak emaye *Toybox Stunt Arcade*, kalın `#12161D` kontur (4 px @1080p), damalı desen yok.

---
## 0. Mimari İlkeler (İş Mantığı Ayrımı)
- UI = **View**. Her ekranda yalnızca `XxxView` (MonoBehaviour: referanslar + `Show/Hide/SetXxx(value)`), iş mantığı yok.
- Veri akışı (Event / ScriptableObject Channel):
  - **Oyun → UI:** `OnFuelChanged(float01)`, `OnDistanceChanged(int)`, `OnChargeUpdated(needle01, timeLeft)`, `OnNitroCooldownUpdated(float01)`, `OnStuntComboUpdated(active, mult, decay01)`, `OnStuntPopTriggered(typeKey)`, `OnZoneEntered(zoneId, overdriveLoop)`, `OnRunEnded(RunResult)`, `OnVehicleCatalogUpdated(...)`, `OnMissionsUpdated(...)`.
  - **UI → Oyun:** `OnLaunchClicked`, `OnEndRunClicked`, `OnNitroClicked`, `OnNitroRefillClicked`, `OnExtraFuelAdRequested`, `OnDoubleCoinsAdRequested`, `OnUpgradeBuyRequested(id)`, `OnCarSelected(carId)`, `OnCarBuyRequested(carId)`, `OnCarTuneRequested(carId)`, `OnMissionClaimRequested(slotIndex)`, `OnLaunchAgainClicked`, `OnPauseRequested`, `OnSettingsRequested`.
- Satın alma onayı, kilit/maliyet hesabı, reklam uygunluğu ve combo matematiği oyun tarafındadır; UI yalnız durum (`locked/unlocked/owned/equipped`, `canAfford`, `isVisible`) alır.
- Polling yok (`Update`'te değer çekme yok); yalnız değişimde güncelle. Sayı metni değişmeden `SetText` çağırma; animasyon dışında her kare `localScale`/`color` yazma.
- Tüm metinler **§6 Lokalizasyon Anahtar Tablosu** üzerinden okunur.

---
## 1. Genel Kurallar

### 1.1 Canvas Scaler & Çoklu Oran Güvenliği
| Alan | Değer |
|---|---|
| UI Scale Mode | Scale With Screen Size |
| Reference Resolution | 1080 × 1920 |
| Screen Match Mode | Match Width Or Height, **Match = 0.5** |
| Reference PPU | 100 |
| Render Mode | Screen Space – Overlay |

**Aspect Ratio Kuralı (16:9, 19.5:9, 20:9, 21:9, 3:4 iPad/Foldable):**
- Dar oranlarda (20:9 / 21:9) üst şerit öğeleri (`CoinBadge`, `BestBadge`, `Distance`, `Pause/Settings`) çakışmaması için genişlikleri sınırlıdır (`Driving CoinBadge` ≤ 216 px; `Garage TopBar` öğeler arası ≥ 16 px).
- Modallar (`Panel_Results`, `Panel_Pause`) 3:4 kısa/geniş ekranlarda taşmamak için `SafeArea` yüksekliğinin en fazla **%88**'ini kaplar.

### 1.2 Safe Area
Her ekranda **`SafeArea`** RectTransform'u (stretch 0,0–1,1; `SafeAreaFitter` ile `Screen.safeArea` uyumlu) bulunur. Tüm etkileşimli UI ve `Toast_Banner` bunun altındadır. Tam ekran karartmalar (`IMG_Dimmer`, `IMG_ScreenFade`) SafeArea **dışındadır**. Ek iç boşluk: kenarlar 24 px, alt 28–32 px.

### 1.3 Ergonomi (Portrait, Tek El Başparmak)
| Bölge | Ekran Yüksekliği | Kullanım |
|---|---|---|
| Easy (alt %35) | 0–672 px | Nitro / Refill, Extra Fuel, END RUN HERE, `LAUNCH!`, `LAUNCH AGAIN!`, `2x COIN`, Garaj sekme aksiyonları |
| Reach (orta %35) | 672–1344 | Garaj paneli (Upgrades / Cars / Missions), şarj kadranı |
| Hard (üst %30) | 1344–1920 | Salt-okunur bilgi: mesafe, bölge bandı, stunt combo, coin + Pause/Settings |

- Min dokunma: **96×96 px**, tercihen ≥ 104×104; bitişik hedefler arası ≥ 24 px.
- Sürüşte buton dışındaki tüm alan raycast almayan "Steer Zone"dur. Reklam açıldığında tüm HUD butonları geçici raycast kilidi alır.
- Metin min boyutu: gövde ≥ 34 px, ikincil/etiket **≥ 30 px** (1080 ref. — 30 px altı metin yasak).

### 1.4 Tipografi (TMP, Tek Aile: Lilita One / Fredoka Bold — Fallback: LiberationSans SDF Bold)
| Stil | Boyut | Renk | Outline / Shadow |
|---|---|---|---|
| Display (tier, sonuç mesafe) | 104–140 | `#FFD600` / `#FFFFFF` | Outline `#12161D` 0.24, Underlay alt 3 px |
| H1 (HUD mesafe, geri sayım) | 88–96 | `#FFFFFF` | Outline `#12161D` 0.24 |
| H2 (panel başlığı, ana CTA) | 44–64 | `#FFFFFF` | Outline `#12161D` 0.24 |
| Body | 34–40 | `#FFFFFF` | Outline `#12161D` 0.20 |
| Caption / Buton Alt Etiketi | **30–32** | `#FFFFFF` %85 alfa | Outline `#12161D` 0.18 |
| Sayı Vurgu (para, combo) | 34–56 | `#FFD600` (yalnız koyu panel/pill üstünde) | Outline `#12161D` 0.24 |

Tek **TMP Font Asset (SDF)** + tek **Material Preset** (`MAT_TMP_LaunchCar_Outline.mat`); Latin + Türkçe (`ç ğ ı ö ş ü İ`). Sayaçlarda `<mspace=0.6em>`.

### 1.5 Etkileşim Durumları (`UIButtonFeedback` + Color Tint; Animator Yok)
| Durum | Renk Çarpanı | Scale | Ek |
|---|---|---|---|
| Normal | `#FFFFFF` | 1.00 | – |
| Highlighted / Hover | `#FFFFFF` | 1.04 (0.08 s, EaseOutQuad) | Focus: 4 px `#FFD600` dış çerçeve |
| Pressed | `#D0D0D0` | **0.94** (0.06 s) → 1.00 (0.12 s EaseOutBack) | Tık sesi + Light haptic |
| Selected (Aktif Sekme) | `#FFFFFF` | 1.00 | Parlak çerçeve / aktif sprite (`UI_Btn_Primary` veya `UI_Btn_Success`) |
| Disabled / Locked | `#8C8C8C`, alfa 0.7 | 1.00 | `UI_Btn_Action_Dark` + kilit/neden etiketi (örn. `1,200 m`) |

Tüm UI animasyonları `unscaledDeltaTime` ile çalışır.

### 1.6 Performans Kuralları
| Canvas / Sub-Canvas | İçerik | Raycaster | Sort Order |
|---|---|---|---|
| `Canvas_HUD` (`Static_Layer`) | Çerçeveler, statik ikonlar, butonlar | Var | 10 |
| `Dynamic_SubCanvas` (HUD içinde) | Mesafe, geri sayım, kadran ibresi, `VFX_GreenZoneGlow`, `IMG_FuelFill`, `IMG_FuelCan` nabzı, `IMG_CooldownFill`, `ZoneBanner`, **`StuntCombo_Group`** | **Yok** | (nested) |
| `Canvas_Menu` | Garaj (3 sekmeli hub), Sonuç, Duraklat/Ayarlar (`SetActive(false)` kapalıyken) | Var | 20 |
| `Canvas_Overlay` | `IMG_ScreenFade`, `TierPopup` (0.85 s), havuzlu **`StuntPop_Pool`** (≤3), kuyruklu **`Toast_Banner`** (Milestone / New Car / Mission / Ad) | Yok (fade sırasında bloklar) | 30 |

- **Raycast Target:** Varsayılan KAPALI; yalnız Button/Toggle/Scroll/Dimmer hedefinde açık. TMP'de kapalı.
- **Sprite Atlas:** `UI_Common`, `UI_Icons`, `VFX_Sprites`, `UI_CarThumbs` (11 araç thumbnail'ı için ayrı atlas veya `UI_Icons` içinde 2048² sınırı dahilinde).
- **Layout Group:** Yalnız statik/seyrek listelerde (`Upgrades Content`, `Missions Content`, `Cars Strip`, `Breakdown_List`, `Buttons_List`). HUD'da yok. Maske için `RectMask2D` (`Mask` yok). `Canvas.pixelPerfect = false`.

### 1.7 Renk Atamaları (ArtBible v2.0 Paleti)
Panel `#232B38` / kart `#333C4A` / ayrım `#526075`; Primary = `UI_Btn_Primary`, Success = `UI_Btn_Success`, Danger = `UI_Btn_Danger`, Nitro = `UI_Btn_Action_Red`, Reklam (`Extra Fuel` & `2x COIN`) = `UI_Btn_Action_Yellow`, Pasif/Refill/Locked = `UI_Btn_Action_Dark`, **Prestij = `UI_Btn_Prestige` / `UI_Pill_Prestige` (`#9333EA` + `#FFD600`)**.
**Yetenek Ağacı Dal Renkleri (ArtBible v2.0):** Kök `#FFD600`, Ekonomi `#FFC400`, Hız `#4BB6F5`, Hava `#39D353`, Smash `#FF4D5E`, Kilitli `#283242`, Prestij/PP `#9333EA`. Vurgu renkleri ≤ %10 ekran.

---
## 2. Kullanıcı Akışı (v1.0)
```
Açılış → [Loading] → GARAJ HUB (Sekmeler: UPGRADES | CARS | MISSIONS)
GARAJ (herhangi bir sekme) ──(LAUNCH!, 1 dokunuş)──► ŞARJ ► SÜRÜŞ (+Stunt Combo) ► ROLL-OUT ► SONUÇ
GARAJ ──(⚙ Settings)──► AYARLAR MODALI (SettingsMode) ──(Kapat)──► GARAJ
SONUÇ ──(2x COIN Ad, isteğe bağlı)──► Reklam (AdPaused) ──► SONUÇ (güncel bakiye)
SONUÇ ──(LAUNCH AGAIN!, 1 dokunuş)──► ŞARJ        (≤ 2 dokunuş retention kuralı)
SONUÇ ──(GARAGE)──► GARAJ (yeni araç / görev varsa ilgili sekmede bildirim rozeti)
SÜRÜŞ/ŞARJ ──(⏸)──► DURAKLAT MODALI (PauseMode) ──► Devam / Tekrar / Garaj
SÜRÜŞ/ROLL-OUT ──(EXTRA FUEL Ad, yakıt <%25)──► Reklam (AdPaused) ──► +5s/+3.5s SÜRÜŞ (Clutch Save)
```

```mermaid
flowchart LR
 L[Loading] --> G["Garaj Hub\n(Upgrades | Cars | Missions)"]
 G -->|Settings| S[Ayarlar Modalı]
 S -->|Kapat| G
 G -->|LAUNCH!| C[Şarj HUD]
 C -->|Fırlatma| D["Sürüş HUD\n(+Stunt Combo)"]
 D -->|Extra Fuel Ad| AD1[Ödüllü Reklam]
 AD1 -->|Clutch Save / İptal| D
 D --> R["Sonuç Modalı\n(+2x COIN Ad)"]
 R -->|2x COIN| AD2[Ödüllü Reklam]
 AD2 --> R
 R -->|Launch Again| C
 R -->|Garage| G
 D -->|Pause| P[Duraklat Modalı]
 C -->|Pause| P
 P -->|Devam| D
 P -->|Garaj| G
```

---
## 3. Ekranlar

Notasyon: `Anchor(min;max) Pivot Pos/Size`. Aksi belirtilmedikçe `SafeArea` altındadır. Raycast: ✔ açık, ✘ kapalı.

### 3.1 Loading (`SCR_Loading`)
```
Canvas_Loading (Overlay, order 40)
├─ Bg (SCR_Loading, stretch 0,0–1,1, Preserve Aspect + Envelope, ✘)
└─ SafeArea
   ├─ Logo (LOGO_Main, anchor 0.5,0.7, size 800×400, ✘)
   └─ ProgressBar (UI_Bar_Frame Sliced, anchor 0.5,0.12, size 760×64)
      └─ Fill (UI_Bar_Fill Filled/Horizontal, inset 8, #FFD600)
```

### 3.2 Garaj Hub (`PF_Screen_Garage` — Açık 3D Vitrin + Ayrı Butonlar & Ayrı Paneller)
Oyun açıldığında **hiçbir panel açık başlamaz**; ekranın ortası tamamen 3D araba vitrinine aittir. Altta `BTN_Launch` üstünde 3 ayrı aksiyon butonu bulunur ve her biri kendi bağımsız panelini açar:

```
Screen_Garage
└─ SafeArea
   ├─ TopBar (anchor 0,1–1,1  pivot 0.5,1  h=108  y=-24)
   │  ├─ CoinBadge (UI_Pill_Badge, 270×88, ICON_Coin + TXT_TotalCoins)
   │  ├─ BestBadge (UI_Pill_Badge, 280×88, ICON_Trophy + TXT_BestDistance)
   │  └─ BTN_Settings (UI_Btn_Action_Dark, 104×104, ICON_Gear) ✔  → SettingsMode
   ├─ CarStage (ekranın ortası ~%60 tamamen açık — 3D araba vitrini, ✘)
   ├─ ActionDock (HorizontalLayoutGroup, spacing 20, anchor 0.5,0  y=198  size 840×128)
   │  ├─ BTN_OpenSkills   (UI_Btn_Prestige, ICON_Launch + "YETENEK" + NotifyDot) ✔  → Tam ekran Screen_SkillTree
   │  ├─ BTN_OpenCars     (UI_Btn_Blue,     ICON_CarGarage + "ARAÇLAR" + NotifyDot) ✔ → Ayrı Panel_Cars
   │  └─ BTN_OpenMissions (UI_Btn_Primary,  ICON_Gift + "GÖREVLER" + NotifyDot) ✔    → Ayrı Panel_Missions
   ├─ BTN_Launch (UI_Btn_Success, anchor 0.5,0  y=28  size 760×148) ✔
   ├─ Panel_Cars (PF_Panel_Cars — varsayılan KAPALI [OFF]; alt %54 çekmece, üstte 3D araba görünür kalır!)
   │  ├─ TXT_PanelTitle ("ARAÇLAR") + BTN_CloseCars (UI_Btn_Danger, 96×96, ICON_Close) ✔
   │  └─ TabContent_Cars (CarHeader + 5 Tune Yıldızı + 3 Stat Barı + PerkBanner + 11 Araçlık Yatay Şerit + Locked/Buy/Select/Tune CTA)
   └─ Panel_Missions (PF_Panel_Missions — varsayılan KAPALI [OFF]; ortalanmış modal)
      ├─ IMG_Dimmer (dışa tık = kapat) ✔
      └─ Panel_MissionsBox (UI_Panel_Dark, 920×740): TXT_PanelTitle ("GÖREVLER") + BTN_CloseMissions (96×96) ✔ + 3× MissionSlot
```

**Global UpgradeCard Detayları (GDD v1.0 tavanları):**
- Pasifler: `fuel` (Lv.25), `speed` (Lv.25), `income` (Lv.25), `launch` (Lv.15).
- Ekipmanlar: `wings` (Lv.12), `big_tires` (Lv.12), `nitro` (Lv.12). Görsel evrim eşiklerine (`Lv.1/6/10` veya `Lv.1/5/10`) ulaşıldığında kartta kısa parıltı + seviye metni güncellenir.
- `BTN_Buy` (`224×104`): Normal (`UI_Btn_Success`), Yetersiz (`UI_Btn_Action_Dark`, pasif), MAX (`UI_Btn_Action_Dark`, coin ikonu gizli, `"MAX"`).

**Bildirim Rozetleri (`NotifyDot`):**
- `Tab_Upgrades`: En az 1 alınabilir yükseltme varsa yeşil/altın nokta.
- `Tab_Cars`: Yeni kilidi açılmış (`UNLOCKED`) ve satın alınabilir araç varsa altın nokta.
- `Tab_Missions`: Tamamlanmış / toplanabilir görev varsa altın nokta.

### 3.3 Şarj HUD (`PF_HUD_Charge` — `Canvas_HUD` içinde)
```
HUD_Charge
├─ Static_Layer
│  ├─ BTN_Pause (UI_Btn_Action_Dark, anchor 1,1  x=-24 y=-24  size 104×104, ICON_Pause) ✔
│  ├─ TXT_ChargeHint (TMP 38, anchor 0.5,0  y=560; yalnızca tutorialDone=false) ✘
│  └─ Gauge_Static (anchor 0.5,0  y=310  size 720×360)
│     ├─ IMG_GaugeBg (UI_Gauge_Bg, Simple, ✘)
│     ├─ IMG_Arc_GreenZone (UI_Gauge_ArcFill, Radial180 Bottom, Clockwise=false, fillAmount = 1 - greenMin, #39D353, rot=0°, ✘)
│     └─ IMG_Arc_RedZone   (UI_Gauge_ArcFill, Radial180 Bottom, Clockwise=false, fillAmount = 1 - greenMax, #E53935, rot=0°, ✘)
└─ Dynamic_SubCanvas (nested Canvas, Raycaster yok)
   ├─ TXT_Countdown (TMP 96, anchor 0.5,1  y=-110, <mspace=0.6em>) ✘
   └─ Needle_Root (anchor 0.5,0  y=310  size 720×360)
      ├─ VFX_GreenZoneGlow (UI_Glow_Soft, #39D353, yeşil bölgede alfa nabzı, ✘)
      └─ IMG_Needle (UI_Gauge_Needle, pivot 0.5,0.125, anchor 0.5,0.14, rot Z = Lerp(+90, -90, value01), ✘)
```
> Yay katmanları **döndürülmez** (`rot = 0°`), yalnızca `fillAmount` ile ayarlanır (`Cyber Wedge` yeşil bölge `+%20` bonusu dahil). `TierPopup`, `Canvas_Overlay` altındadır (0.85 sn).

### 3.4 Sürüş HUD (`PF_HUD_Driving` — `Canvas_HUD` içinde)
```
HUD_Driving
├─ Static_Layer
│  ├─ CoinBadge (UI_Pill_Badge, anchor 0,1  x=24 y=-24  size 216×80)
│  │  ├─ IMG_CoinIcon (48×48, ✘)  └─ TXT_Coins (TMP 34, #FFD600, right, ✘)
│  ├─ BTN_Pause (UI_Btn_Action_Dark, anchor 1,1  x=-24 y=-24  size 104×104, ICON_Pause) ✔
│  ├─ FuelBar_Frame (anchor 0,0  x=24 y=168  size 400×88)
│  │  └─ IMG_FuelFrame (UI_Bar_Frame Sliced, ✘)
│  ├─ BTN_EndRunHere (UI_Btn_Danger, anchor 0,0  x=24 y=28  size 360×116) ✔
│  │  ├─ IMG_HoldProgress (UI_Bar_Fill Filled Horizontal, beyaz %30 alfa, 0.4s dolum, ✘)
│  │  └─ TXT_EndRun (TMP 32, "END RUN HERE") ✘
│  ├─ NitroSlot (anchor 1,0  x=-24 y=28  size 188×188 — karşılıklı özel iki buton)
│  │  ├─ BTN_Nitro (UI_Btn_Action_Red; nitroLvl>=1 veya araç ücretsiz nitrosu varsa & charges>0) ✔
│  │  │  ├─ VFX_NitroGlow (UI_Glow_Soft, #18F2FF, ✘)
│  │  │  ├─ IMG_NitroIcon (ICON_NitroFlame 94×94; aktif nabız ikon üstünde, ✘)
│  │  │  ├─ IMG_CooldownFill (Radial360, #12161D alfa 0.55, ✘)
│  │  │  ├─ TXT_NitroLabel (TMP 30) ✘
│  │  │  └─ ChargeBadge (UI_Pill_Badge 108×54, TXT_NitroCharges TMP 30 #FFD600, ✘)
│  │  └─ BTN_NitroRefill (UI_Btn_Action_Dark; charges==0 & aktif nitro bitince, 0.6s grace period) ✔
│  │     ├─ IMG_CoinIcon (64×64, ✘)  ├─ TXT_RefillCost (TMP 36 #FFD600, ✘)  └─ TXT_RefillLabel (TMP 30, ✘)
│  └─ BTN_ExtraFuel (UI_Btn_Action_Yellow, anchor 1,0  x=-24 y=236  size 176×176; fuel<%25 veya RollOut hız>5 m/s & kullanım<2) ✔
│     ├─ IMG_RocketIcon (82×82, ✘)  ├─ TXT_ExtraFuel (TMP 30, ✘)  └─ IMG_VideoAdBadge (ICON_VideoAd 58×58, ✘)
└─ Dynamic_SubCanvas (nested Canvas, Raycaster yok)
   ├─ TXT_Distance (TMP 88, anchor 0.5,1  y=-24) ✘
   ├─ ZoneBanner (UI_Pill_Badge, anchor 0.5,1  y=-136  size 480×76; geçişte 2 sn — biyom adı veya "Overdrive Loop +N") ✘
   ├─ StuntCombo_Group (anchor 0.5,1  y=-216  size 340×72; yalnızca combo >= 2 iken görünür — ZoneBanner ile çakışmaz!) ✘
   │  ├─ IMG_ComboPill (UI_Pill_Badge Sliced, ✘)
   │  ├─ TXT_ComboMult (TMP 32, #FFD600, "x1.4 STUNT", ✘)
   │  └─ IMG_ComboDecayBar (UI_Bar_Fill Filled Horizontal, alt kenar h=8, #FFD600 → #FF6F1A, 3.5 sn erir, ✘)
   └─ FuelBar_Dynamic (anchor 0,0  x=24 y=168  size 400×88)
      ├─ IMG_FuelFill (UI_Bar_Fill Filled Horizontal; >%35 #39D353, %15–35 #FFD600, <%15 #E53935; overfill=%100) ✘
      └─ IMG_FuelCan (ICON_FuelCan 84×84; <%15 kırmızı nabız + scale) ✘
```
- **Stunt Combo Geri Bildirimi:** Combo yükseldiğinde `StuntCombo_Group` punch-scale (`1.0→1.15→1.0`, 0.15 s). Süre dolunca kasaya aktarım parıltısı + fade-out (`0.2 s`); engele çarpıp sıfırlanınca kısa kırmızı titreme + fade-out.
- **Clutch Save (`RollOut`):** `fuel_can` veya `Extra Fuel` ile motor yeniden ateşlendiğinde `FuelBar` yeşil parlar ve `Canvas_Overlay`'den `"+1.5s"` / `"+5.0s"` bildirimi yükselir. `BTN_ExtraFuel` hız `5 m/s` altına düşerken ani değil `0.2 s` fade-out ile kapanır.

### 3.5 Duraklat & Ayarlar Modalı (`PF_Modal_Pause` — Bağlam Duyarlı)
| Özellik | `PauseMode` (Şarj / Sürüş) | `SettingsMode` (Garaj `BTN_Settings`) |
|---|---|---|
| Başlık | `ui.pause.title` ("PAUSED" / "DURAKLATILDI") | `ui.settings.title` ("SETTINGS" / "AYARLAR") |
| Birincil Buton (`UI_Btn_Success`) | `ui.pause.resume` ("RESUME" / "DEVAM") | `ui.settings.close` ("CLOSE" / "KAPAT") |
| `BTN_Restart` & `BTN_Garage` | Görünür | **Gizli** (`SetActive(false)`) |
| `Toggle_Sound` & `Toggle_Haptics` | Görünür (`UI_Toggle_Track` `#39D353`/`#333C4A` + kayan `UI_Toggle_Knob`) | Görünür |
| `Time.timeScale` | `0` | Değişmez (`1`) |

### 3.6 Sonuç Ekranı (`PF_Modal_Results` — `Canvas_Menu` içinde)
3:4 ekranlarda dikey taşmayı önlemek için `Panel_Results` maksimum `SafeArea` yüksekliğinin **%88**'idir. "Yeni Araç Açıldı" ve "Görev Tamamlandı" kutlamaları paneli şişirmez; `Canvas_Overlay` üzerinde kompakt kutlama banner'ı olarak oynar ve `BTN_Garage` üzerinde bildirim noktası yakar.

```
Modal_Results
├─ IMG_Dimmer (stretch, #12161D alfa 0.68, ✔)
└─ SafeArea
   └─ Panel_Results (UI_Panel_Dark, anchor 0.5,0.5, size 920×1420 max %88 SafeArea)
      ├─ VFX_Starburst (UI_Glow_Starburst, #FFD600, ✘)
      ├─ IMG_TierBanner (UI_Banner_{Weak|Good|Great|Perfect}, 560×132, ✘)
      ├─ NewBestBadge (UI_Pill_Badge + ICON_Trophy + "NEW BEST!", yalnız rekorda, ✘)
      ├─ TXT_DistanceResult (TMP 96, sayaç tween 1.2s; tıkla = atla) ✘
      ├─ BestRow (ICON_Trophy + "BEST 1,100 m", TMP 30; yeni rekor yokken görünür) ✘
      ├─ Breakdown_List (VerticalLayoutGroup spacing 10; satır h=76, toplam h=84)
      │  ├─ Row_Distance (ICON_Rocket | "Distance" | "+248")
      │  ├─ Row_Pickups  (ICON_Coin   | "Coins"    | "+34")
      │  ├─ Row_Stunt    (ICON_Rocket | "Stunt Bonus" | "+86")   ← 0 ise gizle
      │  ├─ Row_Milestone(ICON_Trophy | "Milestone"   | "+250")  ← 0 ise gizle (2x kapsamı dışı!)
      │  └─ Row_Total    (ICON_Coin   | "TOTAL"       | "+618", #FFD600)
      ├─ BTN_DoubleCoins (UI_Btn_Action_Yellow, 760×108; yalnız eligibleCoins >= 100 ve henüz izlenmediyse görünür) ✔
      │  ├─ IMG_VideoAd (52×52, sol, ✘)
      │  └─ TXT_DoubleCoins (TMP 34, "2x COINS  (+368)", ✘)      ← Milestone hariç net ek kazancı açıkça yazar!
      ├─ SuggestedUpgrade_Card (UI_Panel_Card, h=148; en ucuz yükseltme, BTN_QuickUpgrade UI_Btn_Success 224×104) ✔
      ├─ BTN_LaunchAgain (UI_Btn_Primary, 760×144 — baskın ana CTA, her zaman aktif) ✔
      └─ BTN_Garage (UI_Btn_Action_Dark, 340×96 — yeni araç/görev varsa sağ-üst NotifyDot) ✔
```

### 3.7 Overlay (`Canvas_Overlay`, order 30)
- **`TierPopup`:** `UI_Glow_Starburst` + `UI_Banner_*` + TMP; fırlatma anında 0.85 sn görünür (`Driving` üstünde).
- **`StuntPop_Pool` (havuzlu ≤3, `SafeArea` altında):** `"BIG AIR!"`, `"CLOSE!"` micro-pop'ları (`anchor 0.5, 0.68`, TMP 42 `#FFD600`, 0.6 s yukarı süzül + fade).
- **`Toast_Banner` (kuyruklu FIFO, `SafeArea` altında):** Milestone (`+250`), Yeni Araç Kilidi Açıldı (`"NEW CAR UNLOCKED!"`), Görev Tamamlandı, Extra Fuel (`"+5s FUEL!"` / `"No Ad Available"`) bildirimleri sırayla (1.4 s) oynar, üst üste binmez.
- **`IMG_ScreenFade`:** SafeArea dışı `#12161D`; yalnızca geçişte aktif.

### 3.8 Altıgen Yetenek Ağacı & Kalıcı Prestij Güçleri (`PF_Screen_SkillTree` — Tam Ekran, `Canvas_Menu` içinde)
Konsept referansı: `Assets/Concepts/ConceptV2_SkillTree_Blueprint.png` (Ekran 01 & 02).

```
Screen_SkillTree
├─ IMG_HexGridBg (RawImage, TEX_HexGrid_Bg, Wrap=Repeat, stretch 0,0–1,1, uvRect tiled, ✘)  ← SafeArea dışı
└─ SafeArea
   ├─ TopBar (anchor 0,1–1,1  y=-20  h=96)
   │  ├─ CoinBadge (UI_Pill_Badge, 240×78, ICON_Coin + TXT_Coins)
   │  ├─ PPBadge   (UI_Pill_Prestige, 220×78, ICON_PrestigePoint + TXT_PP)
   │  ├─ PrestigeLevelBadge (UI_Pill_Badge, 128×78, TXT_PrestigeLevel "P1")
   │  └─ BTN_Close (UI_Btn_Danger, 96×96, ICON_Close) ✔
   ├─ TabBar (HorizontalLayoutGroup, anchor 0,1–1,1  y=-128  h=92, L/R 24)
   │  ├─ BTN_Tab_Tree (UI_Tab_Active, "YETENEK AĞACI") ✔
   │  └─ BTN_Tab_Core (UI_Tab_Inactive, "PRESTİJ GÜÇLERİ") ✔
   ├─ TabContent_SkillTree (stretch L/R 0, B 0, T 232)
   │  ├─ MapViewport (RectMask2D, stretch L/R 0, B 356, T 0; ayrı nested Canvas: pan/zoom üst-alt HUD'ı kirletmez!)
   │  │  └─ MapContent (Pan & Pinch-Zoom 0.55×–1.35×; LayoutGroup YOK)
   │  │     ├─ Lines_Layer (tüm UI_Hex_Line bağlantı çizgileri, raycast ✘ — tek batch)
   │  │     └─ Nodes_Layer (25× PF_UI_HexNode: UI_Hex_Base [dal rengi] + Icon + TXT_Level "3/5" + UI_Hex_Frame_Max + UI_Hex_Frame_Selected + UI_Badge_Alert [!] + LockOverlay + UI_Pill_Prestige "Doğuş X")
   │  ├─ BTN_OpenPrestige (UI_Btn_Prestige, anchor 1,1  x=-24 y=-16  size 300×96, ICON_Rebirth + "PRESTİJ YAP") ✔
   │  ├─ BTN_CenterMap (UI_Btn_Square_Blue, anchor 0,1  x=24 y=-16  size 96×96, ICON_Launch) ✔
   │  └─ NodeDetailPanel (UI_Panel_Dark, anchor 0,0–1,0  L/R 24 B 20  h=332 — Başparmak Easy Zone!)
   │     ├─ NodeInfoCard (UI_Panel_Card, üst h=172):
   │     │  ├─ PreviewHex (UI_Hex_Base 112×112 + Icon)
   │     │  ├─ TXT_NodeName (TMP 36) + TXT_NodeMeta (TMP 28 "Seviye 2/5 • Hız Dalı") + TXT_NodeEffect (TMP 30 #39D353)
   │     └─ BTN_BuyNode (UI_Btn_Success / Dark, alt h=112, 720×112): ICON_Coin + TXT_BuyLabel ("SATIN AL — 380" / "MAKS" / "YENİDEN DOĞUŞ X GEREKLİ") ✔
   └─ TabContent_PrestigeCore (stretch L/R 24, B 20, T 232; varsayılan kapalı)
      ├─ HeaderPill (UI_Pill_Prestige, h=72, "KALICI GÜÇLER — PRESTİJDE ASLA SIFIRLANMAZ")
      └─ ScrollView_Core (ScrollRect Vertical, RectMask2D)
         └─ Content (VerticalLayoutGroup spacing 14): 6× PF_UI_PrestigePerkCard (UI_Panel_Card, h=148; Icon + Ad + Seviye + Etki + BTN_BuyPP [UI_Btn_Prestige / Dark, 224×104, ICON_PrestigePoint + "5 PP"])
```

### 3.9 Yeniden Doğuş Onay Modalı (`PF_Modal_Prestige` — 1.0 sn Basılı Tut, `Canvas_Menu` içinde)
Konsept referansı: `Assets/Concepts/ConceptV2_SkillTree_Blueprint.png` (Ekran 03).

```
Modal_Prestige
├─ IMG_Dimmer (stretch, #12161D alfa 0.72, ✔)
└─ SafeArea
   └─ Panel_Prestige (UI_Panel_Dark, anchor 0.5,0.5, size 880×1240)
      ├─ VFX_Starburst (UI_Glow_Starburst, üst merkez, #FFD600 alfa 0.35, ✘)
      ├─ IMG_RebirthBadge (ICON_Rebirth, 128×128, üst kenar taşmalı, ✘)
      ├─ TitlePill (UI_Pill_Prestige, 520×84, "YENİDEN DOĞUŞ P2")
      ├─ GainsCard (UI_Panel_Card, üst blok h=360):
      │  ├─ TXT_GainsHeader (TMP 32 #39D353 "KALICI KAZANÇLARIN")
      │  └─ GainsList (4 satır: +PP [Mesafe bonusu dahil], Para Çarpanı x1.65→x2.42, Yeni Araç Kilidi, Yeni Biyom & Halka)
      ├─ ResetCard (UI_Panel_Card, orta blok h=240):
      │  ├─ TXT_ResetHeader (TMP 32 #FF4D5E "SIFIRLANACAKLAR")
      │  ├─ TXT_ResetDesc (TMP 28 "• Mevcut Coinler ve Normal Ağaç Seviyeleri")
      │  └─ ReassurancePill (UI_Pill_Badge, h=64, #39D353 metin: "SAHİP OLDUĞUN ARABALAR ASLA SİLİNMEZ!")
      ├─ BTN_ConfirmHold (UI_Btn_Prestige, 760×124 — 1.0 sn basılı tut):
      │  ├─ IMG_HoldProgress (UI_Hold_Progress Filled Horizontal, beyaz %35 alfa, ✘)
      │  └─ TXT_HoldLabel (TMP 34 "1 SN BASILI TUT — PRESTİJ YAP")
      └─ BTN_Cancel (UI_Btn_Action_Dark, 320×96, "VAZGEÇ") ✔
```

---
## 4. Ekran Geçişleri (Özet)
| Geçiş | Animasyon | Süre | Not |
|---|---|---|---|
| Garaj Sekme Değişimi | İçerik cross-fade + hafif dikey kayma (20 px) | 0.15 s | `LAUNCH!` sabit kalır |
| Garaj → Şarj | Panel aşağı + TopBar yukarı, ChargeHUD fade-in | 0.30 s | Kamera araca snap |
| Şarj → Sürüş | ChargeHUD kapanır, DrivingHUD açılır; `TierPopup` Overlay'de 0.85 s | 0.25 s | |
| Sürüş → Sonuç | Dimmer fade + Panel slide-up (EaseOutBack) | 0.45 s | "kısa sessizlik" |
| Sonuç → Şarj | Panel slide-down, hızlı geçiş | 0.25 s | Tek dokunuş |
| Duraklat / Ayarlar | Panel scale 0.9→1 + alfa (EaseOutBack) | 0.20 s | `unscaledDeltaTime` |

---
## 5. 2D Artist İçin v1.0 Yeni Asset Listesi
Mevcut 34 sprite setine ek olarak v1.0 UI'ı için gereken minimum set (ArtBible v2.0 parlak emaye + `#12161D` kontur):
1. `ICON_Lock.png` (256², kilitli araçlar için)
2. `ICON_Star_Filled.png` & `ICON_Star_Empty.png` (128², Car Tune `1★–5★`)
3. `ICON_Mission.png` (256², Garaj `MISSIONS` sekmesi)
4. `ICON_Car.png` (256², Garaj `CARS` sekmesi)
5. `THUMB_Car_00..10.png` (256², 11 araç için Garaj şeridi önizlemeleri — Unity'de 3D prefab render snapshot olarak da üretilebilir)

*(Not: `StuntCombo` rozeti, `BTN_DoubleCoins` ve `MissionCard` mevcut 9-slice kit ile kurulur, ekstra panel sprite'ı gerekmez.)*

---
## 6. Lokalizasyon Anahtar Tablosu (v1.0 · TR / EN)

| Anahtar | EN | TR | Kullanım / Not |
|---|---|---|---|
| `ui.common.meters` | `{0} m` | `{0} m` | Mesafe formatı |
| `ui.common.max` | `MAX` | `MAKS` | Son seviye yükseltme / 5★ Tune |
| `ui.common.level_fmt` | `Lv. {0}/{1}` | `Sv. {0}/{1}` | Yükseltme seviye |
| `ui.common.new` | `NEW` | `YENİ` | Yeni açılan araç rozeti |
| `ui.garage.tab_upgrades` | `UPGRADES` | `GELİŞTİR` | Garaj sekme 1 |
| `ui.garage.tab_cars` | `CARS` | `ARAÇLAR` | Garaj sekme 2 |
| `ui.garage.tab_missions` | `MISSIONS` | `GÖREVLER` | Garaj sekme 3 |
| `ui.garage.launch` | `LAUNCH!` | `FIRLAT!` | Sabit ana CTA |
| `ui.garage.stat_speed` | `SPEED` | `HIZ` | Araç stat bar 1 |
| `ui.garage.stat_fuel` | `FUEL` | `YAKIT` | Araç stat bar 2 |
| `ui.garage.stat_armor` | `ARMOR` | `ZIRH` | Araç stat bar 3 |
| `ui.garage.locked_dist` | `Reach {0} m` | `{0} m Gerekli` | Kilitli araç CTA |
| `ui.garage.buy` | `BUY` | `SATIN AL` | Açık araç satın alma |
| `ui.garage.equip` | `SELECT` | `SEÇ` | Sahip olunan aracı seç |
| `ui.garage.equipped` | `EQUIPPED` | `SEÇİLİ` | Aktif araç durumu |
| `ui.garage.tune` | `TUNE ★` | `GELİŞTİR ★` | Car Tune (`1★→5★`) |
| `ui.upgrade.fuel.name` | `Fuel Tank` | `Yakıt Deposu` | Pasif #1 |
| `ui.upgrade.fuel.effect` | `+{0:0.00}s Fuel` | `+{0:0.00} sn Yakıt` | Efekt |
| `ui.upgrade.speed.name` | `Top Speed` | `Maks. Hız` | Pasif #2 |
| `ui.upgrade.speed.effect` | `+{0}% Speed` | `+{0}% Hız` | Efekt |
| `ui.upgrade.income.name` | `Coin Income` | `Para Geliri` | Pasif #3 |
| `ui.upgrade.income.effect` | `+{0}% Coins` | `+{0}% Altın` | Efekt |
| `ui.upgrade.launch.name` | `Launch Zone` | `Fırlatma Alanı` | Pasif #4 |
| `ui.upgrade.launch.effect` | `+{0}% Green` | `+{0}% Yeşil` | Efekt |
| `ui.upgrade.wings.name` | `Glider Wings` | `Süzülme Kanadı` | Ekipman #1 |
| `ui.upgrade.wings.effect` | `-{0}% Air Gravity` | `-{0}% Hava Çekimi` | Efekt |
| `ui.upgrade.big_tires.name` | `Big Tires` | `Büyük Lastik` | Ekipman #2 |
| `ui.upgrade.big_tires.effect` | `+{0}% Bounce` | `+{0}% Sekme` | Efekt |
| `ui.upgrade.nitro.name` | `Nitro Boost` | `Nitro Takviye` | Ekipman #3 |
| `ui.upgrade.nitro.effect` | `{0}x Charge • {1:0.0}s` | `{0}x Şarj • {1:0.0} sn` | Efekt |
| `ui.car.starter_truck.name` | `Starter Truck` | `Başlangıç Kamyoneti` | T0 |
| `ui.car.starter_truck.perk` | `All-Rounder: Balanced handling` | `Dengeli: Standart temel sürüş` | Perk |
| `ui.car.dune_buggy.name` | `Dune Buggy` | `Kum Buggy'si` | T1 |
| `ui.car.dune_buggy.perk` | `Featherframe: -15% air gravity, +5% bounce` | `Tüy Şasi: -%15 hava çekimi, +%5 sekme` | Perk |
| `ui.car.muscle_car.name` | `Muscle Car` | `Klasik V8` | T1 |
| `ui.car.muscle_car.perk` | `Supercharger: +15% Great/Perfect launch, +5% coins` | `Süperşarj: Harika/Mükemmel çıkış +%15 hız, +%5 altın` | Perk |
| `ui.car.school_bus.name` | `School Bus` | `Okul Otobüsü` | T2 |
| `ui.car.school_bus.perk` | `Heavy Bumper: -50% obstacle slow, ignores cones` | `Ağır Tampon: -%50 engel kaybı, konileri ezer` | Perk |
| `ui.car.ice_cream_van.name` | `Ice Cream Van` | `Dondurma Kamyonu` | T2 |
| `ui.car.ice_cream_van.perk` | `Sweet Magnet: 3.5m coin magnet, +35% coins` | `Tatlı Mıknatıs: 3.5m altın çeker, +%35 altın` | Perk |
| `ui.car.rally_hatch.name` | `Rally Hatch` | `Ralli Canavarı` | T2 |
| `ui.car.rally_hatch.perk` | `Turbo Grip: +25% Boost/Nitro, no sand drag` | `Turbo Tutuş: +%25 Boost/Nitro, kum cezası yok` | Perk |
| `ui.car.fire_truck.name` | `Fire Truck` | `İtfaiye Roketi` | T3 |
| `ui.car.fire_truck.perk` | `Mega Tank: +40% fuel cans, 2s Clutch boost` | `Mega Tank: +%40 yakıt bidonu, Clutch'ta 2 sn boost` | Perk |
| `ui.car.military_jeep.name` | `Military Jeep` | `Zırhlı Cip` | T3 |
| `ui.car.military_jeep.perk` | `Armored Chassis: -60% obstacle, -30% landing loss` | `Zırhlı Şasi: -%60 engel, -%30 iniş hız kaybı` | Perk |
| `ui.car.monster_van.name` | `Monster Van` | `Canavar Minibüs` | T3 |
| `ui.car.monster_van.perk` | `Mega Bounce: +25% bounce, +15% ramp exit, +20% coins` | `Mega Sekme: +%25 sekme, +%15 rampa çıkışı, +%20 altın` | Perk |
| `ui.car.cyber_wedge.name` | `Cyber Wedge` | `Siber Kama` | T4 |
| `ui.car.cyber_wedge.perk` | `Flux Capacitor: +1 Nitro, 0 Nitro fuel, +20% green zone` | `Akı Kapasitörü: +1 Nitro, Nitro'da 0 yakıt, +%20 yeşil alan` | Perk |
| `ui.car.jet_racer.name` | `Jet Racer` | `Süpersonik Jet` | T4 |
| `ui.car.jet_racer.perk` | `Afterburner Wings: -25% gravity, +1 Nitro, ramp thrust` | `Art Yakıcı Kanat: -%25 çekim, +1 Nitro, rampa itişi` | Perk |
| `ui.mission.claim` | `CLAIM!` | `TOPLA!` | Görev ödülü |
| `ui.mission.use_ramps` | `Use {0} ramps in 1 run` | `Tek turda {0} rampa kullan` | Görev şablonu |
| `ui.mission.collect_coins` | `Collect {0} coins` | `Toplam {0} altın topla` | Görev şablonu |
| `ui.mission.perfect_launch` | `Hit {0} Perfect launches` | `{0} kez Mükemmel fırlat` | Görev şablonu |
| `ui.mission.near_miss` | `Get {0} Near Misses in 1 run` | `Tek turda {0} Kıl Payı yap` | Görev şablonu |
| `ui.mission.air_time` | `Stay airborne {0}s total` | `Toplam {0} sn havada kal` | Görev şablonu |
| `ui.mission.collect_fuel` | `Pick up {0} fuel cans` | `{0} yakıt bidonu topla` | Görev şablonu |
| `ui.mission.unique_cars` | `Drive {0} different cars` | `{0} farklı araçla sür` | Görev şablonu |
| `ui.charge.hint` | `Keep the gauge in the green zone!` | `Göstergeyi yeşil bölgede tut!` | İlk 3 tur |
| `ui.tier.weak` | `WEAK` | `ZAYIF` | Tier |
| `ui.tier.good` | `GOOD!` | `İYİ!` | Tier |
| `ui.tier.great` | `GREAT!` | `HARİKA!` | Tier |
| `ui.tier.perfect` | `PERFECT!` | `MÜKEMMEL!` | Tier |
| `ui.hud.end_run` | `END RUN HERE` | `END RUN HERE` | **GDD kuralı:** Kısaltılmaz |
| `ui.hud.nitro` | `NITRO` | `NİTRO` | Nitro butonu |
| `ui.hud.refill` | `REFILL` | `DOLDUR` | Nitro yenileme |
| `ui.hud.extra_fuel` | `EXTRA FUEL` | `EK YAKIT` | Ödüllü reklam |
| `ui.hud.stunt_combo` | `x{0:0.0} STUNT` | `x{0:0.0} STUNT` | Combo rozeti |
| `ui.hud.pop_big_air` | `BIG AIR!` | `BÜYÜK UÇUŞ!` | Micro-pop |
| `ui.hud.pop_near_miss` | `CLOSE!` | `KIL PAYI!` | Micro-pop |
| `ui.hud.ad_reward_toast` | `+{0:0.#}s FUEL!` | `+{0:0.#} sn YAKIT!` | Reklam ödül toast |
| `ui.hud.ad_unavailable` | `No Ad Available` | `Reklam Yok` | Reklam yok toast |
| `ui.zone.meadow` | `~ Sunny Valley ~` | `~ Güneşli Vadi ~` | B1 (0 m) |
| `ui.zone.desert` | `~ Red Canyon ~` | `~ Kızıl Kanyon ~` | B2 (1.200 m) |
| `ui.zone.snow` | `~ Alpine Peaks ~` | `~ Alp Zirveleri ~` | B3 (2.400 m) |
| `ui.zone.overdrive` | `~ Overdrive Loop +{0} ~` | `~ Overdrive Turu +{0} ~` | Sonsuz döngü |
| `ui.toast.milestone` | `MILESTONE {0}m! +{1}` | `HEDEF {0}m! +{1}` | Kilometre taşı |
| `ui.toast.car_unlocked` | `NEW CAR UNLOCKED: {0}!` | `YENİ ARAÇ AÇILDI: {0}!` | Mesafe kilidi kırıldı |
| `ui.toast.mission_done` | `MISSION COMPLETE! +{0}` | `GÖREV TAMAMLANDI! +{0}` | Görev bildirimi |
| `ui.pause.title` | `PAUSED` | `DURAKLATILDI` | PauseMode |
| `ui.settings.title` | `SETTINGS` | `AYARLAR` | SettingsMode |
| `ui.pause.resume` | `RESUME` | `DEVAM` | PauseMode |
| `ui.settings.close` | `CLOSE` | `KAPAT` | SettingsMode |
| `ui.pause.restart` | `RESTART` | `TEKRAR` | PauseMode |
| `ui.pause.garage` | `GARAGE` | `GARAJ` | PauseMode & Sonuç |
| `ui.settings.sound` | `SOUND` | `SES` | Toggle |
| `ui.settings.haptics` | `HAPTICS` | `TİTREŞİM` | Toggle |
| `ui.results.new_best` | `NEW BEST!` | `YENİ REKOR!` | Rekor rozeti |
| `ui.results.best_fmt` | `BEST {0} m` | `EN İYİ {0} m` | BestRow |
| `ui.results.row_distance` | `Distance` | `Mesafe` | Gelir 1 |
| `ui.results.row_pickups` | `Coins` | `Toplanan` | Gelir 2 |
| `ui.results.row_stunt` | `Stunt Bonus` | `Stunt Bonusu` | Gelir 3 (0 ise gizli) |
| `ui.results.row_milestone` | `Milestone` | `Hedef Bonusu` | Gelir 4 (0 ise gizli, 2x dışı) |
| `ui.results.row_total` | `TOTAL` | `TOPLAM` | Toplam satırı |
| `ui.results.double_coins` | `2x COINS (+{0})` | `2x ALTIN (+{0})` | Ödüllü reklam CTA |
| `ui.results.launch_again` | `LAUNCH AGAIN!` | `TEKRAR FIRLAT!` | Baskın ana CTA |
| `ui.skilltree.tab_tree` | `SKILL TREE` | `YETENEK AĞACI` | Ağaç sekmesi |
| `ui.skilltree.tab_core` | `PRESTIGE CORE` | `PRESTİJ GÜÇLERİ` | Kalıcı PP sekmesi |
| `ui.skilltree.prestige_btn` | `PRESTIGE` | `PRESTİJ YAP` | Onay modalını açar |
| `ui.skilltree.rebirth_tag` | `Rebirth {0}` | `Doğuş {0}` | Kilitli hex alt rozeti |
| `ui.skilltree.buy_fmt` | `BUY — {0}` | `SATIN AL — {0}` | Düğüm satın al CTA |
| `ui.skilltree.req_prestige` | `Requires Rebirth {0}` | `Yeniden Doğuş {0} Gerekli` | Kilitli düğüm CTA |
| `ui.skilltree.core_banner` | `PERMANENT — NEVER RESET ON PRESTIGE` | `KALICI GÜÇLER — PRESTİJDE ASLA SIFIRLANMAZ` | PP sekme başlığı |
| `ui.prestige.modal_title` | `REBIRTH P{0}` | `YENİDEN DOĞUŞ P{0}` | Onay modalı başlığı |
| `ui.prestige.gains_header` | `PERMANENT GAINS` | `KALICI KAZANÇLARIN` | Kazanç kutusu |
| `ui.prestige.resets_header` | `WILL RESET` | `SIFIRLANACAKLAR` | Sıfırlama kutusu |
| `ui.prestige.cars_safe` | `OWNED CARS ARE NEVER LOST!` | `SAHİP OLDUĞUN ARABALAR ASLA SİLİNMEZ!` | Güven şeridi |
| `ui.prestige.hold_confirm` | `HOLD 1S — PRESTIGE` | `1 SN BASILI TUT — PRESTİJ YAP` | 1.0 sn basılı tut CTA |
| `ui.prestige.cancel` | `CANCEL` | `VAZGEÇ` | İptal butonu |
