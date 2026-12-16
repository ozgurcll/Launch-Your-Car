# Launch Your Car — UI/UX Spec v0.2 (uGUI + TMP, Mobil Portrait)

Kaynaklar: `Docs/ArtBible.md` (palet, font, 9-slice kit), `Docs/GDD_MVP.md` (akış, ekonomi, reklam/refill kuralları), `QA & Technical Audit Raporu` (Y-5 / K-4 / Y-7 hizalaması). Bu belge **yalnızca sunum katmanını** tanımlar; mekanik/ekonomi sayıları değiştirilmez, UI bunları okur.

> Platform kilidi: **Portrait 1080×1920 kilitli** (`ProjectSettings` → Default Orientation Portrait, Landscape autorotate kapalı — Art Bible §7.1 & QA Y-7).

---
## 0. Mimari İlkeler (iş mantığı ayrımı)
- UI = **View**. Her ekranda sadece `XxxView` (MonoBehaviour: referanslar + `Show/Hide/SetXxx(value)`), mantık yok.
- Veri akışı: oyun sistemleri **C# event / ScriptableObject channel** yayar (`OnFuelChanged(float01)`, `OnDistanceChanged(int)`, `OnChargeUpdated(needle01, timeLeft)`, `OnNitroCooldownUpdated(float01)`, `OnRunEnded(RunResult)`); UI dinler. UI → oyun: `OnEndRunClicked`, `OnNitroClicked`, `OnNitroRefillClicked`, `OnExtraFuelAdRequested`, `OnUpgradeBuyRequested(id)`, `OnLaunchAgainClicked`, `OnPauseRequested`, `OnSettingsRequested`. Satın alma onayı, maliyet ve reklam durumu oyun tarafında; UI sadece `canAfford`, `cost`, `level/max`, `isVisible` alır.
- Polling yok (`Update`'te değer çekme yok); değişimde güncelle. Sayı metni değişmeden `SetText` çağırma; animasyon dışında her kare `localScale`/`color` yazma (QA O-1).
- Tüm metinler §6 Lokalizasyon Anahtar Tablosu üzerinden okunur (sabit string gömme yok).

## 1. Genel Kurallar

### 1.1 Canvas Scaler & Aspect Ratio Güvenliği (tüm ana Canvas'lar)
| Alan | Değer |
|---|---|
| UI Scale Mode | Scale With Screen Size |
| Reference Resolution | 1080 × 1920 |
| Screen Match Mode | Match Width Or Height, **Match = 0.5** (Art Bible) |
| Reference PPU | 100 |
| Render Mode | Screen Space – Overlay |

**Çoklu Oran Kuralı (16:9, 19.5:9, 20:9, 21:9, 3:4 iPad/Foldable — QA Y-7):**
- Üst şerit öğeleri (`CoinBadge`, `BestBadge`, `Distance`, `Pause/Settings`) yatayda birbirine çarpmamak için dar oranlarda (20:9 / 21:9) genişlikleri sınırlandırılır (`CoinBadge` ≤ 220 px; `Garage TopBar` orta boşluk ≥ 16 px).
- Modallar (`Panel_Results`, `Panel_Pause`) 3:4 geniş/kısa ekranlarda taşmamak için `SafeArea` yüksekliğinin en fazla **%88**'ini kaplar (gerekirse iç dikey boşluk sıkışır, dışarı taşmaz).

### 1.2 Safe Area
`SafeAreaFitter` (View yardımcısı, yalnızca `Screen.safeArea` → `anchorMin/Max`). Her ekranda **`SafeArea`** adlı bir RectTransform (stretch 0,0–1,1) bulunur; tüm etkileşimli UI ve `Toast_Banner` bunun çocuğudur. Tam ekran karartmalar (`IMG_Dimmer`, `IMG_ScreenFade`) SafeArea **dışında** kalır. Ek iç boşluk: kenarlardan 24 px, alttan 28–32 px (home indicator).

### 1.3 Ergonomi (portrait, tek el başparmak)
| Bölge | Ekran yüksekliği | Kullanım |
|---|---|---|
| Easy (alt %35) | 0–672 px | Nitro / Refill, Extra Fuel, END RUN HERE, birincil CTA'lar |
| Reach (orta %35) | 672–1344 | Kartlar, kaydırma listeleri, şarj kadranı |
| Hard (üst %30) | 1344–1920 | Salt-okunur bilgi: mesafe, coin, bölge adı + Pause/Settings |

- Min dokunma: **96×96 px** (Art Bible), tercihen ≥ 104×104; bitişik hedefler arası ≥ 24 px.
- Sürüş sırasında **yatay kaydırma tüm ekranda** direksiyondur → HUD butonları dışındaki alan raycast almayan tam ekran "Steer Zone"dur. Butonlar `Navigation: None`; reklam açıldığında tüm HUD butonları geçici olarak kilitlenir (QA E-03).
- Metin min boyutu: gövde ≥ 34 px, ikincil/etiket **≥ 30 px** (1080 ref. — 30 px altı metin yasak, QA Y-7).

### 1.4 Tipografi (TMP, tek font ailesi: Lilita One / Fredoka Bold — MVP fallback: LiberationSans SDF Bold)
| Stil | Boyut | Renk | Outline / Shadow |
|---|---|---|---|
| Display (tier, sonuç mesafe) | 104–140 | `#FFD600` / `#FFFFFF` | Outline `#12161D` 0.24, Underlay alt 3 px |
| H1 (HUD mesafe, geri sayım) | 88–96 | `#FFFFFF` | Outline `#12161D` 0.24 |
| H2 (panel başlığı) | 48–64 | `#FFFFFF` | Outline `#12161D` 0.24 |
| Body | 34–40 | `#FFFFFF` | Outline `#12161D` 0.20 |
| Caption / Buton Alt Etiketi | **30–32** | `#FFFFFF` %85 alfa (yeni renk eklenmez) | Outline `#12161D` 0.18 |
| Sayı vurgu (para) | 38–56 | `#FFD600` yalnızca koyu panel/pill üstünde | Outline `#12161D` 0.24 |

Tek **TMP Font Asset (SDF)** + tek **Material Preset** (`MAT_TMP_LaunchCar_Outline.mat`); karakter seti Latin + Türkçe (`ç ğ ı ö ş ü İ`). Sayılar için `<mspace=0.6em>` (sayaç titremesin).

### 1.5 Etkileşim Durumları (`UIButtonFeedback` + Color Tint; Animator yok)
| Durum | Renk (Image.color çarpanı) | Scale | Ek |
|---|---|---|---|
| Normal | `#FFFFFF` | 1.00 | – |
| Highlighted / Hover (mouse/gamepad; mobilde yok) | `#FFFFFF` | 1.04 (0.08 s, EaseOutQuad) | focus: 4 px `#FFD600` dış çerçeve |
| Pressed | `#D0D0D0` | **0.94** (0.06 s), bırakınca 1.00 (0.12 s EaseOutBack) | tık sesi + hafif haptic |
| Selected | Normal ile aynı | – | – |
| Disabled | `#8C8C8C`, alfa 0.7 | 1.00 | `UI_Btn_Action_Dark` + düşük kontrast ikon/metin |

Animasyonlar `unscaledDeltaTime` ile çalışır (slow-mo ve `Time.timeScale = 0` etkilenmez).

### 1.6 Performans Kuralları
**Canvas ayrımı:**
| Canvas / Sub-Canvas | İçerik | Raycaster | Sort Order |
|---|---|---|---|
| `Canvas_HUD` (`Static_Layer`) | Çerçeveler, statik ikonlar, etiketler, butonlar | Var | 10 |
| `Dynamic_SubCanvas` (HUD içinde) | Mesafe sayısı, geri sayım, kadran ibresi, `VFX_GreenZoneGlow`, `IMG_FuelFill`, `IMG_FuelCan` nabzı, `IMG_CooldownFill`, `ZoneBanner` | **Yok** | (nested) |
| `Canvas_Menu` | Garaj, Sonuç, Duraklat/Ayarlar (kapalıyken `SetActive(false)`) | Var | 20 |
| `Canvas_Overlay` | `IMG_ScreenFade`, `TierPopup` (0.85 sn), kuyruklu `Toast_Banner` | Yok (fade sırasında bloklar) | 30 |

**Genel:**
- **Raycast Target** varsayılan KAPALI; yalnızca Button/Toggle/Scroll/Dimmer hedefinde açık. TMP'de kapalı.
- Sprite Atlas: `UI_Common`, `UI_Icons`, `VFX_Sprites` (Art Bible §7.1).
- **Layout Group** yalnızca statik/seyrek listelerde (Garaj 7 kart, Sonuç kırılımı, Duraklat butonları). HUD'da yok.
- Mask: `RectMask2D` (`Mask` yok). `Canvas.pixelPerfect = false`.

### 1.7 Renk Atamaları (yalnız Art Bible paleti)
Panel `#232B38` / kart `#333C4A` / ayrım `#526075`; Primary = `UI_Btn_Primary`, Success = `UI_Btn_Success`, Danger = `UI_Btn_Danger`, Nitro = `UI_Btn_Action_Red`, Extra Fuel = `UI_Btn_Action_Yellow`, Pasif/Refill = `UI_Btn_Action_Dark`. Vurgu renkleri ekranın ≤ %10'u.

---
## 2. Kullanıcı Akışı
```
Açılış → [Splash/Loading] → GARAJ (Hub)
GARAJ ──(LAUNCH, 1 dokunuş)──► ŞARJ ► SÜRÜŞ ► ROLL-OUT ► SONUÇ
GARAJ ──(⚙ Settings)──► AYARLAR MODALI (SettingsMode) ──(Kapat)──► GARAJ
SONUÇ ──(LAUNCH AGAIN)──► ŞARJ        (≤ 2 dokunuş kuralı)
SONUÇ ──(GARAGE)──► GARAJ
SÜRÜŞ/ŞARJ ──(⏸)──► DURAKLAT MODALI (PauseMode) ──► Devam / Tekrar / Garaj
SÜRÜŞ/ROLL-OUT ──(EXTRA FUEL, yakıt <%25)──► Reklam (AdPaused, modal yok) ──► +5s/+3.5s SÜRÜŞ
```

```mermaid
flowchart LR
 L[Loading] --> G[Garaj]
 G -->|Settings| S[Ayarlar Modalı]
 S -->|Kapat| G
 G -->|LAUNCH| C[Şarj HUD]
 C -->|Fırlatma| D[Sürüş HUD]
 D -->|Extra Fuel Ad| AD[Ödüllü Reklam]
 AD -->|Ödül / İptal| D
 D --> R[Sonuç]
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

### 3.2 Garaj / Yükseltme (`PF_Screen_Garage` — `Canvas_Menu` içinde)
```
Screen_Garage
└─ SafeArea
   ├─ TopBar (anchor 0,1–1,1  pivot 0.5,1  h=108  y=-24)
   │  ├─ CoinBadge (UI_Pill_Badge, anchor 0,0.5  x=24  size 270×88)
   │  │  ├─ IMG_Coin (54×54, ✘)  └─ TXT_TotalCoins (TMP 38, #FFD600, right, ✘)
   │  ├─ BestBadge (UI_Pill_Badge, anchor 0.5,0.5  x=-18  size 290×88)   ← 20:9/21:9'da CoinBadge ile ≥16px boşluk
   │  │  ├─ IMG_Trophy (52×52, ✘) └─ TXT_BestDistance (TMP 34, #FFFFFF, right, ✘)
   │  └─ BTN_Settings (UI_Btn_Action_Dark, anchor 1,0.5  x=-24  size 104×104, ICON_Gear) ✔  → SettingsMode açar (K-4)
   ├─ CarStage (üst %44 boş alan — 3D garaj kamerası, ✘)
   ├─ Panel_Upgrades (UI_Panel_Dark Sliced, anchor 0,0–1,0.56, L/R 24, bottom 198)
   │  ├─ TXT_UpgradesTitle (TMP 44)
   │  ├─ TabBar (opsiyonel filtre: HorizontalLayoutGroup, h=84 — "GELİŞTİR" / "EKİPMAN" veya tüm 7 kart tek listede)
   │  └─ ScrollView_Upgrades (ScrollRect Vertical, Viewport: RectMask2D)
   │      └─ Content (VerticalLayoutGroup spacing 14, ContentSizeFitter Vertical=Preferred)
   │          └─ Card_{Fuel|Speed|Income|Launch|Wings|BigTires|Nitro} ×7 (UI_Panel_Card, h=144 sabit)
   └─ BTN_Launch (UI_Btn_Success, anchor 0.5,0  pivot 0.5,0  y=28  size 760×148) ✔
```
**UpgradeCard** (`UI_Panel_Card`, h=144):
- `IMG_Icon` (92×92, x=24, ✘)
- `TXT_Name` (TMP 34, sol) + `TXT_Desc` (TMP **30**, sol; seviye ve efekt: örn. `"Lv. 1/20 • +0.8s"`, yüzde statlarda `+8%`, `+10%`)
- `BTN_Buy` (`224×104`, sağ x=-22, ✔):
  - **Normal (alınabilir):** `UI_Btn_Success` + `ICON_Coin` + maliyet TMP (36).
  - **Disabled (yetersiz bakiye):** `UI_Btn_Action_Dark` + soluk ikon/maliyet.
  - **MAX:** `UI_Btn_Action_Dark` (pasif) + `"MAX"` etiketi (coin ikonu gizli).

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
> **Önemli (QA K-3 & K-5):**
> - Yay katmanları (`GreenZone` / `RedZone`) **döndürülmez** (`localEulerAngles = 0`); yalnızca `fillAmount` değerleriyle konumlanır.
> - `TierPopup` (`UI_Banner_*` + `UI_Glow_Starburst` + tier metni) `HUD_Charge` içinde **değil**, `Canvas_Overlay` altında yaşar; böylece fırlatma anında `HUD_Charge` kapansa bile 0.85 sn boyunca `Driving` üstünde görünür kalır.

### 3.4 Sürüş HUD (`PF_HUD_Driving` — `Canvas_HUD` içinde)
> **Sürüş HUD CoinBadge Kararı (QA Y-5 / Art Bible A7):** Sürüş HUD'ında sol-üst `CoinBadge` **korunur**. Gerekçe: `Nitro Refill` sürüş ortasında cüzdandan coin harcadığı için oyuncunun anlık bakiyesini görmesi zorunludur. Dar ekranlarda (20:9 / 21:9) `TXT_Distance` ile çakışmayı önlemek için `CoinBadge` üst-sol `220×80`, `TXT_Distance` üst-orta `y=-24` (veya `CoinBadge` y=-24, `TXT_Distance` y=-112 yerine yan yana ≥20 px boşlukla `CoinBadge` max 216 px) olarak konumlanır.

```
HUD_Driving
├─ Static_Layer
│  ├─ CoinBadge (UI_Pill_Badge, anchor 0,1  x=24 y=-24  size 216×80)
│  │  ├─ IMG_CoinIcon (48×48, ✘)  └─ TXT_Coins (TMP 34, #FFD600, right, ✘)
│  ├─ BTN_Pause (UI_Btn_Action_Dark, anchor 1,1  x=-24 y=-24  size 104×104, ICON_Pause) ✔
│  ├─ FuelBar_Frame (anchor 0,0  x=24 y=168  size 400×88)
│  │  └─ IMG_FuelFrame (UI_Bar_Frame Sliced, ✘)
│  ├─ BTN_EndRunHere (UI_Btn_Danger, anchor 0,0  x=24 y=28  size 360×116) ✔
│  │  ├─ IMG_HoldProgress (UI_Bar_Fill Filled Horizontal, beyaz %30 alfa, 0.4s basılı-tut dolumu, ✘)
│  │  └─ TXT_EndRun (TMP 32, "END RUN HERE" — GDD metni korunur) ✘
│  ├─ NitroSlot (anchor 1,0  x=-24 y=28  size 188×188 — aynı slotta karşılıklı özel iki buton!)
│  │  ├─ BTN_Nitro (UI_Btn_Action_Red; nitroLvl>=1 & charges>0 iken aktif) ✔
│  │  │  ├─ VFX_NitroGlow (UI_Glow_Soft, #18F2FF, aktifken görünür, ✘)
│  │  │  ├─ IMG_NitroIcon (ICON_NitroFlame 94×94; aktifken scale nabzı ikon üstünde — button feedback ezilmez) ✘
│  │  │  ├─ IMG_CooldownFill (Radial360 koyu yarı saydam kaplama, #12161D alfa 0.55) ✘
│  │  │  ├─ TXT_NitroLabel (TMP 30) ✘
│  │  │  └─ ChargeBadge (UI_Pill_Badge 108×54, sağ-üst köşe, TXT_NitroCharges TMP 30 #FFD600) ✘
│  │  └─ BTN_NitroRefill (UI_Btn_Action_Dark; nitroLvl>=1 & charges==0 & aktif nitro bitince görünür) ✔
│  │     ├─ IMG_CoinIcon (64×64) ✘
│  │     ├─ TXT_RefillCost (TMP 36, #FFD600) ✘
│  │     └─ TXT_RefillLabel (TMP 30) ✘
│  └─ BTN_ExtraFuel (UI_Btn_Action_Yellow, anchor 1,0  x=-24 y=236  size 176×176; yalnızca fuel<%25 veya RollOut hız>5 m/s ve kullanım<2 iken görünür) ✔
│     ├─ IMG_RocketIcon (82×82) ✘
│     ├─ TXT_ExtraFuel (TMP 30, 2 satır veya kompakt "EXTRA\nFUEL") ✘
│     └─ IMG_VideoAdBadge (ICON_VideoAd 58×58, sağ-üst köşe) ✘
└─ Dynamic_SubCanvas (nested Canvas, Raycaster yok)
   ├─ TXT_Distance (TMP 88, anchor 0.5,1  y=-24) ✘
   ├─ ZoneBanner (UI_Pill_Badge, anchor 0.5,1  y=-136  size 480×76; geçişte 2 sn) ✘
   └─ FuelBar_Dynamic (anchor 0,0  x=24 y=168  size 400×88)
      ├─ IMG_FuelFill (UI_Bar_Fill Filled Horizontal; >%35 #39D353, %15–35 #FFD600, <%15 #E53935; overfill'de %100) ✘
      └─ IMG_FuelCan (ICON_FuelCan 84×84; <%15 iken kırmızı yanıp sönme + scale nabzı) ✘
```

**Nitro & Nitro Refill Etkileşim Kuralları (GDD §4.2 & QA Y-5):**
- `nitroLvl == 0`: `NitroSlot` tamamen kapalı (`SetActive(false)`).
- `nitroLvl >= 1` ve `charges > 0`: `BTN_Nitro` açık, `BTN_NitroRefill` kapalı.
- `charges == 0` ve aktif nitro süresi bittiğinde: `BTN_Nitro` kapanır, aynı slotta `BTN_NitroRefill` açılır.
- **Tek dokunuşla (onaysız)** cüzdandan coin düşerek 1 tam dolum sağlar.
- Yanlışlıkla basmayı önlemek için nitro bitiminden sonra **0.6 sn giriş kilidi (grace period)** uygulanır (buton soluk/pasif); bakiye yetersizse `Disabled` görünür.

**Extra Fuel (Ödüllü Reklam) Etkileşim Kuralları (GDD §4.4 & QA Y-3 / Y-5):**
- Görünürlük: Yalnızca `fuel < %25` (veya `RollOut` fazında hız > 5 m/s) ve `adRevivesUsed < 2` iken. Asla otomatik açılmaz.
- Tıklama: Oyun **`SetAdPaused(true)`** ile **Pause modalı açmadan** duraklar; tüm HUD butonları kilitlenir.
- Reklam tamamlanırsa: Yakıt overfill destekli eklenir (`+5s` → ikinci kullanımda `+3.5s`), `RollOut`'taysa `Driving`'e dönülür, `Canvas_Overlay` üzerinden `"+5s"` / `"+3.5s"` toast gösterilir.
- Reklam yüklenmez/iptal edilirse: Ödül verilmez, `"Reklam yok"` / `"No Ad Available"` toast gösterilir, tur devam eder.

### 3.5 Duraklat & Ayarlar Modalı (`PF_Modal_Pause` — Bağlam Duyarlı, QA K-4)
Tek prefab, iki bağlam modu ile çalışır:

| Özellik | `PauseMode` (Şarj / Sürüş fazı) | `SettingsMode` (Garaj `BTN_Settings`) |
|---|---|---|
| Başlık | `ui.pause.title` ("DURAKLATILDI" / "PAUSED") | `ui.settings.title` ("AYARLAR" / "SETTINGS") |
| Birincil Buton (`UI_Btn_Success`) | `ui.pause.resume` ("DEVAM" / "RESUME") | `ui.settings.close` ("KAPAT" / "CLOSE") |
| `BTN_Restart` & `BTN_Garage` | **Görünür** | **Gizli** (`SetActive(false)`) |
| `Toggle_Sound` & `Toggle_Haptics` | Görünür (`UI_Toggle_Track` `#39D353`/`#333C4A` + kayan `UI_Toggle_Knob`) | Görünür |
| `Time.timeScale` | `0` | Değişmez (`1`, 3D garaj canlı) |
| Dimmer tık / Android Back | Devam | Kapat |

### 3.6 Sonuç Ekranı (`PF_Modal_Results` — `Canvas_Menu` içinde)
```
Modal_Results
├─ IMG_Dimmer (stretch, #12161D alfa 0.68, ✔)
└─ SafeArea
   └─ Panel_Results (UI_Panel_Dark, anchor 0.5,0.5, size 920×1340; 3:4 ekranda max %88 SafeArea yüksekliği)
      ├─ VFX_Starburst (UI_Glow_Starburst, #FFD600, ✘)
      ├─ IMG_TierBanner (UI_Banner_{Weak|Good|Great|Perfect}, 560×140, ✘)
      ├─ NewBestBadge (UI_Pill_Badge + ICON_Trophy + "NEW BEST!", yalnız rekorda, ✘)
      ├─ TXT_DistanceResult (TMP 104, sayaç tween 1.2s; ekrana tıkla = atla) ✘
      ├─ BestRow (ICON_Trophy + "BEST 1,100 m", TMP 30; yeni rekor yokken referans gösterir — QA Y-5) ✘
      ├─ Breakdown_List (VerticalLayoutGroup spacing 12; Row_Distance, Row_Pickups, Row_Bonus [0 ise gizle], Row_Total)
      ├─ SuggestedUpgrade_Card (en ucuz yükseltme, BTN_QuickUpgrade UI_Btn_Success 232×112) ✔
      ├─ BTN_LaunchAgain (UI_Btn_Primary, 760×148 — baskın ana CTA, her zaman aktif) ✔
      └─ BTN_Garage (UI_Btn_Action_Dark, 340×96 — ikincil) ✔
```

### 3.7 Overlay (`Canvas_Overlay`, order 30)
- **`TierPopup`:** `UI_Glow_Starburst` + `UI_Banner_*` + TMP; fırlatma anında 0.85 sn görünür (`Driving` üstünde, QA K-5).
- **`Toast_Banner` (`SafeArea` altında):** Kuyruklu (FIFO `Queue`) bildirim sistemi; aynı karede gelen Milestone (`+250`) ve Bölge/Reklam toast'ları üst üste binmeden sırayla (her biri 1.4 sn) gösterilir (QA Y-4).
- **`IMG_ScreenFade`:** SafeArea dışında tam ekran `#12161D`; yalnızca geçiş sırasında `SetActive(true)` yapılır, bitince `SetActive(false)` (QA Y-6).

---
## 4. Ekran Geçişleri (özet)
| Geçiş | Animasyon | Süre | Not |
|---|---|---|---|
| Garaj → Şarj | UpgradePanel aşağı + TopBar yukarı, ChargeHUD fade-in | 0.30 s | Kamera araca anında snap |
| Şarj → Sürüş | ChargeHUD kapanır, DrivingHUD açılır; `TierPopup` Overlay'de 0.85 s | 0.25 s | |
| Sürüş → Sonuç | Dimmer fade + Panel slide-up (EaseOutBack) | 0.45 s | "kısa sessizlik" (GDD) |
| Sonuç → Şarj | Panel slide-down, hızlı geçiş | 0.25 s | Tek dokunuş |
| Duraklat / Ayarlar | Panel scale 0.9→1 + alfa (EaseOutBack) | 0.20 s | `unscaledDeltaTime` |

---
## 5. Çözülen Çakışmalar & Kalan Bağımlılıklar
- **Çözüldü (Y-5 — Extra Fuel):** GDD §4.4 & §8 doğrultusunda MVP kapsamına alındı ve §3.4'e eklendi.
- **Çözüldü (Y-5 — Nitro Refill):** GDD §4.2 doğrultusunda tek slotta onaysız tek dokunuş + 0.6 sn grace period + Lv.0 gizli kuralı eklendi.
- **Çözüldü (K-4 — Garaj Settings):** `PF_Modal_Pause` bağlam duyarlı (`PauseMode` / `SettingsMode`) olarak tanımlandı.
- **Çözüldü (Y-5 — CoinBadge):** Sürüş HUD'ında Nitro Refill bakiye görünürlüğü için korunmasına karar verildi.
- **Teslim Edildi (2D Art):** `ICON_Gear`, `ICON_Pause`, 4 Tier Banner, `UI_Glow_Soft`, `UI_Glow_Starburst`, `UI_Toggle_Track`, `UI_Toggle_Knob` üretildi ve `Assets/Art/UI/` içine eklendi.
- **Açık (Playtest):** Extra Fuel butonu üstündeki opsiyonel kalan mesafe/geri sayım rozeti playtest sonrası değerlendirilecek (GDD §4.4).

---
## 6. Lokalizasyon Anahtar Tablosu (TR / EN — QA Y-5)

Tüm UI metinleri aşağıdaki anahtarlar üzerinden okunur. Parametreler `string.Format` / TMP argümanıyla yerleştirilir.

| Anahtar | EN | TR | Kullanım / Not |
|---|---|---|---|
| `ui.common.meters` | `{0} m` | `{0} m` | Mesafe formatı |
| `ui.common.max` | `MAX` | `MAKS` | Son seviye yükseltme butonu |
| `ui.common.level_fmt` | `Lv. {0}/{1}` | `Sv. {0}/{1}` | Yükseltme kartı seviye |
| `ui.garage.title` | `UPGRADES` | `YÜKSELTMELER` | Garaj panel başlığı |
| `ui.garage.tab_passive` | `UPGRADES` | `GELİŞTİR` | Pasif sekmesi |
| `ui.garage.tab_equipment` | `EQUIPMENT` | `EKİPMAN` | Ekipman sekmesi |
| `ui.garage.launch` | `LAUNCH!` | `FIRLAT!` | Ana başlatma CTA'sı |
| `ui.upgrade.fuel.name` | `Fuel Tank` | `Yakıt Deposu` | Pasif #1 |
| `ui.upgrade.fuel.effect` | `+{0:0.0}s Fuel` | `+{0:0.0} sn Yakıt` | Efekt satırı |
| `ui.upgrade.speed.name` | `Top Speed` | `Maks. Hız` | Pasif #2 |
| `ui.upgrade.speed.effect` | `+{0}% Speed` | `+{0}% Hız` | Efekt satırı |
| `ui.upgrade.income.name` | `Coin Income` | `Para Geliri` | Pasif #3 |
| `ui.upgrade.income.effect` | `+{0}% Coins` | `+{0}% Altın` | Efekt satırı |
| `ui.upgrade.launch.name` | `Launch Zone` | `Fırlatma Alanı` | Pasif #4 |
| `ui.upgrade.launch.effect` | `+{0}% Green` | `+{0}% Yeşil` | Efekt satırı |
| `ui.upgrade.wings.name` | `Glider Wings` | `Süzülme Kanadı` | Ekipman #1 |
| `ui.upgrade.wings.effect` | `-{0}% Air Gravity` | `-{0}% Hava Çekimi` | Efekt satırı |
| `ui.upgrade.big_tires.name` | `Big Tires` | `Büyük Lastik` | Ekipman #2 |
| `ui.upgrade.big_tires.effect` | `+{0}% Bounce` | `+{0}% Sekme` | Efekt satırı |
| `ui.upgrade.nitro.name` | `Nitro Boost` | `Nitro Takviye` | Ekipman #3 |
| `ui.upgrade.nitro.effect` | `{0}x Charge • {1:0.0}s` | `{0}x Şarj • {1:0.0} sn` | Efekt satırı |
| `ui.charge.hint` | `Keep the gauge in the green zone!` | `Göstergeyi yeşil bölgede tut!` | Yalnızca ilk 3 tur |
| `ui.tier.weak` | `WEAK` | `ZAYIF` | Fırlatma tier |
| `ui.tier.good` | `GOOD!` | `İYİ!` | Fırlatma tier |
| `ui.tier.great` | `GREAT!` | `HARİKA!` | Fırlatma tier |
| `ui.tier.perfect` | `PERFECT!` | `MÜKEMMEL!` | Fırlatma tier |
| `ui.hud.end_run` | `END RUN HERE` | `END RUN HERE` | **GDD kuralı:** Kısaltılmaz; TR'de marka/kural gereği korunur (isteğe bağlı TR: `TURU BİTİR`) |
| `ui.hud.nitro` | `NITRO` | `NİTRO` | Nitro butonu |
| `ui.hud.refill` | `REFILL` | `DOLDUR` | Nitro yenileme durumu |
| `ui.hud.extra_fuel` | `EXTRA FUEL` | `EK YAKIT` | Ödüllü reklam butonu |
| `ui.hud.ad_reward_toast` | `+{0:0.#}s FUEL!` | `+{0:0.#} sn YAKIT!` | Reklam ödül bildirimi |
| `ui.hud.ad_unavailable` | `No Ad Available` | `Reklam Yok` | Reklam yüklenmez/iptal |
| `ui.zone.meadow` | `~ Sunny Meadow ~` | `~ Güneşli Çayır ~` | Bölge 1 (0 m) |
| `ui.zone.desert` | `~ Sunny Desert ~` | `~ Güneşli Çöl ~` | Bölge 2 (1000 m) |
| `ui.zone.snow` | `~ Snowy Peaks ~` | `~ Karlı Zirveler ~` | Bölge 3 (2200 m) |
| `ui.toast.milestone` | `MILESTONE {0}m! +{1}` | `HEDEF {0}m! +{1}` | Kilometre taşı bildirimi |
| `ui.pause.title` | `PAUSED` | `DURAKLATILDI` | PauseMode başlığı |
| `ui.settings.title` | `SETTINGS` | `AYARLAR` | SettingsMode başlığı |
| `ui.pause.resume` | `RESUME` | `DEVAM` | PauseMode birincil |
| `ui.settings.close` | `CLOSE` | `KAPAT` | SettingsMode birincil |
| `ui.pause.restart` | `RESTART` | `TEKRAR` | PauseMode |
| `ui.pause.garage` | `GARAGE` | `GARAJ` | PauseMode & Sonuç |
| `ui.settings.sound` | `SOUND` | `SES` | Toggle etiketi |
| `ui.settings.haptics` | `HAPTICS` | `TİTREŞİM` | Toggle etiketi |
| `ui.results.new_best` | `NEW BEST!` | `YENİ REKOR!` | Rekor rozeti |
| `ui.results.best_fmt` | `BEST {0} m` | `EN İYİ {0} m` | BestRow referansı |
| `ui.results.row_distance` | `Distance` | `Mesafe` | Gelir satırı 1 |
| `ui.results.row_pickups` | `Coins Collected` | `Toplanan Altın` | Gelir satırı 2 |
| `ui.results.row_bonus` | `Milestone Bonus` | `Hedef Bonusu` | Gelir satırı 3 (0 ise gizli) |
| `ui.results.row_total` | `TOTAL EARNED` | `TOPLAM KAZANÇ` | Toplam satırı |
| `ui.results.launch_again` | `LAUNCH AGAIN!` | `TEKRAR FIRLAT!` | Baskın ana CTA |
