# Launch Your Car — UI/UX Spec v0.1 (uGUI + TMP, Mobil Portrait)

Kaynaklar: `Docs/ArtBible.md` (palet, font, 9-slice kit), `Docs/GDD_MVP.md` (akış, ekonomi). Bu belge **yalnızca sunum katmanını** tanımlar; mekanik/ekonomi sayıları değiştirilmez, UI bunları okur.

> Varsayım: **Portrait 1080×1920 kilitli** (Art Bible §7.1 tek yön kilidi ister; HUD ölçüleri portrait'e göre). Landscape istenirse §1.3'teki tablo yeniden türetilir.

---
## 0. Mimari İlkeler (iş mantığı ayrımı)
- UI = **View**. Her ekranda sadece `XxxView` (MonoBehaviour: referanslar + `Show/Hide/SetXxx(value)`), mantık yok.
- Veri akışı: oyun sistemleri **C# event / ScriptableObject channel** yayar (`OnFuelChanged(float01)`, `OnDistanceChanged(int)`, `OnChargeUpdated(needle01, timeLeft)`, `OnRunEnded(RunResult)`); UI dinler. UI → oyun: `OnEndRunClicked`, `OnNitroClicked`, `OnUpgradeBuyRequested(id)`, `OnLaunchAgainClicked`. Satın alma onayı/maliyet hesabı oyun tarafında; UI sadece `canAfford`, `cost`, `level/max` alır.
- Polling yok (`Update`'te değer çekme yok); değişimde güncelle. Sayı metni değişmeden `SetText` çağırma.
- Metinler Localization tablosuna uygun (sabit string gömme).

## 1. Genel Kurallar

### 1.1 Canvas Scaler (tüm ana Canvas'lar)
| Alan | Değer |
|---|---|
| UI Scale Mode | Scale With Screen Size |
| Reference Resolution | 1080 × 1920 |
| Screen Match Mode | Match Width Or Height, **Match = 0.5** (Art Bible); dar/uzun ekranda taşma yok, çünkü içerik Safe Area RectTransform'u içinde |
| Reference PPU | 100 |
| Render Mode | Screen Space – Overlay (blur/world efekti gerekmez); sadece Şarj kadranı 3D araba üstünde → yine Overlay |

### 1.2 Safe Area
`SafeAreaFitter` (View-benzeri yardımcı, sadece `Screen.safeArea` → anchorMin/Max). Her ekranda **`SafeArea`** adlı bir RectTransform (stretch 0,0–1,1) oluşturulur; tüm etkileşimli UI bunun çocuğu. Tam ekran dekor (karartma, arka plan) SafeArea **dışında** kalır. Ek iç boşluk: kenarlardan 24 px, alttan 32 px (home indicator).

### 1.3 Ergonomi (portrait, tek el başparmak)
| Bölge | Ekran yüksekliği | Kullanım |
|---|---|---|
| Easy (alt %35) | 0–672 px | Nitro, End Run, birincil CTA'lar |
| Reach (orta %35) | 672–1344 | Kartlar, kaydırma listeleri, kadran |
| Hard (üst %30) | 1344–1920 | Salt-okunur bilgi: mesafe, coin, bölge adı |

- Min dokunma: **96×96 px** (Art Bible), tercihen 120×120; bitişik hedefler arası ≥ 24 px.
- Sürüş sırasında **yatay kaydırma tüm ekranda** direksiyondur → butonlar kaydırmayı yutmasın: HUD butonları dışındaki alan **raycast alıcısı olmayan** tam ekran "Steer Zone" (input sistemine ait, UI Image değil; Input System ile okunur). Butonlar `OnPointerDown` değil `OnClick` + press-scale; kaydırma butonun üstünde başlarsa direksiyon yine çalışmalı (butonu yalnızca tap ile tetikle, `Navigation: None`).
- Metin min boyutu: gövde ≥ 36 px, ikincil ≥ 30 px (1080 ref.).

### 1.4 Tipografi (TMP, tek font ailesi: Lilita One veya Fredoka Bold)
| Stil | Boyut | Renk | Outline / Shadow |
|---|---|---|---|
| Display (tier, NEW BEST) | 120–140 | `#FFD600` | Outline `#12161D` 0.25, Underlay alt 3 px |
| H1 (mesafe) | 96 (HUD) | `#FFFFFF` | Outline `#12161D` 0.2 |
| H2 (panel başlığı) | 64 | `#FFFFFF` | Outline 0.2 |
| Body | 40 | `#FFFFFF` | Outline 0.15 |
| Caption | 32 | `#FFFFFF` %80 alfa (yeni renk eklenmez) | Outline 0.15 |
| Sayı vurgu (para) | 56 | `#FFD600` yalnızca koyu panelde | Outline 0.2 |

Tek **TMP Font Asset (SDF, Dynamic değil, Static)** + tek **Material Preset** (Outline+Underlay); karakter seti Latin + Türkçe (ç ğ ı ö ş ü İ). Sayılar için `<mspace=0.6em>` (sayaç titremesin). Atlas 1024², Padding 5.

### 1.5 Etkileşim Durumları (tüm Button'lar: Transition = Animation **değil**, *Color Tint + script'siz*; scale için tek ortak `UIButtonFeedback` bileşeni — sadece View katmanı)
| Durum | Renk (Image.color çarpanı) | Scale | Ek |
|---|---|---|---|
| Normal | `#FFFFFF` | 1.00 | – |
| Highlighted / Hover (mouse/gamepad focus; mobilde yok) | `#FFFFFF` (renk değişmez, ayrım scale ile) | 1.04 (0.08 s, EaseOutQuad) | focus: 4 px `#FFD600` dış çerçeve (ayrı Image, kapalı) |
| Pressed | `#D0D0D0` | **0.94** (0.06 s) bırakınca 1.00 (0.12 s EaseOutBack) | tık sesi + hafif haptic |
| Selected | Normal ile aynı (kullanılmaz) | – | – |
| Disabled | `#808080`, alfa 0.6 | 1.00 | ikon gri; **neden** yazısı (ör. "Need 120") — sadece renkle anlatma |

Animasyon: DOTween/LeanTween veya `AnimationCurve` + `unscaledDeltaTime` (slow-mo'dan etkilenmez). Animator **kullanma** (her Animator Canvas'ı sürekli dirty yapar); sadece kısa, `enabled=false` olabilen tween'ler.

### 1.6 Performans Kuralları
**Canvas ayrımı (her ekran için):**
| Canvas | İçerik | Sıklık | Sort Order |
|---|---|---|---|
| `Canvas_HUD_Static` | Çerçeveler, ikonlar, etiketler, butonlar (sprite'lar) | Nadir | 10 |
| `Canvas_HUD_Dynamic` | Mesafe sayısı, yakıt barı fill, kadran ibresi/arc, nitro sayacı, geri sayım | Her kare/sık | 11 |
| `Canvas_Menu` | Garaj, Sonuç, Duraklat (ekran başına ayrı alt-Canvas, kapalıyken `SetActive(false)`) | Etkileşimde | 20 |
| `Canvas_Overlay` | Geçiş fade, Toast, Bölge banner'ı | Olay | 30 |
Alt-Canvas = `Canvas` + `GraphicRaycaster` yalnızca etkileşimli olanda; sadece görüntü içeren Dynamic canvas'ta **GraphicRaycaster yok**.

**Genel:**
- **Raycast Target**: varsayılan KAPALI. Sadece Button/Toggle/Scroll'un hedef Image'ı açık. TMP metinlerde `Raycast Target = off` (TMP Settings → Default'ta kapat), `Raycast Padding` gerekmez.
- Tüm ikon/panel sprite'ları `UI_Common`, `UI_Icons` atlaslarından (Art Bible 7.1). Aynı canvas'ta atlas karışımı ve araya giren materyal/TMP farkı **batch'i böler** → sıra: arka plan sprite'ları, sonra TMP.
- **Layout Group** yalnızca **statik/seyrek** listelerde (upgrade listesi, sonuç kalemleri). HUD'da yok (anchor ile elle). Dinamik içerikte sayılar değişince `LayoutRebuilder` tetiklenmesin diye elemanlara sabit `Preferred/Min` boyut ve `Content Size Fitter` **kullanma** (sabit boyut). `Control Child Size` açıksa çocuk sayısı ≤ 10. İç içe layout ≤ 2 seviye.
- Mask: `RectMask2D` (stencil'li `Mask` değil). Blur/Shadow component yok; gölge sprite'a dahil ya da TMP Underlay.
- Sürüş sırasında Dynamic canvas'a yalnız değer değişince yaz (örn. mesafe `int` değiştiğinde; yakıt barı fillAmount eşik %0.5).
- `Canvas.pixelPerfect = false`. Her CanvasGroup (fade) sadece geçişte açık.
- Aktif/pasif: ekran kapatırken `Canvas.enabled=false` (SetActive'den daha ucuz geçiş tekrarlı ekranlar için) + `GraphicRaycaster` kapalı.

### 1.7 Renk Atamaları (yalnız Art Bible paleti)
Panel `#232B38` / kart `#333C4A` / ayrım `#526075`; CTA Primary = `UI_Btn_Primary` (mevcut sprite), Success = `UI_Btn_Success`, Danger = `UI_Btn_Danger`, Nitro = `UI_Btn_Action_Red` (**Art Bible: Action_Red = NITRO**), vurgu ≤ %10 ekran.

---
## 2. Kullanıcı Akışı
```
Açılış → [Splash/Loading] → GARAJ (Hub)
GARAJ ──(FIRE/LAUNCH, 1 dokunuş)──► ŞARJ ► SÜRÜŞ ► ROLL-OUT ► SONUÇ
SONUÇ ──(Tekrar Fırlat)──► ŞARJ        (≤ 2 dokunuş kuralı: Sonuç→Tekrar = 1 dokunuş, şarj = basılı tut)
SONUÇ ──(Yükselt)──► GARAJ/Upgrade ──(Fırlat)──► ŞARJ
SÜRÜŞ/ŞARJ ──(⏸)──► DURAKLAT ──► Devam / Garaj'a Dön / Ayarlar(ses-titreşim)
```
**Kural:** Sonuç ekranında *tek baskın CTA* = "Tekrar Fırlat" (yeterli parası varsa, ek olarak üstteki "En ucuz yükseltme" kartı, ikincil). Garaj ana ekranında büyük "FIRLAT" alt-orta.
(Ana Menü ayrı değil: oyun doğrudan Garaj'a açılır — tur başına dokunma ≤ 2; "Ayarlar" dişli ikonu Garaj üst-sağda.)

```mermaid
flowchart LR
 L[Loading] --> G[Garaj]
 G -->|FIRLAT| C[Şarj HUD]
 C --> D[Sürüş HUD]
 D --> R[Sonuç]
 R -->|Tekrar| C
 R -->|Yükselt| G
 D -->|Pause| P[Duraklat]
 C -->|Pause| P
 P -->|Devam| D
 P -->|Garaj| G
```

---
## 3. Ekranlar

Notasyon: `Anchor(min;max) Pivot Pos/Size`. Hepsi `SafeArea` altında olmadıkça belirtilmiştir. `[S]`=statik canvas, `[D]`=dinamik canvas. Raycast: ✔ açık, ✘ kapalı.

### 3.1 Loading (`SCR_Loading`)
```
Canvas_Loading (Overlay, order 40)            ← Scaler 1080×1920 / 0.5
├─ Bg  (Image SCR_Loading, stretch 0,0–1,1, ✘)       ← "Preserve Aspect" + AspectRatioFitter Envelope
└─ SafeArea
   ├─ Logo (LOGO_Main, anchor 0.5,0.7  pivot 0.5,0.5  size 800×400, ✘)
   └─ ProgressBar (UI_Bar_Frame 28,20,28,20 Sliced; anchor 0.5,0.12 pivot 0.5 size 760×64)
      └─ Fill (UI_Bar_Fill Filled/Horizontal, inset 8, rengi `#FFD600`)  [D]
```
Notlar: `Fill` yüzde metni yok (gereksiz). Bar yalnız gerçek ilerlemeyi gösterir. Çıkış: fade 0.25 s.

### 3.2 Garaj / Yükseltme (`Canvas_Garage`)
Bu ekran hem hub'dır hem upgrade ekranıdır (iki ekran açmayın).

```
Canvas_Garage (Overlay, order 20; Scaler standart)
├─ Backdrop (Image #12161D alfa 0.35, stretch, ✘)           ← safe-area dışı
└─ SafeArea
   ├─ TopBar (anchor 0,1–1,1  pivot 0.5,1  h=160  Pos y=-24)
   │  ├─ CoinPill (UI_Pill_Badge, anchor 0,1 pivot 0,1, 360×96, x=24)
   │  │  ├─ Icon (ICON_Coin 72×72, ✘)
   │  │  └─ Value (TMP, Display-coin 56, right-aligned, ✘)  [D]
   │  ├─ BestPill (UI_Pill_Badge, anchor 0.5,1 pivot 0.5,1, 360×96)
   │  │  ├─ Icon (ICON_Trophy) └─ Value (TMP "BEST 1 240 m")
   │  └─ SettingsBtn (anchor 1,1 pivot 1,1, 120×120, ICON_Gear*) ✔
   ├─ CarStage (boş RectTransform, anchor 0,0.45–1,0.85, 3D araba gösterim alanı için 3D kamera viewport'u; ✘)
   ├─ UpgradePanel (UI_Panel_Dark 48 sliced; anchor 0,0–1,0.46  pivot 0.5,0  offset L/R 16, bottom 200)
   │  ├─ TabBar (HorizontalLayoutGroup, spacing 16, ChildForceExpand W, h=104)
   │  │   ├─ Tab_Passive (Toggle, 2 durum) ✔  "GELİŞTİR"
   │  │   └─ Tab_Equipment (Toggle) ✔           "EKİPMAN"
   │  └─ Viewport (ScrollRect Vertical, RectMask2D)
   │      └─ Content (VerticalLayoutGroup spacing 16, padding 24; ContentSizeFitter Vertical=Preferred — SADECE Content'te, sabit kart yüksekliği olduğundan seyrek rebuild)
   │          └─ UpgradeCard ×N  (şablon aşağıda; pooling gerekmez N≤7)
   └─ BottomBar (anchor 0,0–1,0  pivot 0.5,0  h=184)
      └─ LaunchBtn (UI_Btn_Success, anchor 0.5,0  pivot 0.5,0  size 720×160  y=24) ✔  "FIRLAT!" (Display 96 değil **H2 64**)
```
**UpgradeCard** (`UI_Panel_Card` Sliced, h=176, LayoutElement preferredHeight 176 sabit):
```
UpgradeCard
├─ IconBadge (ICON_xxx 120×120, anchor 0,0.5 pivot 0,0.5 x=24, ✘)
├─ Info (anchor stretch, L=168 R=280)
│  ├─ Name (TMP H2 48, "Yakıt")
│  ├─ LevelPips (HorizontalLayoutGroup, ≤20 küçük Image) → ≥10 ise "Lv 7/20" metne düş (layout maliyeti)
│  └─ Effect (Caption: "+0.8 sn" — veri oyundan stringle gelir)
└─ BuyBtn (UI_Btn_Primary, anchor 1,0.5 pivot 1,0.5 size 240×128 x=-24) ✔
   ├─ CoinIcon (ICON_Coin 56) └─ Cost (TMP 44 "120")
```
Durumlar BuyBtn: **Normal** (parası var, Success rengi), **Hover/Pressed** §1.5, **Disabled** (para yetersiz → gri + maliyet kırmızı `#E53935`... *kırmızı metin yalnız koyu zemin üstünde*; kontrast ≥7:1 için beyaz metin + kırmızı çerçeve tercih), **MAX** (buton yerine "MAX" pill, tıklanamaz). Satın alma sonrası: kart punch-scale 1.0→1.08→1.0 (0.2 s), pip dolum, coin sayacı tween (0.3 s) — **animasyon, mantık oyunda**.
Boş durum: ilk açılışta "FIRLAT" en vurgulu; ilk yükseltme kartında `ICON_Rocket` ile "en uygun" rozeti (sadece UI sıralaması, veri `recommendedId`).

### 3.3 Şarj HUD (`Canvas_HUD_*` — Şarj fazı)
Aynı HUD canvas'ları, bileşenler faza göre aktif/pasif (`ChargeGroup`, `DriveGroup` CanvasGroup/SetActive).
```
Canvas_HUD_Static (order 10)
└─ SafeArea
   ├─ PauseBtn (anchor 1,1 pivot 1,1 120×120 x=-24 y=-24, ICON_Pause*) ✔
   └─ ChargeGroup_Static
      ├─ Gauge_Bg (UI_Gauge_Bg 512×256 → ölçek 1.8 = 920×460; anchor 0.5,0.18 pivot 0.5,0.5, ✘)
      └─ Hint (TMP Body "Göstergeyi yeşilde tut!" anchor 0.5,0.34; yalnızca tutorialDone=false) ✘
Canvas_HUD_Dynamic (order 11)  (GraphicRaycaster yok)
└─ SafeArea
   └─ ChargeGroup_Dynamic
      ├─ Gauge_GreenArc (UI_Gauge_ArcFill, Filled Radial180 Bottom, Color #39D353; fillOrigin/Amount = bölgenin başı/sonu → iki ayrı Image: "Arc_Red" #E53935 tüm üst bölge, "Arc_Green" yeşil aralık; ikisi Dynamic çünkü launch seviyesi genişliği değiştirir ama sadece Garaj çıkışında bir kez ayarlanır → **Static'e koyulabilir**, bu yüzden Static)
      ├─ Needle (UI_Gauge_Needle, pivot (0.5, 0.125), rot Z = Lerp(+90,-90,value01), ✘)
      ├─ Countdown (TMP H1 96 "03.750" anchor 0.5,0.12 — kadran altı; mspace 0.6em) 
      └─ TierPopup (TMP Display, anchor 0.5,0.6, fırlatma anında 0.8 s: scale 0.5→1.2→1.0, sonra fade)
```
Dokunma: araba üstüne basılı tut (3D raycast, UI değil). Basılıyken **ekran kenarlarında nabız (Image alfa 0→0.15 `#39D353` yeşilde)** — yeşil bölge "parlar" kuralı: kadran çerçevesinde glow sprite (Dynamic, ✘) alfa 0↔1, 0.15 s. Kırmızıda kadran kırmızı tint + 0.05 s shake (3 px).
Gauge pivotu merkez; Needle'ın parent'i **GaugeRoot** (anchor 0.5,0.18) ile hizalı tek pivot noktası.

### 3.4 Sürüş HUD
```
Canvas_HUD_Static (devam)
└─ SafeArea
   ├─ DriveGroup_Static
   │  ├─ FuelFrame (UI_Bar_Frame 256×64 sliced, anchor 0,0 pivot 0,0 size 360×72 pos (24, 232), ✘) + FuelIcon (ICON_FuelCan 96×96 solda)
   │  ├─ EndRunBtn (UI_Btn_Danger, anchor 0,0 pivot 0,0 size 360×120 pos (24, 24)) ✔  "END RUN"  — **onay yok**; yanlışlıkla basmayı önle: 0.4 s basılı-tut dolum (Image Filled çerçeve) veya yalnız yakıt <%… (oyun kuralı) — öneri: **basılı tut 0.4 s** (UI davranışı)
   │  └─ NitroBtn_Frame (UI_Btn_Action_Red 256×256 → 200×200 görsel, hit alanı 240×240 görünmez Image şeffaf ✔ , anchor 1,0 pivot 1,0 pos (-24, 24))
   └─ ZoneBanner (UI_Pill_Badge, anchor 0.5,1 pivot 0.5,1 size 560×96 y=-200; yalnız geçişte 2 sn: slide-down 0.25 s, bekle 2 s, slide-up) ✘
Canvas_HUD_Dynamic
└─ SafeArea
   ├─ Distance (TMP H1 96, anchor 0.5,1 pivot 0.5,1 y=-96; "1 240" + küçük "m" 48 — iki TMP ya da <size=50%>; tek komponent) ✘
   ├─ FuelFill (UI_Bar_Fill Filled Horizontal, FuelFrame içinde inset 8; renk eşikleri: >%35 `#39D353`, %15–35 `#FFD600`, <%15 `#E53935` + 0.5 s nabız) ✘
   ├─ NitroCharges (TMP 44 "x2", NitroBtn sağ-üst köşe rozet) ✘
   └─ NitroCooldownFill (Image Radial360 overlay on button, #12161D alfa 0.55) ✘
```
- NitroBtn durumları: **Normal** (charge>0), **Active** (nitro aktif: alev ikon + scale pulse 1.0↔1.06, 0.25 s loop, `UI_Btn_Action_Red` + cyan `#18F2FF` iç parıltı), **Pressed** §1.5, **Disabled/Empty** (0 şarj: `UI_Btn_Action_Dark` sprite swap, "refill" maliyeti göstermek **yoksa** bu yüzden gösterilmez; MVP'de refill UI'ı → §5 açık soru).
- Yakıt biterken: FuelIcon kırmızı yanıp söner (3 Hz, alfa 1↔0.4); ayrıca **titreşim/ikon + ses** (renk körü için şekil: ikon büyümesi).
- Mesafe kilometre taşında: Distance punch-scale 1.0→1.2→1.0 + `+50` coin toast (Overlay, yukarı süzül, 0.8 s).
- HUD sadeleştirme: Art Bible A7 — yalnız yukarıdaki 5 öğe (+Pause). Coin toplama sayacı yok, sonuç ekranında gösterilir (GDD'de HUD kritik bilgisi listesinde coin yok).

### 3.5 Duraklat (`Canvas_Pause`, Menu, order 25)
```
Canvas_Pause
├─ Dimmer (Image #12161D alfa 0.6, stretch, ✔ — dışına tıkla = Devam)
└─ SafeArea
   └─ Panel (UI_Panel_Dark; anchor 0.5,0.5 pivot 0.5,0.5 size 840×760)
      ├─ Title (TMP H2 64 "DURAKLATILDI", üst)
      ├─ Buttons (VerticalLayoutGroup spacing 24, padding 48, ChildControl H on, ChildForceExpand W on)
      │   ├─ ResumeBtn   (UI_Btn_Success, h=140) ✔ "DEVAM"
      │   ├─ RestartBtn  (UI_Btn_Primary, h=120)  "TEKRAR"  [GDD: tur ödülü hesabı oyunda — UI yalnız event gönderir]
      │   └─ GarageBtn   (UI_Btn_Danger,  h=120)  "GARAJ"
      └─ Toggles (Horizontal, alt: Ses, Titreşim; 120×120, ikon on/off)
```
Zaman: `Time.timeScale=0` → tüm UI tween'leri `unscaled`. Geri tuşu (Android Back) = Devam.

### 3.6 Sonuç (`Canvas_Result`, Menu, order 22)
```
Canvas_Result
├─ Dimmer (stretch #12161D alfa 0.5, ✘)
└─ SafeArea
   └─ Panel (UI_Panel_Dark, anchor 0.5,0.5 pivot 0.5,0.5 size 920×1320; giriş: aşağıdan kayar y=-1400→0, 0.45 s EaseOutBack — GDD: "kayarak girer")
      ├─ TierBanner (tier sprite 512×128, anchor 0.5,1 pivot 0.5,1 y=-24; Weak/Good/Great/PERFECT renkleri paletten) ✘
      ├─ DistanceBlock (anchor 0.5,1 y=-200)
      │  ├─ DistanceValue (TMP Display 140 "1 240 m"; sayaç tween 0→değer, 1.2 s, ease-out; tıkla = atla) 
      │  └─ NewBestBand (UI_Pill_Badge `#FFD600` Sliced, 480×96, "YENİ REKOR!", yalnız rekorda; konfeti VFX — UI değil, ParticleSystem world/ScreenSpace-Camera) 
      ├─ BestRow (Caption "BEST 1 100 m", ICON_Trophy)
      ├─ Breakdown (VerticalLayoutGroup spacing 12; sabit 3–4 satır; her satır UI_Panel_Card h=96)
      │   ├─ Row_Distance (ICON_Rocket | "Mesafe" | "+248")
      │   ├─ Row_Pickups  (ICON_Coin   | "Toplanan" | "+34")
      │   ├─ Row_Bonus    (ICON_Trophy | "Bonus" | "+50") — 0 ise **gizle** (SetActive false)
      │   └─ Row_Total    (sarı `#FFD600` metin, koyu panel; ayırıcı çizgi `#526075`)
      ├─ SuggestedUpgrade (UI_Panel_Card, h=176; GDD: "en ucuz yükseltme" → Garaj kartı şablonu kompakt; BuyBtn burada da satın alabilir; **tek öneri**) ✔
      └─ Footer (anchor 0,0–1,0, h=200)
         └─ AgainBtn (UI_Btn_Primary 720×160 pivot 0.5,0 y=24, ana CTA) ✔ "TEKRAR FIRLAT"
         └─ GarageLink (text-button 96 yükseklik, ikincil: "GARAJ") ✔
```
Sıralı reveal (stagger 0.15 s): Tier → Distance sayacı → Best/NEW BEST → Satırlar tek tek (coin sayacı tık sesi) → Öneri kartı → CTA. **Atlama**: ekrana dokun = tüm tweenleri bitir. CTA, ilk 0.6 s'de bile **aktif** olmalı (tur-arası hız hedefi 10 sn).
Durumlar AgainBtn: Normal (nabız glow 1.0↔1.03 idle 1.2 s) / Pressed / Disabled yok (her zaman aktif).

### 3.7 Toast / Overlay (`Canvas_Overlay`, order 30)
Toast prefab (UI_Pill_Badge, anchor 0.5,0.75), havuzlu (≤3). Fade ekran geçişi: tam ekran siyah-mavi `#12161D` Image + CanvasGroup (0.2 s out / 0.2 s in), `blocksRaycasts` geçiş süresince true.

## 4. Ekran Geçişleri (özet)
| Geçiş | Animasyon | Süre | Not |
|---|---|---|---|
| Garaj → Şarj | UpgradePanel aşağı kayar + TopBar yukarı çıkar, HUD fade-in | 0.3 s | Kamera oyunda |
| Şarj → Sürüş | ChargeGroup scale-out 0.9+fade, DriveGroup fade-in; TierPopup | 0.25 s | |
| Sürüş → Sonuç | Dimmer fade + Panel slide-up; HUD DriveGroup kapanır | 0.45 s | "kısa sessizlik" GDD |
| Sonuç → Şarj (tekrar) | Panel slide-down, hızlı | 0.25 s | tek dokunuş |
| Menü açma/kapama | Panel scale 0.9→1 + alfa (EaseOutBack) / ters EaseInQuad | 0.2 / 0.15 s | |

## 5. Açık Sorular / Çakışmalar
1. **GDD kapsam dışı vs Art Bible kiti:** `ICON_VideoAd`, `UI_Btn_Action_Yellow` ("EXTRA FUEL") reklam/IAP gerektirir; GDD §8'e göre **MVP'de yok** → UI'a koymadım.
2. **Nitro refill:** `economy.nitroRefillBaseCost` var ama GDD'de refill UX'i tanımlı değil. Önerim: `NitroBtn` 0 şarjda "Dark" durumda ve (varsa) küçük coin etiketiyle refill; onay sürüş ortasında akışı bozar → **onayı game-design vermeli**.
3. **Yön:** Portrait varsayıldı; landscape tercih edilirse HUD/ergonomi tablosu yeniden çizilir.
4. Eksik asset (Art Bible'da yok, 2D Artist'ten istenecek): `ICON_Gear`, `ICON_Pause`, tier başlık sprite'ları (listede P0 var), glow sprite, 9-slice `UI_Toggle`. Yeni renk önerilmedi.
5. Lokalizasyon: TR/EN; "END RUN HERE" GDD metni korunmalı (kısaltma yok).
