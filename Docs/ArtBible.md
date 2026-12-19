# Launch Your Car — Art Bible v4.0 (Toybox Stunt + Soft Stylized Hyper-Casual UI)

Kaynak: `Assets/Concepts/ConceptV2_HeroGameplay.png`, `ConceptV2_3Biomes.png`, `ConceptV4_HyperCasual_CoreHUD.png`, `ConceptV4_HyperCasual_GarageSkill.png`, `ConceptV2_Cars_Set1-2.png`, `Docs/GDD_MVP.md`.
Not: Oyun **3D stylized low-poly**; "2D" UI dili = **Soft Stylized Hyper-Casual** (*Pocket Champs / Voodoo / SayGames* çizgisi: krem-beyaz yumuşak *squircle* paneller, **sert siyah kontursuz** jöle/kil 3D butonlar, katlı soft-3D kurdeleler ve el yapımı soft-3D clay ikonlar).

## 1. Görsel Kimlik (tek cümle)
"Pixar-meets-Hot-Wheels *Toybox Stunt Arcade*: yumuşak köşeli temiz low-poly dünya, koyu nötr asfalt stunt pisti (`#3A4354`), parlak güneşli gökyüzü, 3 katmanlı yan çevre, parlak emaye kalın konturlu UI."

## 2. Renk Paleti (HEX)
Mevcut `TEX_PaletteAtlas` (16×16 px hücre) ile uyumlu; yeni renk eklemeden önce buraya yazılır.

| Rol | Ad | HEX |
|---|---|---|
| Zemin – Meadow üst | Çimen | `#8DE02A` (atlas'ın üst şeridindeki lime hücreyle eşleştir, doğrula) |
| Zemin – Meadow yan | Toprak | `#9E6830` / `#D49B54` |
| Zemin – Desert | Kum | `#F0D080` |
| Zemin – Snow | Kar | `#F5F8FA` / `#E2E9F0` |
| Ağaç | Yaprak koyu / açık | `#3A8A45` / `#5BB86B` |
| Gövde/ahşap | Kahve | `#6E4420` |
| Gökyüzü üst | Mavi | `#6CC4F2` |
| Gökyüzü ufuk | Açık mavi | `#D8F0FF` |
| Su | Turkuaz | `#3FC8F0` (Audit A4: şu an fazla neon) |
| Araba gövde (starter) | Mint | `#8CE0B0` |
| Araba gölge tonu | Mint koyu | `#67B98B` |
| Cam | Lacivert | `#3A5F8A` / `#6392C2` |
| Lastik / kontur | Koyu | `#1C212A` / `#12161D` |
| Jant / vurgu | Sarı | `#FFD600` / `#FFC400` |
| Aksiyon (nitro/uyarı) | Turuncu | `#FF6F1A` / `#FF8A1E` |
| Tehlike / kırmızı bölge | Kırmızı | `#E53935` / `#FF3838` |
| Başarı / yeşil bölge | Yeşil | `#39D353` |
| Nitro/enerji | Camgöbeği | `#18F2FF` |
| UI panel | Gece mavisi | `#232B38` / `#333C4A` / `#526075` |
| UI metin | Beyaz | `#FFFFFF` (kontur `#12161D`) |

**Kural:** Bir sahnede ≤ 6 ana renk ailesi; vurgu renkleri (sarı/turuncu/kırmızı/camgöbeği) ekranın ≤ %10'unda.
**Değer hiyerarşisi:** Oyuncu araba (en yüksek kontrast + doygunluk) > etkileşimli objeler (coin, fuel, rampa) > engeller > dekor > zemin/gökyüzü (en düşük).

## 3. Işık / Gölge
- Tek yönlü güneş: **sol-üst-ön**, yaklaşık Euler (50°, −30°, 0).
- Gölge: yumuşak **blob shadow** (`TEX_BlobShadow`), alfa max %45, renk `#12161D`. Gerçek gölge yok (mobil).
- Yüzey gölgelemesi: üst yüzey en açık, ön yüz −%15, yan yüz −%30 değer (palet atlasında açık/koyu çiftleri kullan).
- Ambient: gökyüzü rengine hafif mavi (`#B8D8F0`), karanlık ton asla saf siyah olmaz.
- Ufuk: sis `#D8F0FF`, yoğunluk düşük; kamera mesafesinde zemin–gökyüzü geçişi yumuşak.

## 4. Çizgi (Outline) ve Doku Dili
- 3D model: kontur yok, bevel (yuvarlatılmış kenar) ile okunaklılık. Araba için opsiyonel inverted-hull outline: 1.5–2 px ekran kalınlığı, `#12161D`.
- UI: kontur dış **4 px @1080p** (`#12161D`), metin gölgesi alt-yön **3 px**.
- Doku: yüzeyde sadece `TEX_BlockyStudMask` tipi tekrar eden "stud" deseni, düşük kontrast (±8% değer). Gürültü/fotoğraf dokusu yok.
- Şekil dili: yuvarlak-kare (köşe yarıçapı = kısa kenarın %15–25), UI'da pill/rounded-rect.

## 5. Siluet ve Okunabilirlik
- Test: Her asset 64 px'e küçültülüp siyah doldurulduğunda tanınmalı.
- Engeller (cone/crate/wall) araba renginden (mint) ve zeminden belirgin ayrılır: turuncu, kahverengi-sarı, gri-mavi.
- Toplanabilirler (coin sarı, fuel kırmızı-sarı) hafif parlayan + dönen; her zaman açık zemin üzerinde koyu kontur.
- Rampa/booster: zeminden %25 daha açık/doygun, booster `#FFD600` ok deseni (`TEX_BoostChevron`).
- Uzakta (>60 m) detaylar kaybolur; yalnızca ana renk blokları kalmalı.

## 6. UI Hiyerarşisi
1. Şarj kadranı / geri sayım (merkez-alt, en büyük)
2. Mesafe (üst-orta, 48–56 pt)
3. Benzin + nitro (alt köşeler, ≥ 96×96 px dokunma alanı)
4. "END RUN HERE" / Yükselt butonları (sonuç ekranında tek baskın CTA)
5. Bölge adı (geçişte 2 sn, üst-orta, ≤ 1 satır)
- Font: kalın, yuvarlak sans (örn. Lilita One / Fredoka Bold), tek aile.
- Metin kontrastı ≥ 7:1; beyaz + koyu kontur; sarı metin sadece koyu panel üstünde.
- Süsleme yok: panel kenarı + ikon + sayı yeterli. Parıltı yalnızca durum bildirir (yeşil bölge, rekor).

## 7. Unity Teknik Standartları

### 7.1 Genel
- Kamera referansı: **Canvas Scaler → Scale With Screen Size, 1080×1920 (portrait) veya 1920×1080 (landscape — tek yönü kilitle), Match 0.5**.
- UI sprite **PPU = 100** (1 px = 0.01 birim; UI için önemsiz), dünya-uzayı 2D efekt sprite'ları **PPU = 128**.
- Boyutlar **Power of Two** (veya 4'ün katı); atlas başına max **2048×2048** (mobil güvenli).
- Sprite Atlas: `UI_Common`, `UI_Icons`, `VFX_Sprites`, ayrı **Include in Build + Allow Rotation off + Tight Packing off + Padding 4**.

### 7.2 Import Settings

| Asset türü | Texture Type | Filter | Mipmaps | Compression (iOS / Android) | PPU | Diğer |
|---|---|---|---|---|---|---|
| Palet atlas (3D albedo) | Default | **Point** | Kapalı | **None / Normal** (bandsız renk) | – | Wrap Clamp, sRGB on, Max 256 |
| UI sprite / ikon | Sprite (2D and UI) | Bilinear | Kapalı | ASTC 6×6 / ASTC 6×6 (keskin kenar için ikon: 4×4) | 100 | Mesh Type **Full Rect** (9-slice için) |
| UI logo / büyük arka plan | Sprite | Bilinear | Kapalı | ASTC 6×6 | 100 | Max 2048 |
| VFX sprite (alev, duman, chevron) | Default veya Sprite | Bilinear | **Açık** (dünya uzayı) | ASTC 6×6 | 128 | Alpha Is Transparency, **Premultiply** yok |
| Blob shadow | Default | Bilinear | Kapalı | ASTC 6×6 | – | Wrap Clamp, alfa kanalı |
| Tiling doku (stud mask) | Default | Bilinear | **Açık** | ASTC 6×6 | – | Wrap **Repeat**, Aniso 1 |
| Loading/Splash | Sprite | Bilinear | Kapalı | ASTC 8×8 (büyük görsel) | 100 | Max 2048 |

### 7.3 Pivot
- Dünya sprite'ları (ağaç, tabela, dekal): **Bottom Center** (0.5, 0).
- Coin/fuel ikon efektleri, VFX: **Center** (0.5, 0.5).
- UI butonları/paneller: Center; ibre (needle): **Custom (0.5, 0.1)** — dönme ekseni tabanda.
- Hız çizgileri: Left Center (0, 0.5).

### 7.4 9-Slice ve Pivot Tablosu (Üretilen UI Kit — `Assets/Art/UI/`)

Tüm UI sprite'ları: **Texture Type:** `Sprite (2D and UI)`, **Sprite Mode:** `Single`, **PPU:** `100`, **Filter Mode:** `Bilinear`, **Mipmaps:** `Kapalı`, **Alpha Is Transparency:** `Açık`, **Mesh Type:** `Full Rect`, **Compression:** `ASTC 6×6` (ikonlar için keskin kenar istenirse `ASTC 4×4`).

#### `Assets/Art/UI/Panels/` (9-Slice Ready, Metinsiz — TMP ile kullanılır)

| Sprite | Boyut | 9-Slice Border (L, B, R, T) | Image Type | Kullanım |
|---|---|---|---|---|
| `UI_Btn_Primary.png` | 256×128 | **38, 42, 38, 36** | Sliced | Ana CTA ("LAUNCH!") — mat-saten mango clay (parlama bandı yok) |
| `UI_Btn_Success.png` | 256×128 | **38, 42, 38, 36** | Sliced | Alınabilir yükseltme ("BUY" / "UPGRADE") — mat-saten nane clay |
| `UI_Btn_Danger.png` | 256×128 | **38, 42, 38, 36** | Sliced | "END RUN" — mat-saten mercan clay |
| `UI_Btn_Blue.png` | 256×128 | **38, 42, 38, 36** | Sliced | İkincil mavi aksiyon ("ARAÇLAR" / "TUNE") — mat-saten gök mavisi |
| `UI_Btn_Square_Blue.png` | 128×128 | **32, 36, 32, 32** | Sliced | Üst-sağ krem-beyaz kare Pause / Settings tabanı |
| `UI_Btn_Action_Yellow.png` | 256×256 | **56, 60, 56, 54** | Sliced | Ödüllü Reklam / "EXTRA FUEL" (mat-saten) |
| `UI_Btn_Action_Red.png` | 256×256 | **56, 60, 56, 54** | Sliced | "NITRO" aksiyon butonu (mat-saten) |
| `UI_Btn_Action_Dark.png` | 256×256 | **56, 60, 56, 54** | Sliced | Pasif / kilitli aksiyon butonu (soft gri-mavi) |
| `UI_Tab_Active.png` | 256×96 | **36, 30, 36, 28** | Sliced | Aktif sekme (mat-saten mavi, 9-slice büzülmez) |
| `UI_Tab_Inactive.png` | 256×96 | **36, 30, 36, 28** | Sliced | Pasif sekme (krem-beyaz) |
| `UI_Hold_Progress.png` | 256×128 | 32, 24, 32, 24 | Filled (Horizontal) | `END RUN HERE` 0.4 sn basılı-tut beyaz dolgu katmanı |
| `UI_Radial_Cooldown.png` | 256×256 | – | Filled (Radial 360) | `BTN_Nitro` bekleme karartma maskesi (Color: `#12161D` %60 alfa) |
| `UI_Panel_Dark.png` | 256×256 | **56, 56, 56, 56** | Sliced | Krem-beyaz (`#FFFFFF`) yumuşak *squircle* ana modal paneli (iç metin: koyu lacivert `#2B3A55`, siyah stroke yok!) |
| `UI_Panel_Card.png` | 256×128 | **42, 42, 42, 42** | Sliced | Açık bulut mavisi (`#EDF3FA`) iç kart yuvası |
| `UI_Pill_Badge.png` | 256×96 | **36, 30, 36, 28** | Sliced | Krem-beyaz yüzen coin/rekor/sekme kapsülü (büzülme yok, iç metin: `#2B3A55`) |
| `UI_Pill_Prestige.png` | 256×96 | **36, 30, 36, 28** | Sliced | Mat-saten lavanta + ince altın kenarlı `"Yeniden Doğuş X"` rozeti |
| `UI_Bar_Frame.png` | 256×64 | 28, 20, 28, 20 | Sliced | Benzin / yükleme barı çerçevesi |
| `UI_Bar_Fill.png` | 128×48 | 20, 16, 20, 16 | Sliced / Filled (Horizontal) | Beyaz dolgu — Unity Image Color ile boyanır: Yeşil `#39D353` → Sarı `#FFD600` → Kırmızı `#E53935` |

#### `Assets/Art/UI/Gauge/` (Modüler v4.0 Soft White-Clay Şarj Kadranı + 3 Kademeli Para Çarpanı Barı)

| Sprite | Boyut | Pivot / Border | Image Type | Not |
|---|---|---|---|---|
| `UI_Gauge_Bg.png` | 512×256 | Center (0.5, 0.5) | Simple | Krem-beyaz soft-clay kadran gövdesi + 7 beyaz kademe ayırıcısı |
| `UI_Gauge_ArcFill.png` | 512×256 | Center (0.5, 0.5) | Filled → Radial 180 (Bottom) | İç yuvaya (`r_in=122, r_out=180, cy=224`) 1 piksel hassasiyetle oturan beyaz yay; yeşil (`#38D989`) ve mercan (`#FF5D73`) bölge |
| `UI_Gauge_Needle.png` | 64×256 | **Custom (0.5, 0.16)** | Simple | Yumuşak 3D turuncu ibre + beyaz kil göbek (`−90° .. +90°`) |
| `UI_Gauge_MultSeg_Bg.png` | 256×64 | Border `28, 18, 28, 18` | Sliced | Kadran üstü 3 beyaz yumuşak kapsül çarpan barı yuvası |
| `UI_Gauge_MultSeg_Fill.png` | 256×48 | Center (0.5, 0.5) | Filled → Horizontal | Beyaz jöle dolgu; Bar 1 `#38D989`, Bar 2 `#FFC83D`, Bar 3 `#FF8A1E` |

#### `Assets/Art/UI/Icons/` (256×256 Şeffaf PNG, Pivot Center, `#12161D` Kontur — Toplam 24 İkon)
- **HUD & Navigasyon:** `ICON_Coin`, `ICON_FuelCan`, `ICON_NitroFlame`, `ICON_Rocket`, `ICON_Trophy`, `ICON_VideoAd`, `ICON_Gear`, `ICON_Pause`, `ICON_Restart`, `ICON_Garage`, `ICON_CarGarage` (araç seçici), `ICON_Close`
- **Ayarlar & İlerleme:** `ICON_SoundOn`, `ICON_SoundOff`, `ICON_HapticOn`, `ICON_HapticOff`, `ICON_CheckeredFlag`, `ICON_Gift`, `ICON_Lock`, `ICON_Star`
- **Upgrade:** `ICON_Speedometer` (`speed`), `ICON_Launch` (`launch`), `ICON_Wings` (`wings`), `ICON_BigTire` (`big_tires`) — ayrıca `fuel` için `ICON_FuelCan`, `income` için `ICON_Coin`, `nitro` için `ICON_NitroFlame`.

#### `Assets/Art/UI/Banners/` (Katlı 3D Kurdele Banner'lar — `512×160`, TMP ile kullanılır)
- **Tier & Rekor (`512×160`):** `UI_Banner_NewBest`, `UI_Banner_Perfect` (altın + yıldız perçinli), `UI_Banner_Great` (zümrüt yeşil), `UI_Banner_Good` (gök mavisi), `UI_Banner_Weak`.
- **Bölge Geçiş (`512×160`):** `UI_Banner_Zone_Valley` (zümrüt yeşil), `UI_Banner_Zone_Canyon` (sıcak terakota), `UI_Banner_Zone_Alpine` (gök mavisi).
- **Image Type:** `Simple` (`Preserve Aspect: On` — katlı 3D kurdele kıvrımları bozulmaz).

#### `Assets/Art/UI/VFX/` (Beyaz Renklendirilebilir UI Efektleri)
- `UI_Glow_Soft.png` (`256×256`, yumuşak dairesel parlama — yeşil bölge `#39D353`, altın `#FFD600`, nitro `#18F2FF` ile boyanır; Compression: `None` veya `ASTC 4×4` önerilir).
- `UI_Glow_Starburst.png` (`512×512`, 12 ışınlı dönen starburst — `PERFECT!` ve `NEW BEST!` arkasında düşük hızda döndürülür).

#### `Assets/Art/UI/Controls/` (Ayarlar Toggle Bileşenleri)
- `UI_Toggle_Track.png` (`128×64`, `Sliced`, Border: `30, 16, 30, 16` — beyaz taban; Unity Image Color ile Açık: `#39D353`, Kapalı: `#333C4A`).
- `UI_Toggle_Knob.png` (`64×64`, `Simple`, Pivot Center — açma/kapama topuzu).

#### `Assets/Art/UI/SkillTree/` & `Assets/Art/UI/Icons/Skills/` (Altıgen Yetenek Ağacı & Prestij — Ayrı `UI_SkillTree` Atlası ≤ 1024²)
- **Dal Renk Ayrımı (HEX):** Kök `#FFD600` · Ekonomi `#FFC400` · Hız `#4BB6F5` · Hava `#39D353` · **Smash `#FF4D5E`** *(mor çakışması çözüldü)* · **Prestij / PP `#9333EA` + `#FFD600`**.
- **Altıgen & Prestij UI (`Assets/Art/UI/SkillTree/`):**
  - `UI_Hex_Base.png` (`256×256`, beyaz renklendirilebilir — 4 dal rengi + kilitli `#283242` için tek sprite)
  - `UI_Hex_Frame_Max.png` (`256×256`, altın MAX çerçevesi), `UI_Hex_Frame_Selected.png` (`256×256`, seçili mavi-beyaz çerçeve)
  - `UI_Hex_Line.png` (`128×32`, `Sliced`, Border: `16, 8, 16, 8` — beyaz renklendirilebilir bağlantı çizgisi)
  - `UI_Badge_Alert.png` (`64×64`, sağ üst kırmızı `!` alınabilir bildirim rozeti)
  - `UI_Pill_Prestige.png` (`256×64`, `Sliced`, Border: `32, 16, 32, 16` — mor-altın `"Yeniden Doğuş X"` rozeti)
  - `UI_Btn_Prestige.png` (`256×128`, `Sliced`, Border: `40, 48, 40, 40` — mor-altın `"PRESTİJ YAP"` ana butonu)
  - `TEX_HexGrid_Bg.png` (`256×256`, `Default`, **`Wrap: Repeat`**, Mipmaps Off — koyu arduvaz `#1B2332` altıgen arka plan)
- **Yetenek & Prestij İkonları (`Assets/Art/UI/Icons/Skills/`, `256×256` RGBA):** `ICON_PrestigePoint`, `ICON_Rebirth`, `ICON_Magnet`, `ICON_CoinStack`, `ICON_WheelRoll`, `ICON_Ramp`, `ICON_Trampoline`, `ICON_Planet`, `ICON_SmashFist`, `ICON_DiscountTag`.

#### `Assets/Art/VFX/` (Dünya & Ekran VFX Sprite'ları — PPU 128, Bilinear, Alpha Is Transparency On, ASTC 6×6)
- `VFX_SmokePuff.png` (`256×256`) — Beyaz stilize duman/toz bulutu (egzoz: `#526075`, çöl iniş tozu: `#D49B54`, çayır/kar iniş tozu: `#F5F8FA` ile boyanır).
- `VFX_NitroFlame.png` (`256×256`) — Katmanlı turuncu-sarı-beyaz nitro alevi.
- `VFX_CrateSplinter.png` (`256×256`, 2×2 Texture Sheet Animation) — 4 blok ahşap kıymık (`crate` kırılma partikülü).
- `VFX_Confetti.png` (`256×256`, 2×2 Texture Sheet Animation) — 4 beyaz konfeti şekli (ParticleSystem Random Color: `#FFD600`, `#39D353`, `#FF3838`, `#18F2FF`).
- `VFX_SpeedLine.png` (`256×64`, Pivot Left Center `0, 0.5`) — Ekran kenarı hız çizgisi.
- `VFX_Spark.png` (`128×128`) — Coin / fuel can / fırlatma anı 4 köşeli parıltı.

Kural: köşe yarıçapı < border; ortadaki alan düz renk/gradyan (desen yok).

## 8. Asset Listesi (üretim backlog'u)

**Var:** `TEX_PaletteAtlas`, `TEX_BlobShadow`, `TEX_BoostChevron`, `TEX_BlockyStudMask`.

| Kategori | Asset | Boyut | Öncelik |
|---|---|---|---|
| Logo | `LOGO_Main` (2:1), `ICON_App` 1024² (ve adaptive 432² safe-zone) | 1024×512 / 1024² | P0 |
| Yükleme | `SCR_Loading` (araba + yol + ilerleme barı) | 2048×1024 | P1 |
| HUD | Şarj kadranı (zemin, yeşil bölge, ibre), benzin ikonu, nitro ikonu, END RUN butonu | 512²/256² | P0 |
| HUD | Coin, fuel can ikonları | 128² | P0 |
| Sonuç | Panel, tier başlıkları (Weak/Good/Great/PERFECT), "NEW BEST" bandı | 512×128 | P0 |
| Upgrade | fuel / speed / income / launch / wings / big_tires / nitro ikonları | 128² | P0 |
| Dünya | Mesafe tabelası dekalı, cone/crate/wall_low dekalleri | 256² | P1 |
| VFX | Hız çizgisi, duman puff, kıvılcım, konfeti, nitro alev (sprite sheet 4×4) | 512² / 1024² | P1 |
| Bölge | Meadow/Desert/Snow başlık banner'ları | 512×128 | P2 |

## 9. Üretim Promptları (görsel üretim araçları için)
Ortak sonek: *"flat shaded low-poly mobile game UI, rounded chunky shapes, thick dark navy outline #12161D, soft top-left light, saturated cheerful palette, no text, no photo texture, transparent background, centered, 1:1"*

- **Logo:** "Game logo 'LAUNCH YOUR CAR', chunky rounded sans, yellow #FFD600 letters with orange #FF6F1A bottom shade, dark navy outline, a mint green monster truck jumping through the letter 'A', sky blue burst behind. + ortak sonek"
- **App ikonu:** "App icon, mint green blocky monster truck mid-air with rocket exhaust, bright sky gradient #6CC4F2 to #D8F0FF, bold simple shapes readable at 48px, full-bleed square."
- **Yükleme ekranı:** "Loading screen, wide shot, blocky green meadow road floating over turquoise ocean, mint truck on a ramp, distant desert and snowy zones, empty area at bottom for progress bar, no text."
- **Şarj kadranı:** "Semi-circular tachometer gauge, dark panel #232B38, green zone #39D353 arc, red zone #E53935 arc, orange needle, thick outline, glossy highlight, layered parts separate."
- **Upgrade ikonları (set):** "Set of 7 matching icons: fuel can, speedometer, coin stack, launch pad, wings, big tire, nitro tank; same outline thickness, same light direction, one accent color each, on rounded square badge."

## 10. Tutarlılık Denetimi (Audit)

| # | Seviye | Bulgu | Önerilen düzeltme |
|---|---|---|---|
| A1 | Yüksek | `TEX_PaletteAtlas` 256² içinde kullanılmayan üst alan magenta (`#FF00FF`) placeholder idi. | **Uygulandı:** UV düzeni ve 256² boyut korunarak 53.248 magenta piksel nötr `#1C212A` ile temizlendi. |
| A2 | Yüksek | Showcase'te ufuk çizgisinde **koyu gri bant** (skybox altı/boş arka plan) ve su düzlemi bitiyor; konsept referansta ufuk açık mavi, sisli. | **Uygulandı:** `ArtShowcase.unity` ve `MainGame.unity` sahnelerinde fog + kamera arka plan rengi `#D8F0FF` olarak eşitlendi, `Ocean_Plane` ufuk ötesine büyütüldü. |
| A3 | Orta | Araba gövdesi mint (`#8CE0B0`), çimen yeşil; showcase'te çimen konsepttekinden daha soluk/kaynıyor. Araba–zemin kontrastı düşme riski. | **Uygulandı:** `MAT_Chunk_Meadow.mat` `_TopColor` değeri sarımsı-lime `#8DE02A` olarak güncellendi (mint araçtan ≥ 40° hue ayrımı). |
| A4 | Orta | Su fazla neon (`#3FC8F0`+ beyaz-mavi lekeler), düz renk lekeleri "UI" gibi okunuyor, yoldan dikkat çekiyor. | **Uygulandı:** `MAT_Water_Stylized.mat` içinde `_DeepColor` (`#48A9D6`) ve `_ShallowColor` (`#67BCE3`) doygunluğu düşürülüp kontrast dengelendi. |
| A5 | Orta | `BoostChevron` ve `BlockyStudMask` mipmap açık, `alphaIsTransparency` kapalı; chevron alfa kullanıyorsa kenarlarda halo çıkar. | **Uygulandı:** `TEX_BoostChevron.png.meta` `alphaIsTransparency: 1`. |
| A6 | Orta | `BlobShadow` Wrap=Clamp doğru, ama Default Compression (`Normal Quality`) alfa gradyanında banding yapabilir. | Compression `None` (128² küçük) — **uygulandı**. |
| A7 | Düşük | Concept'te UI bol detaylı (liderlik çubuğu, avatar, kuponlar); MVP kapsamı dışı. HUD kalabalığı okunurluğu düşürür. | MVP HUD'ı §6'daki 5 öğeyle sınırla. |
| A8 | Düşük | Showcase ölçeği: yol çok ince/uzun, araba tarafından bakınca detay kaybı; ağaç/palmiye boyutu tutarsız (palmiye ağaçtan büyük/küçük karışık). | Dünya ölçek tablosu: araba 1.0 birim = 1 "blok"; ağaç 3×, cone 0.5×, palmiye 3.5× blok. |
| A9 | Düşük | Dosya adlandırma: `TEX_`, `concept1` karışık. | `TEX_` (3D), `UI_`, `ICON_`, `VFX_`, `SCR_`, `LOGO_` önekleri; PascalCase. |

## 11. Sonraki Adımlar
1. A1, A2, A4 düzeltmeleri (en görünür hatalar).
2. P0 UI sprite setini üret (promptlar §9), sonra Sprite Atlas + import preset'leri kur.
3. Import preset'lerini Unity'de `Presets` olarak kaydet (§7.2 tablosu) — istersen ayar dosyalarını (.meta) ben güncelleyebilirim; C# yazmam.
