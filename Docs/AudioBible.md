# Launch Your Car — Audio Bible v0.1

Kaynak: `Docs/GDD_MVP.md` (v0.2), `Docs/ArtBible.md`, `Docs/UI_Spec.md`. Platform: **mobil, portrait, tek el, telefon hoparlörü + kulaklık**.
Kapsam: ses kimliği, asset listesi, mixer, import ayarları, üretim brief'leri. **Kod yok**; Developer'ın `AudioManager`'ına bağlanacak olay sözleşmesi §8'dedir. Mekanik/UI/görsel değişmez. Tüm sayılar başlangıç değeridir ve `AudioEventCatalog` (ScriptableObject/JSON) içinden okunmalı, koda gömülmemeli.

> Bu projede henüz `AudioManager`, mixer veya ses dosyası yok (`Assets/Audio/` yok). Bu belge sıfırdan kurulum içindir.

---

## 1. Sonik Kimlik

**Tek cümle:** "Oyuncak kutusundan çıkan, yumuşak köşeli, cıvıl cıvıl bir hız oyunu: ahşap/marimba sıcaklığı, kauçuk-plastik dokunuşlar, her başarıda parlayan küçük bir kıvılcım."

| Eksen | Karar | Görsel karşılığı (Art Bible) |
|---|---|---|
| Duygusal ton | Neşeli, cesur, "bir tur daha" iticiliği. Gerilim yok, kaybetme yok → hata sesleri **cezalandırmaz**, yumuşakça bilgilendirir | Doygun gökyüzü-çimen-sarı, yuvarlak köşe |
| Doku | Kauçuk, plastik, ahşap blok, tahta kasa, oyuncak motor. Gerçekçi V8 kükremesi **değil**; "büyütülmüş oyuncak motor" (sıcak, hafif tırtıklı, 2 zamanlı/elektrik karışımı) | Low-poly blok dünya |
| Enstrümantasyon (müzik) | Marimba, ukulele, pizzicato, glockenspiel/celesta, elektrik bas (yuvarlak), hafif sentez bas, parmak şıklatma, el çırpma, shaker, kick/snare "tok ve kuru" | — |
| Yasak | Sert testere sentez, uzun reverb kuyruğu, distorsiyonlu gitar, gerçekçi patlama/kaza, insan çığlığı/sesi, 6 kHz üstü uzun tiz tıslama (kulak yorgunluğu) | Süsleme yok kuralı |
| Harmonik dil | Majör/pentatonik ağırlık; tüm toplama/ödül sesleri **aynı pentatonik skalaya kilitli** (bkz. §4) | Vurgu renkleri ≤ %10 → vurgu sesleri de nadir ve parlak |
| Stereo | UI/SFX **2D, mono kaynak**; müzik ve ambiyans stereo. 3D spatialization **yok** (arkadan takip kamerası, hoparlör tek nokta) | — |

### 1.1 Frekans Haritası (spektral yer ayırma)

Telefon hoparlörü ~ 250 Hz altını vermez → karakteri **200 Hz–5 kHz** taşımalı; alt oktav yalnızca kulaklık bonusu.

| Bant | Sahip | Kural |
|---|---|---|
| < 100 Hz | Yalnız çarpma/fırlatma "thump" bonusu | Mobilde duyulmaz; bunsuz da çalışmalı. Yüksek-geçiren 40 Hz |
| 100–400 Hz | Motor gövdesi, müzik bas | Müzik basını motor temel frekansından ayır: motor 120–300 Hz, müzik bas 60–110 Hz |
| 400 Hz–2 kHz | Müzik gövdesi (marimba, ukulele), ambiyans | Ducking en çok burada hissedilir |
| 2–5 kHz | UI tıkları, coin, uyarı bip'leri, çarpma "snap" | **En okunur bant**; geri bildirim burada yaşar, müzik bu bandı −2 dB oyar (EQ notch) |
| 5–10 kHz | Kıvılcım/parıltı (coin chain, PERFECT) | Kısa tut (≤ 0.4 s), tekrarlı tiz yok |
| > 10 kHz | Yok | LPF 12 kHz; OGG boyutunu da düşürür |

### 1.2 Dinamik Aralık ve Seviye

Mobil hedef (Sony ASWG-R001 portable): **tümleşik −18 LUFS (±2), true peak ≤ −1 dBTP**. Dinamik aralık dar tutulur (hoparlör + gürültülü ortam): müzik 4–5 LU, SFX tepe farkı ≤ 12 dB.

| Katman | Kaynak dosya zirvesi | Mixer varsayılan | Algı hiyerarşisi |
|---|---|---|---|
| Stinger (Perfect/NewBest/Milestone) | −1 dBFS | 0 dB | 1 (en yüksek) |
| Motor + araç | −3 dBFS | −3 dB | 2 (oyunun kalbi) |
| UI + toplama | −3 dBFS | −4 dB | 3 |
| Çarpma/inişler | −2 dBFS | −3 dB | 3 |
| Müzik (sürüş) | −3 dBFS, ~ −22 LUFS stem toplamı | −8 dB | 4 |
| Ambiyans | −12 dBFS | −16 dB | 5 (hissedilir, fark edilmez) |

### 1.3 Bölgesel Ses Kimliği

| Bölge | BPM / Anahtar | Palet | His |
|---|---|---|---|
| Garaj | 96 / C maj | Ukulele, yumuşak marimba, parmak şıklatma, düşük tempo | Rahat atölye, "hazırlan" |
| Sunny Meadow (0–1000 m) | 112 / C maj | Akustik gitar-ukulele, marimba, shaker, el çırpma | Öğretici, parlak, açık hava |
| Sunny Desert (1000–2200 m) | 120 / D frig. dominant (D-Eb-F#-G-A-Bb-C) | Darbuka-tarzı perküsyon, pizzicato yaylı, ince "saz"-benzeri pluck, çan | Sıcak, hareketli, hafif egzotik |
| Snowy Peaks (2200+ m) | 126 / G maj | Celesta, glockenspiel, çıngırak (sleigh bells), yumuşak synth pad, yüksek enerji kick | Parlak, hızlı, "buz gibi" tınlama |

Tüm bölge stem'leri **kendi BPM'inde 16 bar**; bölge geçişleri bar çizgisinde yapılır (§5.3).

---

## 2. Ses Olay İsimlendirme Kuralları

- **Asset ID:** `<Kategori>_<Konu>_<Varyant>` PascalCase. Önekler: `UI_` arayüz, `VEH_` araç, `SFX_` dünya, `STG_` stinger, `AMB_` ambiyans, `MUS_` müzik. (Art Bible A9 stiliyle uyumlu.) Varyantlar `_01.._0N`.
- **Event ID:** küçük harf, nokta ayraçlı: `ui.click.primary`. Developer yalnız Event ID bilir, klip bilmez (§8).
- Varyasyon kuralı hepsi için: **tekrar eden son klibi seçme** (Avoid Repeating Last), aralık dışı değer yok.
- Pitch sütunu = `AudioSource.pitch` çarpanı (±1 yarım ton ≈ 0.944–1.059). Vol sütunu = klip taban seviyesi ± rastgele dB (mixer grubuna göre).

---

## 3. Audio Asset List

Süre = hedef kaynak uzunluğu. Loop: ◯ tek atış, ∞ döngü. "Var" = bakım/çekim varyasyon sayısı. "Poly" = aynı event'in aynı anda çalabileceği ses, "CD" = cooldown.

### 3.1 UI (mixer: `UI`)

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Poly / CD |
|---|---|---|---|---|---|---|---|---|
| `UI_Click_Primary` | `ui.click.primary` | Primary/Success buton `OnClick` (Yükselt, Başla, Devam) | 0.15 s | ◯ | 3 | 0.97–1.03 | 0 ±1 | 2 / 50 ms |
| `UI_Click_Launch` | `ui.click.launch` | Garaj "FIRLAT!" ve Sonuç "TEKRAR FIRLAT" | 0.35 s | ◯ | 2 | 0.98–1.02 | +1 ±1 | 1 / 300 ms |
| `UI_Click_Soft` | `ui.click.soft` | Tab, dişli, pause, GarageLink, toggle, dimmer dokunuşu | 0.10 s | ◯ | 3 | 0.95–1.05 | −3 ±1 | 2 / 50 ms |
| `UI_Toggle_On` / `UI_Toggle_Off` | `ui.toggle.on` / `.off` | Ses/Titreşim toggle | 0.15 s | ◯ | 1 | 0.98–1.02 | −2 | 1 / 80 ms |
| `UI_Pause_Open` / `UI_Pause_Close` | `ui.pause.open` / `.close` | Panel scale 0.9→1 (0.2 s) / ters (0.15 s) | 0.25 s | ◯ | 1 | 1.0 | −3 | 1 / – |
| `UI_Panel_SlideIn` | `ui.panel.in` | Sonuç paneli aşağıdan kayar (0.45 s) | 0.5 s | ◯ | 1 | 1.0 | −2 | 1 / – |
| `UI_Panel_SlideOut` | `ui.panel.out` | Sonuç → Tekrar (0.25 s) | 0.3 s | ◯ | 1 | 1.0 | −4 | 1 / – |
| `UI_Row_Pop` | `ui.row.pop` | Sonuç satırı reveal (0.15 s stagger) | 0.10 s | ◯ | 3 | 1.00 + 0.04×satırNo | −3 ±1 | 1 / 100 ms |
| `UI_Count_Tick` | `ui.count.tick` | Mesafe/coin sayaç tween (1.2 s) | 0.05 s | ◯ | 2 | **0.9→1.6** (sayaç ilerlemesi) | −6 ±1 | 1 / ≥ 66 ms (max 15 Hz) |
| `UI_Count_End` | `ui.count.end` | Sayaç değere ulaştı | 0.40 s | ◯ | 1 | 1.0 | −1 | 1 / – |
| `UI_EndRun_Hold` | `ui.endrun.hold` | END RUN basılı tut (0.4 s dolum) | 0.40 s | ◯ (dolum süresiyle senkron) | 1 | **0.8→1.4** (fill 0→1) | −3 | 1 |
| `UI_EndRun_Confirm` | `ui.endrun.confirm` | Dolum tamamlandı | 0.30 s | ◯ | 1 | 1.0 | −2 | 1 |
| `UI_EndRun_Cancel` | `ui.endrun.cancel` | Dolmadan bırakıldı | 0.15 s | ◯ | 1 | 1.0 | −5 | 1 |
| `UI_Buy_Success` | `ui.buy.success` | Yükseltme satın alındı (punch-scale 0.2 s) | 0.50 s | ◯ | 2 | 0.98–1.02 | 0 | 1 / 100 ms |
| `UI_Buy_Denied` | `ui.buy.denied` | Yetersiz bakiye / disabled buton | 0.20 s | ◯ | 1 | 0.97–1.03 | −3 | 1 / 200 ms |
| `UI_Upgrade_Pip` | `ui.upgrade.pip` | LevelPip dolumu | 0.12 s | ◯ | 1 | 1.00 + 0.03×seviye (maks 1.5) | −5 | 1 |
| `UI_Upgrade_Max` | `ui.upgrade.max` | Maks seviyeye ulaşıldı | 0.60 s | ◯ | 1 | 1.0 | −2 | 1 |
| `UI_Toast_Pop` | `ui.toast` | Toast / "+50 coin" | 0.20 s | ◯ | 2 | 0.98–1.04 | −4 | 2 / 150 ms |
| `UI_Zone_Banner` | `ui.zone.banner` | ZoneBanner slide-down (2 s) | 0.70 s | ◯ | 1 | 1.0 | −5 | 1 |
| `UI_Hint_Pop` | `ui.hint` | İlk 3 tur ipucu metni belirir | 0.30 s | ◯ | 1 | 1.0 | −6 | 1 |

### 3.2 Şarj Fazı (mixer: `SFX_Vehicle` / `Stinger`)

Şarj, "mekaniğin kalbi" (GDD §6): motor devri oyuncunun gözünü kadrandan ayırmadan ibre değerini **işitsel olarak** da okutur.

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Not |
|---|---|---|---|---|---|---|---|---|
| `VEH_Engine_Idle_Loop` | `veh.engine.idle` | Garaj CarStage, rampada bekleme (dokunma yok) | 2.0 s | ∞ | 1 | 0.97–1.03 (yavaş LFO) | −14 | Garajda −20 dB |
| `VEH_Charge_Rev_Low_Loop` | `veh.charge.rev` (low layer) | Araba basılı tutuluyor | 1.6 s | ∞ | 1 | **0.8→1.5** (needle01) | −8 | Needle < 0.55'te ağırlıklı |
| `VEH_Charge_Rev_High_Loop` | `veh.charge.rev` (high layer) | Aynı | 1.6 s | ∞ | 1 | **1.0→1.9** (needle01) | −8 | Needle > 0.40'ta girer, equal-power crossfade |
| `SFX_Charge_Riser` | `veh.charge.riser` | Şarj timer başladı (3.75 s) | 3.75 s | ◯ | 1 | 3.75 / `chargeDuration` | −14 | Hedefe senkron yükselir; launch anında biter |
| `VEH_Charge_Green_Loop` | `veh.charge.green` | İbre yeşil bölgede ("kadran parlar") | 1.0 s | ∞ | 1 | 1.0 | −12 | Fade in/out 0.15 s (kadran glow ile aynı); tonal, ana skalada |
| `VEH_Charge_Limiter_Loop` | `veh.charge.limiter` | İbre kırmızıda (rev-limiter patlaması) | 0.4 s | ∞ | 1 | 0.98–1.02 | −9 | Giriş 0.05 s; yeşile dönünce 0.1 s fade |
| `VEH_Charge_Release` | `veh.charge.release` | Parmak kalktı (ibre düşüyor) | 0.4 s | ◯ | 2 | 0.95–1.05 | −10 | CD 300 ms (nabızlı basıp bırakmada spam olmasın) |
| `VEH_Launch_Burst` | `veh.launch` | Süre 0, araba fırladı (FOV +8) | 0.9 s | ◯ | 2 | 0.97–1.03 | 0 | Rev loop'lar 0.05 s fade-out |
| `STG_Launch_Weak` | `stg.launch.weak` | Tier=Weak (q<0.25) | 0.6 s | ◯ | 1 | 1.0 | −4 | Düşen, "hımm" değil **yumuşak teselli**; negatif değil |
| `STG_Launch_Good` | `stg.launch.good` | Good | 0.8 s | ◯ | 1 | 1.0 | −2 | 2 nota yükselen |
| `STG_Launch_Great` | `stg.launch.great` | Great | 1.2 s | ◯ | 1 | 1.0 | −1 | 3 nota + parıltı |
| `STG_Launch_Perfect` | `stg.launch.perfect` | Perfect (q≥0.90) | 2.0 s | ◯ | 1 | 1.0 | 0 | 4 nota arpej + alkış/konfeti tınısı; starburst ile senkron |

### 3.3 Sürüş (mixer: `SFX_Vehicle`)

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Not |
|---|---|---|---|---|---|---|---|---|
| `VEH_Engine_Drive_Low_Loop` / `_High_Loop` | `veh.engine.drive` | Sürüş fazı, benzin > 0 | 2.0 s | ∞ | 1+1 | **0.9→1.6** (speed01), nitro +0.15 | −10 | 2 katman crossfade; hız dalgalanmasını 0.15 s smooth |
| `VEH_Nitro_Start` | `veh.nitro.start` | Nitro aktif | 0.7 s | ◯ | 2 | 0.97–1.03 | −2 | Sonic/"fsss-boom"; müziği duck eder |
| `VEH_Nitro_Loop` | `veh.nitro.loop` | `nitroDur` boyunca | 1.5 s | ∞ | 1 | 1.0 | −9 | Motor katmanına eklenir |
| `VEH_Nitro_End` | `veh.nitro.end` | Nitro süresi bitti | 0.5 s | ◯ | 1 | 1.0 | −6 | Tıslama + devir düşüşü |
| `VEH_Nitro_Empty` | `veh.nitro.empty` | 0 şarjda butona basıldı | 0.15 s | ◯ | 1 | 0.98–1.02 | −5 | CD 250 ms; ceza gibi değil, "boş" tık |
| `VEH_Roll_Grass_Loop` / `_Sand_Loop` / `_Snow_Loop` | `veh.roll.<yüzey>` | Yere temas; volume = speed01 × grounded | 2.0 s | ∞ | 1 | 0.9→1.3 (speed) | −18 | Yüzey değişiminde 0.3 s crossfade; sürtünme ×0.5 (kar) = daha "kaygan/uğultulu" |
| `VEH_Wind_Loop` | `veh.wind` | Havada veya speed01>0.6; vol=airborne+hız | 3.0 s | ∞ | 1 | 0.9→1.4 | −16 | Kanat açıkken +3 dB |
| `VEH_Ramp_Small` | `veh.ramp.small` | `ramp_small` çıkışı | 0.5 s | ◯ | 2 | 0.97–1.03 | −3 | Yukarı sweep |
| `VEH_Ramp_Big` | `veh.ramp.big` | `ramp_big` çıkışı + slow-mo (0.2 s) | 0.9 s | ◯ | 1 | 1.0 | −1 | Snapshot `SlowMo` ile birlikte (§5.2) |
| `VEH_Wings_Deploy` | `veh.wings.deploy` | Kanatlar açılır | 0.6 s | ◯ | 1 | 0.98–1.02 | −5 | Cihaz yoksa tetiklenmez |
| `VEH_Land_<Yüzey>_Soft` / `_Hard` | `veh.land.<grass\|sand\|snow>.<soft\|hard>` | İniş; `impact01` < 0.4 soft, ≥ 0.4 hard | 0.5 / 0.8 s | ◯ | 3 + 3 | 0.95–1.05 | −4 / −1 (+impact01 × 3 dB) | 6 asset × 3 var; CD 150 ms |
| `VEH_Land_Bounce` | `veh.land.bounce` | Büyük lastik sekmesi (`bounce > 0`) | 0.4 s | ◯ | 2 | 0.9–1.1 (lvl'e göre) | −6 | İniş sesinin üstüne eklenir |
| `SFX_Fuel_Low_Beep` | `sfx.fuel.low` | Benzin < %15 (ikon yanıp söner) | 0.18 s | ◯ (1.5 Hz tekrar) | 1 | 1.0 | −8 | İlk 6 tekrardan sonra −6 dB ve 0.5 Hz (yorgunluk); ikon 3 Hz yanar ama ses yarı hızda |
| `VEH_Engine_Stall` | `veh.engine.stall` | Benzin 0, motor kesildi | 1.4 s | ◯ | 1 | 1.0 | −3 | Devir düşüşü + "puf"; sürüş loop'ları 0.1 s fade |
| `VEH_Rollout_Stop` | `veh.rollout.stop` | Araba durdu (`speed<2` 1 sn) | 0.6 s | ◯ | 1 | 1.0 | −8 | Süspansiyon oturma tıkırtısı; "kısa sessizlik" başlar |
| `VEH_Engine_Restart` | `veh.engine.restart` | *(MVP+)* Reklamla +yakıt, motor ateşleme | 1.2 s | ◯ | 1 | 1.0 | −2 | GDD §4.4 aktif edilirse |

### 3.4 Dünya Nesneleri ve Ödüller (mixer: `SFX_World`)

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Poly / CD |
|---|---|---|---|---|---|---|---|---|
| `SFX_Coin_Pickup` | `sfx.coin` | `coin` toplandı | 0.25 s | ◯ | 3 (aynı nota, farklı tını) | **Merdiven (§4.1)** | −6 ±1 | 4 / 40 ms |
| `SFX_Coin_Sparkle` | `sfx.coin.sparkle` | Zincir ≥ 5 (üstüne eklenir) | 0.6 s | ◯ | 1 | 1.0 | −12 | 1 / 400 ms |
| `SFX_FuelCan_Pickup` | `sfx.fuelcan` | `fuel_can` (+1.5 sn) | 0.6 s | ◯ | 2 | 0.98–1.02 | −3 | 2 / 100 ms |
| `SFX_Cone_Hit` | `sfx.cone.hit` | `cone` çarpışma (−%10) | 0.35 s | ◯ | 3 | 0.92–1.08 | −5 | 3 / 80 ms |
| `SFX_Crate_Break` | `sfx.crate.break` | `crate` (−%25) | 0.6 s | ◯ | 3 | 0.94–1.06 | −3 | 2 / 80 ms |
| `SFX_Wall_Hit` | `sfx.wall.hit` | `wall_low` (−%40) | 0.8 s | ◯ | 2 | 0.95–1.05 | −1 | 1 / 150 ms |
| `SFX_BoostPad_Whoosh` | `sfx.boostpad` | `boost_pad` (1.5 s) | 0.9 s | ◯ | 2 | 0.97–1.03 | −4 | 1 / 300 ms |
| `SFX_LaunchStation_Count` | `sfx.lstation.count` | `launch_station` 3-2-1 | 0.25 s | ◯ | 1 | 1.00 / 1.12 / 1.26 (3-2-1 sırasıyla) | −3 | 1 |
| `SFX_LaunchStation_Go` | `sfx.lstation.go` | İstasyon fırlatma (×1.8, 25°) | 1.2 s | ◯ | 1 | 1.0 | 0 | 1 / – |
| `SFX_Sign_Pass` | `sfx.sign.pass` | 100 m tabelasının yanından geçiş | 0.30 s | ◯ | 4 | 0.9–1.1 | −20 | 1 / 2 s; mesafe hissi, dikkat çekmemeli |

### 3.5 Stinger'lar (mixer: `Stinger`, müziği sidechain'le kısar)

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Not |
|---|---|---|---|---|---|---|---|---|
| `STG_Milestone_Minor` | `stg.milestone.minor` | 250 m ve 500 m | 1.0 s | ◯ | 1 | 1.0 | −2 | + `+N coin` toast sesi (`ui.toast`) |
| `STG_Milestone_Major` | `stg.milestone.major` | 1000 / 2500 / 5000 m | 2.0 s | ◯ | 1 | 1.0 | 0 | |
| `STG_Zone_Desert` / `STG_Zone_Snow` | `stg.zone.desert` / `.snow` | Bölgeye **ilk** giriş (ödül) | 2.5 s | ◯ | 1 | 1.0 | −1 | Bar çizgisine kuantize; sonra bölge müziği başlar |
| `STG_Result_Show` | `stg.result.show` | Sonuç paneli girişi | 1.0 s | ◯ | 1 | 1.0 | −2 | Panelin kayma sesinden 0.1 s sonra |
| `STG_NewBest` | `stg.newbest` | Yeni rekor bandı + konfeti | 2.5 s | ◯ | 1 | 1.0 | 0 | Alkış/konfeti dokusu; **yalnız rekorda** |

### 3.6 Ambiyans (mixer: `Ambience`)

| Asset ID | Event ID | Tetikleyen olay | Süre | Loop | Var | Pitch | Vol (dB) | Not |
|---|---|---|---|---|---|---|---|---|
| `AMB_Garage_Loop` | `amb.garage` | Garaj | 20 s | ∞ | 1 | 1.0 | −24 | Oda tonu, uzak alet tıkırtısı, tekrar fark edilmemeli |
| `AMB_Meadow_Loop` | `amb.meadow` | 0–1000 m | 30 s | ∞ | 1 | 1.0 | −22 | Kuş, hafif rüzgar, böcek |
| `AMB_Desert_Loop` | `amb.desert` | 1000–2200 m | 30 s | ∞ | 1 | 1.0 | −22 | Kuru rüzgar, uzak çıngırak, sıcak vızıltı |
| `AMB_Snow_Loop` | `amb.snow` | 2200+ m | 30 s | ∞ | 1 | 1.0 | −22 | Yumuşak ulumalı rüzgar, ince buz tınısı |

Bölge ambiyansı iki `AudioSource` arasında **3 s equal-power crossfade** ile geçer (mesafe eşiğinin 20 m öncesinden başlar).

### 3.7 Müzik (mixer: `Music`)

| Asset ID | Event ID | Durum | Süre | Loop | BPM / Anahtar | Not |
|---|---|---|---|---|---|---|
| `MUS_Garage_Loop` | `mus.garage` | Garaj, Duraklat | ~40 s (16 bar) | ∞ | 96 / C maj | Sürekli geri dönülen ekran: **bilerek sade**, düşük yoğunluk |
| `MUS_Meadow_L1_Base` / `_L2_Rhythm` / `_L3_Lead` | `mus.zone.meadow` | Sürüş 0–1000 m | 34 s (16 bar) | ∞ ×3 senkron | 112 / C maj | Stem'ler sample-hizalı, aynı uzunluk |
| `MUS_Desert_L1/2/3` | `mus.zone.desert` | Sürüş 1000–2200 m | 32 s | ∞ ×3 | 120 / D frig. dom. | |
| `MUS_Snow_L1/2/3` | `mus.zone.snow` | Sürüş 2200+ m (sonsuz tekrar) | 30.5 s | ∞ ×3 | 126 / G maj | |
| `MUS_Result_Loop` | `mus.result` | Sonuç paneli | ~20 s (8 bar) | ∞ | 96 / C maj | Garaj müziğiyle aynı anahtar/tempo (hızlı yeniden akış) |

Kapsam kontrolü: GDD ile 9 dünya objesi, 4 tier, 5 milestone, 3 bölge, şarj/sürüş/sonuç/pause/garaj akışı karşılandı. Dışarıda bırakılanlar: reklam, çoklu oyuncu, çoklu araba, kozmetik (GDD §8 dışı).

**Toplam MVP bütçesi:** ~ 95 klip (+ 15 müzik/ambiyans stem'i). Öncelik: P0 = §3.1 tıklar, §3.2, §3.3 motor/nitro/iniş, §3.4 coin/fuel/çarpışma, `STG_Result_Show`, `MUS_Meadow_*`, `MUS_Garage_Loop`. P1 = diğer bölgeler, yüzey çeşitleri, ambiyans. P2 = `SFX_Sign_Pass`, `VEH_Engine_Restart`.

---

## 4. Kulak Yorgunluğu Önleme ve Pitch Kuralları

Tur 25–60 s ve oyuncu günde yüzlerce tur oynar → sık tekrar eden sesler (tık, coin, motor, sonuç sayaç) en büyük yorgunluk kaynağıdır.

### 4.1 Coin Zinciri (artan pitch, GDD §6.5)

- Zincir sayacı `n`: son coin'den **≤ 0.8 s** içinde yeni coin gelirse `n+1`, aksi halde `n=0`.
- Pitch yarım ton merdiveni (majör pentatonik: 0, 2, 4, 7, 9, 12, 14, 16): `pitch = 2^(semi[n]/12)`, `n≥7`'de **16'da sabit kalır** (üstü ince/tiz olur) + `±0.01` mikro varyasyon. `n ≥ 5` → `SFX_Coin_Sparkle` ekle.
- Taban klibi **C5** civarında kaydedilir, tepe nota ~E6 olur (≈ 2.5× pitch; mobil hoparlörde net kalır).
- Aynı anda en fazla 4 coin sesi; 40 ms içinde gelen ikinci coin için ses yeniden tetiklenmez (yalnız `n` artar). Bir chunk'ta yoğun coin dizilimi "machine gun" olmamalı.
- Tüm coin sesi `−6 dB` altında kalır; sparkle yalnız zirveyi süsler.

### 4.2 Genel Varyasyon Kuralları

| Kural | Değer |
|---|---|
| Çoklu takım | Sık olaylar için ≥ 3 varyasyon (tık, coin, koni, kasa, iniş); nadir olaylar 1–2 |
| Seçim | Random, **son seçileni tekrar etme** (Audio Random Container: Avoid Repeating Last) |
| Pitch jitter | UI ±3 %, çarpma ±6–8 %, motor ±3 %. Tonal (coin, stinger) jitter yalnız ±1 % (nota kaymasın) |
| Volume jitter | ±1 dB UI, ±1.5 dB çarpma |
| Cooldown | Her event kendi CD'sine sahip (tablolar). Aynı event ≥ 3 kez / 0.2 s'de **çalmaz**, polyphony aşılırsa en eski ses çalınır |
| Sayaç tik | ≤ 15 Hz, kümülatif pitch 0.9→1.6, sonunda `UI_Count_End` (tüm sonuç animasyonunda tek "bitiş" duyulur) |
| Uyarı sesi | `sfx.fuel.low` 6 tekrar sonra azalır; sürüş boyunca sürekli bip yok |
| Sonuç sesleri | Sonuç reveal'i her turda aynı → `UI_Row_Pop` sırasına göre pitch; tüm turda toplam < 3 s ses |
| Motor | Loop'ta tek nokta tonu değil, **2 katman + LFO (±3 %, 0.7 Hz)**; ibre/hız değişimi kendisi varyasyon sağlar |
| Müzik | Garaj/Result loop'u yalnız ~40 s → sık dönülen ekran için **sade**, ritim çubuğu yok; sürüş stem'leri 16 bar (>30 s) |
| Atlama | Ekrana dokununca sonuç tweenleri biter → ilgili sayaç/reveal sesleri de keser (`StopGroup("ui.count")`) |

---

## 5. Unity Audio Mixer

### 5.1 Hiyerarşi

```
Master  (Attenuation -1.5 dB, Compressor: thr -6 dB / ratio 4:1 / atk 5 ms / rel 120 ms = limiter görevi)
├─ Music            [exposed: MusicVol]   (kullanıcı slider'ı)
│   └─ MusicDuck    [Duck Volume ← Send: Stinger, SFX_Vehicle/Nitro, vb.]  + Lowpass Simple [exposed: MusicLPF]
├─ SFX              [exposed: SfxVol]
│   ├─ SFX_Vehicle  (motor, nitro, wind, roll; Send → MusicDuck)
│   ├─ SFX_World    (coin, çarpışma, pickup, boost)
│   └─ Stinger      (STG_*; Send → MusicDuck yüksek seviye)
├─ UI               [exposed: UiVol]
└─ Ambience         [exposed: AmbVol]
```

- **Ducking kullanıcı slider'ını ezmesin:** kullanıcı `Music` grubunu, duck `MusicDuck` alt grubunu etkiler.
- **Tüm `AudioSource`'ların Output'u atanmalı;** boş output = slider/snapshot dışı. Prefab denetim listesi §9'da.
- Mixer efekt bütçesi (mobil CPU): **1× Duck Volume, 1× Lowpass Simple, 1× Compressor (Master)**. Reverb, Pitch Shifter, Echo/Flange **kullanma**. Slow-mo pitch düşüşü `AudioSource.pitch` çarpanı ile yapılır.
- Exposed parametreler: `MasterVol`, `MusicVol`, `SfxVol`, `UiVol`, `AmbVol`, `MusicLPF` (Hz), `DuckAmount` (dB). Settings slider 0..1 → `20·log10(slider²)` dB (0 → −80 / mute). Duraklat'taki "Ses" toggle = `MasterVol` mute, **Ayarlar** slider'ları = Music + SFX (UI/Ambience SFX ile birlikte).

Grup varsayılan seviyeleri (başlangıç):

| Grup | Seviye (dB) | Öncelik (AudioSource) | Max voice |
|---|---|---|---|
| Stinger | 0 | 0 | 2 |
| SFX_Vehicle | −3 | 30 | 8 |
| UI | −4 | 40 | 4 |
| SFX_World | −3 | 60 | 10 |
| Music | −8 | 100 | 3 stem + 1 geçiş (streaming) |
| Ambience | −16 | 150 | 2 |

Toplam eşzamanlı gerçek ses hedefi ≤ **24** (Project Settings > Audio: Max Real Voices 24, Virtual 128).

### 5.2 Snapshot'lar

| Snapshot | Ne zaman | Music | MusicLPF | SFX | Ambience | UI | Geçiş |
|---|---|---|---|---|---|---|---|
| `Garage` | Garaj / Hub | −6 dB | 22 kHz | −6 dB (motor idle −20) | −2 dB | 0 | 0.5 s |
| `Charge` | Şarj fazı (3.75 s) | −14 dB | **1800 Hz** | 0 | −6 dB | 0 | 0.25 s (motor devrine yer açar) |
| `Drive` | Sürüş fazı | 0 | 22 kHz | 0 | 0 | 0 | 0.15 s (fırlatmada "açılma" hissi) |
| `SlowMo` | Rampa slow-mo (0.2 s) | −3 dB | **1200 Hz** | −3 dB | −4 dB | 0 | 0.08 s giriş / 0.25 s çıkış (+ `AudioSource.pitch × 0.85`) |
| `RunEnd` | Roll-out ve durma ("kısa sessizlik") | **−80 dB** | 600 Hz | −6 dB (motor yok) | −4 dB | 0 | 0.4 s |
| `Result` | Sonuç paneli | −6 dB | 22 kHz | −8 dB | −10 dB | 0 | 0.3 s |
| `Pause` | Duraklat paneli | −10 dB | **800 Hz** | −80 dB | −12 dB | 0 | 0.15 s (unscaled) |
| `AdBreak` | *(MVP+)* reklam | −80 | – | −80 | −80 | −80 | 0.1 s |

Snapshot geçişi `TransitionTo` unscaled time kullanır (pause'da `timeScale=0`). Uygulama arka plana geçince `AudioListener.pause = true`, dönünce eski snapshot geri.

### 5.3 Müzik Sistemi ve Ducking Kuralları

**Sürüş müziği (dikey katmanlar):**

| Katman | Ne zaman açık | Aç/Kapa | Fade |
|---|---|---|---|
| L1 Base (bas + kick/shaker) | Fırlatmadan itibaren, her zaman | Fırlatma anı | 0.3 s giriş |
| L2 Rhythm (gitar/marimba/perküsyon) | `speed01 ≥ 0.55` veya nitro/`boost_pad`/`launch_station` aktif | Eşiğin altına inince 1.5 s sonra kapat (hysteresis) | 1 bar |
| L3 Lead (ana melodi + hi-hat) | Nitro aktif veya havada (`airborne`) veya `launch_station` | Kapanış 1.5 s gecikmeli | 1 bar |

- **Bar kuantizasyonu:** tüm katman açma/kapama ve bölge geçişleri `AudioSettings.dspTime` + `PlayScheduled` ile bir sonraki **bar** başında yapılır. Stem'ler aynı frame'de, aynı dsp zamanıyla başlatılır (ayrı başlatma drift yapar). Bölge geçişi: eski stem 1 bar'da fade-out, yenisi aynı bar'da fade-in.
- **Bölge değişimi:** `STG_Zone_*` sonrası yeni bölgenin L1'i; L2/L3 yoğunluk anlık durumdan devralınır.
- **Sonraki bölge ön yükleme:** mevcut bölgeye girişte bir sonraki bölgenin stem/ambiyans verisi arka planda yüklenir.
- **Yakıt biterken (< %15):** L3 kapanır, L2 −3 dB (gerilim yaratmadan sadeleşme); motor sönünce (`RunEnd`) stem'ler 0.4 s'de kapanır.
- **Run bitiş sırası (UI Spec §4):** durma → `RunEnd` (0.5 s tam sessizlik, ambiyans −4 dB) → `Result` snapshot + `ui.panel.in` + `stg.result.show` + `mus.result`.

**Ducking matrisi (müziği ve ambiyansı kısar):**

| Tetikleyen | Müzik (MusicDuck) | Ambiyans | Attack | Hold | Release | Yöntem |
|---|---|---|---|---|---|---|
| `Stinger` grubu (tier, milestone, zone, result, newbest) | −7 dB | −8 dB | 20 ms | 0.8–1.5 s | 500 ms | **Duck Volume** (Send ile otomatik) |
| `stg.launch.perfect` / `great` | −9 dB | −8 dB | 20 ms | 1.2 s | 600 ms | Duck Volume |
| `veh.nitro.start` | −3 dB | −6 dB | 30 ms | 0.3 s | 300 ms | Kod darbesi `DuckMusic(db, atk, hold, rel)` |
| `veh.land.*.hard`, `sfx.wall.hit` | −3 dB | – | 10 ms | 0.1 s | 400 ms | Kod darbesi (L2/L3 dibe vurma yok) |
| `sfx.fuel.low` | −2 dB (yalnızca ilk beep) | – | 20 ms | 0.2 s | 400 ms | Kod darbesi |
| `ui.*` | Duck yok | – | – | – | – | UI, müziği **kısmaz** (pompalama olmasın) |

> [!WARNING]
> Pumping riski: nitro/çarpma duck'ı dar tutuldu (−3 dB, release ≥ 300 ms). Duck'lar üst üste binerse toplam ≤ −10 dB, `DuckAmount` parametresi clamp'lenir. Coin, pickup ve `ui.*` ASLA duck tetiklemez.

---

## 6. AudioClip Import Ayarları

Genel: tüm klipler 16-bit WAV teslim edilir (master), Unity import **sıkıştırmayı yapar**. Dosya adı = Asset ID. Hedef: **toplam ses RAM ≤ 12 MB, APK/IPA etkisi ≤ 8 MB**.

| Kategori | Load Type | Compression | Quality | Sample Rate | Force To Mono | Preload Audio Data | Load In Background | Gerekçe |
|---|---|---|---|---|---|---|---|---|
| **Kısa SFX / UI** (≤ 0.5 s: tıklar, tick, çarpma, coin) | Decompress On Load | **ADPCM** (tonal ise Vorbis 70) | – / 70 | Override 22050 | ✔ | ✔ | ✘ | Anlık, sıfır decode gecikmesi; 22 kHz yeterli. **Tonal olanlar** (coin, bip, stinger) ADPCM'de gürültülenir → Vorbis |
| **Orta SFX** (0.5–3 s: nitro start, iniş, ramp, boost, stall) | Compressed In Memory | Vorbis | 60 | Override 32000 | ✔ | ✔ | ✘ | RAM tasarrufu, CPU kabul edilebilir |
| **Motor / sürekli loop'lar** (engine, roll, wind, charge loops, nitro loop) | Compressed In Memory | **ADPCM** | – | Override 22050 | ✔ | ✔ | ✘ | Sürekli çalar → en ucuz CPU; loop dikişi kayıpsız kalır |
| **Stinger'lar** (STG_*, 1–2.5 s, stereo gerekmiyor) | Compressed In Memory | Vorbis | 75 | Preserve (44100) | ✘ (stereo) | ✔ | ✘ | Duygusal an: tını önemli |
| **Ambiyans loop** (20–30 s) | Compressed In Memory | Vorbis | 45 | Override 24000 | ✔ | **✘** (bölge girişinde yükle) | ✔ | Düşük frekanslı doku, mono yeterli, RAM ucuz |
| **Müzik stem / loop** (30–40 s ×3 katman) | **Streaming** | Vorbis | 55 | Preserve (44100) | ✘ (stereo) | ✘ | ✔ | RAM'i şişirmez; stem sync `PlayScheduled` ile; geçişte en çok 6 akış (1 bar) |
| **UI sayaç / pip / ince tick** | Decompress On Load | ADPCM | – | Override 22050 | ✔ | ✔ | ✘ | Çok sık tetiklenir (CD ≥ 66 ms) |

Ek kurallar:
- **Loop dosyaları** sıfır-geçişli kesilmiş, ilk/son örnek sessiz değil; Vorbis loop'larında padding gap'i testle doğrula (müzikte loop noktası bar sınırına denk gelmeli). Streaming'te çok kısa kuyruk gecikmesi → `PlayScheduled` ile 0.1 s ön-planlama.
- **Android:** Project Settings > Audio: **System Sample Rate 48000** (cihaz native hızı, çıkışta resample tasarrufu), DSP Buffer Size **Good latency** (tıklar için; Best latency pil/CPU yer). iOS: 44100/Default.
- **Disable Unity Audio** yok; `Max Real Voices` 24, `Virtual` 128.
- Zon başına ses grupları **Addressables label** veya ayrı klasör: `Assets/Audio/{Music,SFX,UI,Ambience,Mixer}/<Bölge>/`.
- Eşleme: kısa tonal olmayan SFX ADPCM; tonal Vorbis. Kaliteyi cihazda dinleyip ±10 ayarla.

Bellek tahmini (yaklaşık): kısa SFX ~60 klip × 18 KB ≈ 1 MB; orta SFX ~25 × 60 KB ≈ 1.5 MB (sıkıştırılmış); loop'lar ~ 1 MB; stinger ~ 0.6 MB; ambiyans 4 × 150 KB ≈ 0.6 MB; müzik streaming (RAM ~ 0.2 MB tampon/stem). Toplam çalışma RAM'i ≈ 5–8 MB.

---

## 7. Davranış Haritaları (RTPC benzeri parametreler)

AudioManager bunları saf **float parametre** olarak alır; hesap karşılığı sunum katmanında.

| Parametre | Kaynağı (UI Spec event'i) | Aralık | Etki |
|---|---|---|---|
| `charge.needle01` | `OnChargeUpdated(needle01, timeLeft)` | 0–1 | Rev Low/High pitch + crossfade; 0.08 s yükseliş / 0.15 s düşüş yumuşatma |
| `charge.zone` | needle yeşil `[0.55, 0.75]` içinde / üstünde | enum: below, green, red | green loop fade, limiter loop fade |
| `charge.timeLeft` | `OnChargeUpdated` | 0–3.75 | Riser senkronu (pitch = 3.75/duration) |
| `drive.speed01` | hız ÷ (`vMax` × 1.5) | 0–1 | Motor pitch 0.9→1.6, roll pitch, wind seviyesi |
| `drive.airborne` | havada mı | bool | Wind +, roll −, L3 aç |
| `drive.surface` | zemin bölgesi | meadow / desert / snow | Roll loop + iniş varyantı |
| `drive.nitroActive` | nitro durumu | bool | Motor +0.15 pitch, nitro loop, L3 |
| `fuel01` | `OnFuelChanged(float01)` | 0–1 | <0.15 → fuel.low beep; 0 → stall |
| `music.intensity` | yukarıdaki katman kuralları | 0–3 (L1–L3) | Katman fade'leri; hysteresis 1.5 s |
| `count.progress01` | sonuç sayaç tween | 0–1 | Tick pitch |

---

## 8. AudioManager Sözleşmesi (Developer'a teslim)

Developer tarafı yalnızca bu dört çağrıyı sağlamalı; klip seçimi, pitch/volume jitter, cooldown, polyphony katalogdan gelir.

| Çağrı (mantıksal) | Anlam |
|---|---|
| `Play(eventId, [paramFloat])` | Katalogdaki kurallarla bir ses çalar (varyasyon/jitter/CD katalogda) |
| `Stop(eventId, fadeSeconds)` | Loop/sürekli olayı durdurur |
| `SetParam(paramId, float)` | §7 parametresini günceller (yalnız değer değişince) |
| `SetState(stateId, [transitionSeconds])` | Snapshot + müzik durumu: `garage, charge, drive, slowmo, runend, result, pause` |

**Olay → tetik eşlemesi** (mevcut UI/oyun event isimleriyle):

| Oyun/UI olayı | Ses aksiyonu |
|---|---|
| Garaj açıldı | `SetState(garage)`, `Play(mus.garage)`, `Play(amb.garage)`, `Play(veh.engine.idle)` |
| FIRLAT/TEKRAR tıklandı | `Play(ui.click.launch)`; `SetState(charge)` |
| Şarj başladı (dokunma) | `Play(veh.charge.rev)`, `Play(veh.charge.riser)`; `SetParam(charge.*)` |
| `OnChargeUpdated` | `SetParam(charge.needle01, …)`, zone değişince `veh.charge.green/limiter` Play/Stop |
| Parmak kalktı | `Play(veh.charge.release)` (CD 300 ms); rev loop düşer |
| Fırlatma | `Stop(veh.charge.*, 0.05)`, `Play(veh.launch)`, `Play(stg.launch.<tier>)`, `SetState(drive)` |
| Sürüş | `Play(veh.engine.drive)`, `Play(veh.roll.<surface>)`, `Play(veh.wind)`; `SetParam(drive.*)` |
| Coin / fuel_can | `Play(sfx.coin)` (zincir katalog+AudioManager iç durumu) / `Play(sfx.fuelcan)` |
| Çarpışma | `sfx.cone.hit` / `sfx.crate.break` / `sfx.wall.hit` |
| Rampa | `veh.ramp.small` / `veh.ramp.big` + `SetState(slowmo, 0.08)` → 0.2 s sonra `drive` |
| İniş | `Play(veh.land.<yüzey>.<soft\|hard>, impact01)`, bounce > 0 ise `veh.land.bounce` |
| Nitro | `veh.nitro.start` → `veh.nitro.loop`; bitişte `veh.nitro.end`; 0 şarj `veh.nitro.empty` |
| Boost pad / launch station | `sfx.boostpad`; `sfx.lstation.count` ×3 → `sfx.lstation.go` |
| Milestone / bölge | `stg.milestone.*` + `ui.toast`; `stg.zone.*` + `ui.zone.banner` |
| `OnFuelChanged` < 0.15 | `Play(sfx.fuel.low)` tekrar; 0 → `veh.engine.stall` |
| Tur bitti | `SetState(runend)` (0.5 s sessizlik) → `SetState(result)`, `ui.panel.in`, `stg.result.show`, `mus.result`; rekor ise `stg.newbest` |
| Sayaç | `ui.count.tick` (progress01) → `ui.count.end` |
| Buton basma | `ui.click.*` tipine göre (§3.1) |
| Duraklat | `SetState(pause)` / geri `SetState(önceki)` |
| Uygulama arka planda / çağrı | `AudioListener.pause`, geri gelince devam |

**`AudioEventCatalog` kayıt şeması (veri, kod değil):**

```json
{
  "eventId": "sfx.coin",
  "clips": ["SFX_Coin_Pickup_01", "SFX_Coin_Pickup_02", "SFX_Coin_Pickup_03"],
  "mixerGroup": "SFX_World",
  "loop": false,
  "volumeDb": { "base": -6, "jitter": 1.0 },
  "pitch": { "min": 1.0, "max": 1.0, "jitter": 0.01, "ladder": [0,2,4,7,9,12,14,16], "ladderResetSec": 0.8 },
  "selection": "randomNoRepeat",
  "maxVoices": 4,
  "cooldownMs": 40,
  "priority": 60,
  "spatial": "2D",
  "duckMusic": null
}
```

Yeni event eklemek = katalog satırı eklemek (kod değişikliği yok).

---

## 9. Üretim Brief'leri

### 9.1 Ortak Kurallar
- **Teslim formatı:** 44.1 kHz / 16-bit WAV, mono (müzik/ambiyans/stinger hariç stereo). Peak −1…−3 dBFS (bkz. §1.2), baş/son 5 ms fade, **kuyruk reverb'i yok**. SFX ham seviye çok sıcak olmasın; seviyeyi mixer ayarlar.
- **Şablon (SFX):** `<ses>, toy-like low-poly mobile game, playful and clean, tight transient, dry (no reverb tail), mono, no music, no voice, no background noise, 44.1kHz, {süre} seconds`
- **Şablon (Müzik):** `instrumental, no vocals, casual mobile racing game, playful warm {enstrümanlar}, {BPM} BPM, {anahtar}, seamless loop, 16 bars, no fade in/out, clean mix with headroom, mid-range focused (phone speaker friendly)`
- Varyasyonlar için aynı prompt'tan **3–4 üretim** al, seçilen takımın tembre/tepe seviyesini eşitle (±1 dB); tonal olanlar aynı nota/aynı pitch merkezli olsun.
- Her dosya için kaynak, lisans (CC0 / ticari kullanıma uygun / AI üretimi + araç/model adı), tarih bir `Docs/AudioLicenseLog.md`'e yazılır. AI üretimi için mağaza (Steam/Apple/Google) beyan gereksinimleri gözden geçirilmeli.

### 9.2 SFX Prompt'ları (öncelik sırasıyla)

| Asset | Prompt (EN) | Kütüphane arama anahtarları |
|---|---|---|
| `UI_Click_Primary` | "Soft rubbery button tap, short bright wooden marimba blip, 0.15s, friendly, slightly pitched up, no tail" | ui click soft, rubber button, wood tick |
| `UI_Click_Launch` | "Chunky toy ignition button: rubber press then tiny engine spark 'vrrp', 0.35s, energetic, bright" | start button, ignition click |
| `UI_Click_Soft` | "Very quiet felt tap, mellow, 0.1s, low-mid" | soft tap, ui subtle |
| `UI_Buy_Success` | "Cheerful two-note rising marimba + coin clink + sparkle, 0.5s, satisfying purchase" | purchase, upgrade, cash register soft |
| `UI_Buy_Denied` | "Gentle low 'bonk' wooden block with small downward pitch bend, 0.2s, not harsh" | denied, soft error, wood block |
| `UI_Count_Tick` | "Tiny dry wooden tick, 50ms, very short, clean transient" | counter tick, mouse tick |
| `UI_Count_End` | "Bright bell ding with short sparkle tail, 0.4s, cheerful" | ding, glockenspiel one shot |
| `UI_EndRun_Hold` | "Rising soft synth riser 0.4s, rubber-band stretch feeling, ends open for confirmation" | short riser, tension up |
| `UI_Panel_SlideIn` | "Soft cartoon whoosh upward slide with tiny bounce landing, 0.5s" | ui swoosh, panel slide |
| `VEH_Charge_Rev_Low_Loop` | "Toy engine idle revving loop, warm low-mid, rubber/electric hybrid, 1.6s seamless loop, steady, slight flutter, no gear changes" | small engine loop, rc car motor, electric kart |
| `VEH_Charge_Rev_High_Loop` | "Same toy engine at high RPM, brighter, tight, seamless loop 1.6s, no distortion" | high rev loop, go-kart rev |
| `SFX_Charge_Riser` | "Pitch-rising electronic riser 3.75 seconds, builds tension to a peak and ends abruptly, bright, clean, no impact at the end" | riser 4s, build up |
| `VEH_Charge_Green_Loop` | "Soft shimmering glassy pad loop, major pentatonic tone, 1s loop, airy, mid-high" | shimmer loop, sparkle pad |
| `VEH_Charge_Limiter_Loop` | "Rapid rev limiter stutter bursts, rubbery, 0.4s loop, urgent but friendly" | rev limiter, engine stutter |
| `VEH_Launch_Burst` | "Explosive toy rocket launch: fast whoosh, wheel-spin chirp, soft boom, 0.9s, dry" | launch whoosh, rocket start cartoon |
| `STG_Launch_Perfect` | "Triumphant four-note marimba/glockenspiel arpeggio with confetti pop and sparkle, 2s, bright" | success fanfare short, level up |
| `STG_Launch_Weak` | "Soft descending two-note wooden 'oh well' but warm and kind, not sad, 0.6s" | gentle fail soft |
| `VEH_Engine_Drive_Low_Loop` / `_High` | "Smooth toy-truck engine cruise loop, mid-pitched, steady, warm, 2s seamless, low and high variants" | engine cruise loop |
| `VEH_Nitro_Start` | "Cartoon nitro ignite: sharp 'fsss' gas hiss into soft sonic boom, 0.7s, bright" | nitro, turbo blow-off |
| `VEH_Nitro_Loop` | "Roaring flame/jet hiss loop with blue-flame sizzle, 1.5s seamless, mid-high" | jet flame loop |
| `VEH_Wind_Loop` | "Smooth wind rushing past camera, no whistling, 3s seamless loop, mid-range" | wind loop soft |
| `VEH_Roll_Grass_Loop` | "Rubber tires on soft grass, subtle crunchy rustle, 2s seamless loop, quiet" | tire grass, offroad light |
| `VEH_Roll_Sand_Loop` | "Tires through dry sand, soft hiss, 2s seamless loop" | sand drive loop |
| `VEH_Roll_Snow_Loop` | "Tires on fresh snow, muffled crunch and hush, 2s seamless loop" | snow tire loop |
| `VEH_Land_Grass_Soft` / `_Hard` | "Toy truck landing on grass: soft rubbery thud with small spring bounce / bigger heavy thump, 0.5 / 0.8s" | landing thud, bounce |
| `VEH_Land_Sand_Soft` / `_Hard` | "Same landing on sand: muffled puff with grain scatter" | sand impact |
| `VEH_Land_Snow_Soft` / `_Hard` | "Same landing on snow: soft cushioned 'fwump' with crystal sprinkle" | snow impact |
| `VEH_Land_Bounce` | "Cartoon spring boing, short, wooden, rising then falling, 0.4s" | boing, rubber ball bounce |
| `VEH_Ramp_Big` | "Epic cartoon launch ramp: rising whoosh with bright shimmer at top, 0.9s" | ramp jump swoosh |
| `VEH_Wings_Deploy` | "Quick mechanical unfolding 'shk-shk-whoomp' of foldable wings, 0.6s" | wing open |
| `SFX_Coin_Pickup` | "Pure bright coin blip, single note C5, sine/bell with tiny metallic click, 0.25s, no reverb" (3 timbres) | coin pickup arcade |
| `SFX_Coin_Sparkle` | "Short glittery chime cascade high register, 0.6s, quiet" | sparkle chime |
| `SFX_FuelCan_Pickup` | "Metallic can clunk + liquid glug + bright ding, 0.6s" | fuel pickup, ding |
| `SFX_Cone_Hit` | "Plastic traffic cone knocked over, hollow bonk then rolling clatter, 0.35s" | cone hit plastic |
| `SFX_Crate_Break` | "Wooden crate smash into light planks, cartoon, 0.6s, no gore" | wood crate break |
| `SFX_Wall_Hit` | "Heavy dull block impact on concrete-like wall with short rumble, 0.8s, controlled" | heavy thud, impact low |
| `SFX_BoostPad_Whoosh` | "Rising electronic whoosh with arrow-like sweep, 0.9s, bright" | boost pad, dash |
| `SFX_LaunchStation_Count` | "Single electronic countdown beep, clean sine, 0.25s" (3 pitch steps later by engine) | countdown beep |
| `SFX_LaunchStation_Go` | "Rocket sled launch burst with big whoosh, 1.2s, energy" | launch go |
| `SFX_Fuel_Low_Beep` | "Soft two-tone electronic warning blip, 0.18s, rounded, not alarming" | warning beep soft |
| `VEH_Engine_Stall` | "Engine dying: descending rev, sputters, final soft puff, 1.4s" | engine stall |
| `VEH_Rollout_Stop` | "Truck settling to a stop: suspension creak and small settling rattle, 0.6s" | car stop settle |
| `STG_Milestone_Minor/Major` | "Short cheerful brass-less fanfare, marimba + glockenspiel + hand claps, 1s / 2s" | achievement short |
| `STG_Zone_Desert` / `_Snow` | "Zone entry sting: desert pluck + darbuka hit with shimmer, 2.5s / snow celesta sparkle with sleigh bells, 2.5s" | world transition sting |
| `STG_Result_Show` | "Quick rising whoosh into soft marimba chord resolve, 1s" | result screen sting |
| `STG_NewBest` | "Celebratory confetti pop, crowd claps, bright arpeggio, 2.5s" | new record, celebration |
| `AMB_Garage_Loop` | "Quiet garage workshop room tone with distant faint tools, 20s seamless loop, calm" | garage ambience |
| `AMB_Meadow_Loop` | "Sunny meadow: gentle breeze, few songbirds, insects, 30s seamless loop, sparse" | meadow day ambience |
| `AMB_Desert_Loop` | "Dry desert wind, distant light chimes, warm hum, 30s seamless loop" | desert wind |
| `AMB_Snow_Loop` | "Soft snowy mountain wind, faint icy tones, 30s seamless loop" | snow wind soft |

Kütüphane önerileri (lisansı doğrula): Kenney (CC0), Freesound (CC0 filtreli), Sonniss GDC paketleri, Zapsplat (atıf gerektirir), OpenGameArt (CC0). Üretim: Stable Audio / ElevenLabs SFX / Udio-Suno tarzı (müzik) araçları; ürettiğini mutlaka LUFS + loop testinden geçir.

### 9.3 BGM Prompt'ları

| Asset | Prompt (EN) |
|---|---|
| `MUS_Garage_Loop` | "Instrumental, relaxed playful workshop groove, ukulele, soft marimba, finger snaps, warm round bass, light shaker, 96 BPM, C major, seamless loop 16 bars, laid back, upbeat but calm, low intensity, phone speaker friendly" |
| `MUS_Meadow_L1_Base` | "Instrumental stem: rounded electric bass + soft kick + shaker only, 112 BPM, C major, steady pulse, 16 bars, seamless loop, no melody" |
| `MUS_Meadow_L2_Rhythm` | "Instrumental stem: strummed acoustic guitar/ukulele + marimba comping + hand claps, 112 BPM, C major, 16 bars, seamless loop, no bass, no lead" |
| `MUS_Meadow_L3_Lead` | "Instrumental stem: catchy bright lead melody on marimba + glockenspiel with hi-hat, 112 BPM, C major, 16 bars, seamless loop, no bass" |
| `MUS_Desert_L1/L2/L3` | "Instrumental stems: warm, driving desert groove, darbuka-style percussion, pizzicato strings, plucked saz-like melody, D Phrygian dominant, 120 BPM, 16 bars, seamless; deliver as base (bass + drums), rhythm (percussion + plucks), lead (melody + bells)" |
| `MUS_Snow_L1/L2/L3` | "Instrumental stems: fast energetic snowy mountain race, celesta, glockenspiel, sleigh bells, soft synth pad, punchy kick, G major, 126 BPM, 16 bars, seamless; deliver as base (bass + kick), rhythm (pads + bells + arpeggio), lead (celesta melody + hats)" |
| `MUS_Result_Loop` | "Instrumental satisfied wind-down groove, warm marimba and ukulele, gentle claps, 96 BPM, C major, 8 bars seamless loop, uplifting, no climax" |

Müzik teslim kuralları: tüm stem'ler **aynı uzunluk, aynı başlangıç, aynı BPM**, bar sınırında kesilmiş, ayrı dosyalar; mix-down (3 stem toplamı) −22 LUFS, tepe −3 dBFS; 2–4 kHz'de bırakılmış boşluk (SFX bandı).

---

## 10. Kalite ve Ölçüm Kontrol Listesi

- [ ] Hiçbir `AudioSource` Output'u boş değil (Master'a düşme yok). Sahnede `AudioSource` taraması.
- [ ] Master yük testi: coin zinciri (30 coin / 3 s) + nitro + iniş + stinger aynı anda → clip yok; true peak ≤ −1 dBTP.
- [ ] Cihaz kaydı 2–5 dk: `ffmpeg -i capture.wav -af ebur128=peak=true -f null -` → integrated ≈ −18 LUFS (±2).
- [ ] Hoparlör ve kulaklıkta dinle: ducking duyulur ama **pompalamıyor**, motor rev'i her sesin üstünde okunuyor, 3 saniye tek ses yok.
- [ ] Şarj: ibre yeşil/kırmızı geçişi ekran bakmadan duyuluyor; sessiz modda da (haptic/görsel) oynanır.
- [ ] 20 ardışık tur → hiçbir ses "makine tüfeği" gibi tekrar etmiyor; Sonuç sesi toplam < 3 s.
- [ ] Voice sayacı (Profiler Audio) sürüşte ≤ 24 gerçek ses; müzik stem'leri eşzamanlı.
- [ ] Arka plana alma / çağrı kesintisi / kulaklık çıkarma sonrası ses geri geliyor ve mixer değerleri bozulmuyor.
- [ ] iOS sessiz anahtarı ve sistem müziği davranışı kararı (varsayılan: oyun müziği oynar, sessiz anahtarda SFX kapalı) — ürün sahibi onayı.

## 11. Açık Sorular (karar gerekli)

1. **Nitro refill / reklam akışı** (UI Spec §5): `ui.*` sesleri bu akış netleşince eklenecek; `veh.engine.restart` ve `AdBreak` snapshot'ı hazır.
2. **Haptic eşleşmesi:** Tier/limiter/green olaylarının haptic'i ses event'ine bağlı olmalı mı? (Ses tarafı hazır; haptic Developer işi.)
3. **Müzik önceliği:** Oyuncular çoğunlukla sessiz/başka müzikle oynarsa müzik yatırımını P1'e indirebiliriz; SFX/motor P0 kalır.
4. **AI üretimi:** Mağaza beyan politikası ve lisans kaydı için sorumlu belirlenmeli.
