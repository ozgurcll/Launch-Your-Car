# Launch Your Car — Game Feel & Juice Master Spec v1.0

**Bağlantılı Dokümanlar:** `Docs/GDD_FullGame_v1.md`, `Docs/GDD_Prestige_SkillTree_v1.md`, `Docs/ArtBible.md`, `Docs/AudioBible.md`  
**Temel İlke:** Game Feel (Juice) mevcut mekaniklerin **üstüne oturan saf geri bildirim katmanıdır**. Simülasyonu ve fiziği bozmaz: kamera sarsıntısı yalnızca kamera offset'ini hareket ettirir, squash & stretch yalnızca görsel gövde pivotuna uygulanır, hit-stop yalnızca kısa zaman ölçeği (real-time geri dönüşlü) kullanır.

---

## 1. Geri Bildirim Kademeleri (Feedback Tiers)

Oyundaki her olay orantılı hissettirmek için 3 standart kademeden birine atanır. Rutin olaylar asla aşırı büyütülmez (mide bulantısı ve görsel gürültü önlenir).

| Kademe | Trauma (`0..1`) | Hit-Stop (Real-Time) | Partikül Bütçesi | Haptic | Örnek Olaylar |
|---|---|---|---|---|---|
| **Small** | `0.08 – 0.18` | Yok (`0 s`) | `2 – 5` | `Selection` / `Light` | Coin toplama, `cone` çarpma, `ramp_small`, Near Miss, UI tık |
| **Medium** | `0.28 – 0.48` | `0.03 – 0.045 s` (`0.15×`) | `6 – 14` | `Medium` | `crate` kırma, sert iniş, Nitro ateşleme, `Great` fırlatma, Clutch Save |
| **Large** | `0.58 – 0.85` | `0.05 – 0.075 s` (`0.08×`) | `16 – 30` | `Heavy` / `Success` | `Perfect` fırlatma, `wall_low` çarpma, `launch_station`, Yeni Rekor, Prestij |

---

## 2. Çekirdek Fizik-Dışı Juice Kuralları (Developer İçin Zorunlu Disiplin)

1. **Trauma² Kamera Sarsıntısı:**
   - Kamera sarsıntısı rastgele her kare sıçraması değil, sürekli yumuşak dalga (Perlin / birleşik sinüs) + `shake = trauma² × userShakeStrength` ile hesaplanır.
   - Çarpışmalar `trauma` değerini sıfırlamaz, **ekler** (`clamp(0, 1)`).
   - `trauma` her zaman **gerçek zamanla (`unscaledDeltaTime`)** sönümlenir (`decay = 1.6/sn`) — böylece hit-stop sırasında kamera kayık donup kalmaz.
2. **Çakışma Korumalı Hit-Stop:**
   - Süreler daima **gerçek zamanla** sayılır; hiçbir hit-stop **`0.08 sn`** üstüne çıkmaz (daha uzunu mobilde lag/kasma hissi verir).
   - İki olay `30 ms` arayla gelirse yalnızca **en son çağrı** zamanı `1.0`'a döndürür; zaten aktif bir hit-stop varken yeni hit-stop tetiklenmez.
   - **İnişte (Landing) hit-stop KULLANILMAZ** — hız akışını bozar; yerine squash-stretch + toz + hafif trauma kullanılır.
3. **Sabit Hacimli Squash & Stretch:**
   - Bir eksen ezildiğinde diğer eksenler genişler (örn. iniş: `X: 1.16, Y: 0.82, Z: 1.06`) ve `EaseOutBack` ile tam `(1, 1, 1)` dinlenme değerine döner.
   - Aynı obje tekrar tetiklenirse önceki scale animasyonu iptal edilip temizlenir (ölçek kayması / scale drift yasak).
4. **Erişilebilirlik & Sağlık Güvenliği (WCAG 2.2):**
   - Ekran parlamaları saniyede **≤ 3** sınırını asla aşamaz.
   - Ayarlar ekranında **`Ekran Sarsıntısı (%0–%100)`** ve **`Parlamaları Azalt`** seçenekleri bulunmalıdır.

---

## 3. Faz Faz Oyun Hissi Tasarımı (Oyuncu Aksiyonu → Sistem → Geri Bildirim)

### 3.1 Şarj & Fırlatma (Anticipation → Release — Oyunun Kalbi)

| An / Olay | Kademe | Kamera & Zaman | Görsel & Gövde (Squash/VFX) | Ses & Haptic |
|---|---|---|---|---|
| **Şarj: Basılı tutma** | Sürekli | Kamera her saniye `−0.45 m` arabaya yaklaşır (gerilim) | Görsel gövdede mikro motor titremesi (devirle artar), arka lastiklerden `VFX_SmokePuff` | `veh.charge.rev` pitch ↑ |
| **Şarj: Yeşil bölgede** | Small (nabız) | Sabit | Kadran içi yeşil glow + üstteki 3 kademe barı sırayla dolar (`targetGreenSeconds = 2.40s`) | `veh.charge.green` + her `0.22 sn` `Light` haptic |
| **Şarj: Bar 1 / 2 / 3 Dolumu** | Small → Medium → Large | Bar 3'te mikro zoom | **Bar 1 (`x1.25`):** Yeşil dolum + rozet pop (`1.22 → 1.0`) · **Bar 2 (`x1.5`):** Altın dolum + rozet pop (`1.28 → 1.0`) · **Bar 3 (`x2.0!`):** Turuncu-Altın dolum + `UI_Glow_Starburst` + iki `ICON_Star` patlaması | Yükselen pentatonik chime (3 kademe) + `Light` → `Medium` → `Success` haptic |
| **Şarj: Kırmızı bölge** | Small | Mikro yatay titreşim (`trauma 0.08`) | Kadran kırmızı + kesik egzoz alev patlaması | `veh.charge.limiter` |
| **Fırlatma: `t = 0` Sıkışma** | — | `0.00–0.08 sn` kamera yerinde kalır (elastic lag) | **Anticipation Squash:** gövde arkaya çöker (`1.14, 0.84, 0.90`, pitch `−6°`) | Kısa nefes kesilme |
| **Fırlatma: `Perfect` Çıkış** | **Large** | `0.05 s` hit-stop (`0.15×`), FOV **`+12°`** (`0.25 s` yumuşak), trauma `0.58` | **Stretch:** (`0.90, 1.08, 1.18`) → `1.0` (`0.22 s`), egzoz patlama + `VFX_SpeedLine` + altın starburst | `veh.launch` + `stg.launch.perfect` + `Success` haptic |
| **Fırlatma: `Great` / `Good`** | **Medium / Small** | Hit-stop yok, FOV `+8°` / `+4°`, trauma `0.34` / `0.15` | Hafif stretch + egzoz dumanı | `veh.launch` + ilgili tier stinger + `Medium`/`Light` |

---

### 3.2 Yönlendirme, Hız Algısı & Araca Göre Ağırlık Hissi

- **Dinamik Hız Çerçevesi (Speed Framing):**
  - `30 m/s → 90 m/s` hız aralığında kamera **FOV `60° → 74°`** genişler (Nitro/Launch'ta `80°`), kamera yüksekliği hafifçe alçalır (yere yakın kamera hızı çok daha yoğun hissettirir).
  - Hız `> 42 m/s` olduğunda `VFX_SpeedLine` kenar hız çizgileri hıza orantılı belirir.
  - Kamera yatay (`X`) eksende aracı `0.10 sn` yumuşak gecikmeyle takip eder (şerit değiştirme hareketi ekranda net okunur).
- **Araca Göre Süspansiyon & Yatma Karakteri:**

| Araç Sınıfı | Örnek Araçlar | Gövde Yatma (`Roll`) | Burun Dönüşü (`Yaw`) | İniş Squash (`Y`) | His |
|---|---|---|---|---|---|
| **Hafif / Çevik** | `Dune Buggy`, `Rally Hatch` | `11°–12°` (hızlı toparlanma) | `±11°` | `0.91` | Jilet gibi keskin, enerjik |
| **Dengeli / Drag** | `Starter Truck`, `Muscle Car` | `8°–9°` | `±9°` | `0.89` | Tok ve güvenilir |
| **Ağır / Tank** | `School Bus`, `Fire Truck`, `Military Jeep` | `6.5°–7°` (yavaş, tok) | `±6°` | `0.83` | Ağırlık, ezici güç |
| **Zıplama / Canavar** | `Monster Van` | `9.5°` (yaylı overshoot) | `±8°` | `0.78` | Sünger gibi dev yaylanma |
| **Aero / Jet** | `Cyber Wedge`, `Jet Racer` | `5°` (yere yapışık) | `±7°` | `0.94` | Süpersonik kayma |

---

### 3.3 Rampa, Havada Süzülme & İniş

| Olay | Kademe | Kamera & Zaman | Görsel & Gövde | Ses & Haptic |
|---|---|---|---|---|
| **`ramp_small` Çıkış** | **Small** | Kamera `+0.9 m` yükselir, trauma `0.14` | Gövde yukarı esner (`0.93, 1.12, 1.06`) | Rampa ahşap/metal tını + `Light` |
| **`ramp_big` Çıkış** | **Medium** | **`0.20 s` sinematik `0.65×` slow-mo**, kamera `+2.2 m` yükselip aşağı eğilir, trauma `0.30` | Belirgin stretch + kanatlar `0.18 s` `EaseOutBack` açılır | Rüzgar yükselmesi + `Medium` |
| **Havada Süzülme** | Sürekli | Yükseklik arttıkça kamera mesafesi hafif açılır | Kanat uçlarından `wingtip trail` izi; `Uzay Yerçekimi` açıksa hafif mavi parıltı | Rüzgar loop pitch ↑ |
| **İniş (Landing)** | **Medium** *(hit-stop YOK)* | Trauma `0.22–0.44` (düşey hıza orantılı) + `0.15 s` düşey kamera yaylanması | Araca özel **Squash** (`0.78–0.92`) + biyom renginde `VFX_SmokePuff` toz bulutu (sekme varsa ters stretch!) | İniş tok thump + `Light`/`Medium` |

---

### 3.4 Engel Çarpma, Smash & Near Miss

| Olay | Kademe | Kamera & Zaman | Görsel & Gövde | Ses & Haptic |
|---|---|---|---|---|
| **`cone` Çarpma** | **Small** | Trauma `0.12`, hit-stop `0` | Koni dönerek havaya fırlar | Plastik tok ses + `Light` |
| **`crate` Kırma** | **Medium** | Trauma `0.32`, **hit-stop `0.035 s` (`0.15×`)** | `VFX_CrateSplinter` (8–12 ahşap parça) + gövde hafif geri çökme + (`Paraları Parçala` açıksa `+6` altın pop-up!) | Ahşap kırılma + `Medium` |
| **`wall_low` Çarpma** | **Large** | Trauma `0.62`, **hit-stop `0.055 s` (`0.08×`)** | Duvar **sabit kalır** (havaya uçmaz), ekran kenarında kısa kırmızı vinyet (`0.20 s`, Reduce Flash'te kapalı), kıvılcım | Tok çarpma + `Heavy` |
| **Zırhlı / Nitro Crush** *(Durdurulamaz / School Bus)* | **Medium** | Trauma `0.40`, hit-stop `0.025 s` | Engel parçalanır + altın kıvılcım patlaması + hız kaybı `0` | Metalik ezme + chime + `Medium` |
| **Near Miss (`< 1.1 m`)** | **Small** | `0.08 s` mikro FOV yumruğu (`+3°`) | Araba yanında yüzen `"CLOSE! +6"` yazısı + ince hava çizgisi | Kısa `"whoosh"` + `Light` |

---

### 3.5 Güç Patlamaları (Nitro, Boost Pad, Launch Station) & Clutch Save

| Olay | Kademe | Kamera & Zaman | Görsel & Gövde | Ses & Haptic |
|---|---|---|---|---|
| **Nitro Ateşleme** | **Medium** | FOV **`+10°`**, kamera `0.8 m` geri çekilir, aktifken düşük taban trauma (`0.10`) | Alev rengi seviyeye göre evrilir (Turuncu → Mavi Plazma → Mor-Altın), `VFX_SpeedLine` tam parlak | `veh.nitro.burst` + `Medium` |
| **`boost_pad`** | **Small–Med** | FOV `+6°`, trauma `0.20` | Pad üzerindeki oklar parlar, egzozda kısa mavi kıvılcım | Enerji `"whoosh"` + `Light` |
| **`launch_station`** | **Large** | `0.14 s` arabaya hızlı zoom → **`0.06 s` hit-stop** → FOV **`+14°`**, trauma `0.78` | `20–30` kıvılcım + şok halkası + tam hız çizgileri | Güçlü fırlatma patlaması + `Success` |
| **Coin Zinciri** | **Small** | Yok | `VFX_Spark` + araçta `0.06 s` mikro parlama; her 8. coin'de ekstra parıltı | Pentatonik yükselen pitch (her 8'de chime + `Light`) |
| **Benzin 0 (`RollOut`)** | — | FOV normale iner | Egzozdan koyu gri duman pufu, yakıt ikonu kırmızı nabız, müzikte yumuşak alçak-geçiren filtre (LPF) | Motor öksürüp sönme |
| **Clutch Save** *(`RollOut`'ta yakıt/reklam)* | **Medium** | Trauma `0.30`, kısa FOV `+5°` | Müzik LPF anında açılır, araç `1.12` pop-scale + egzoz alevi + `"+1.5s!"` / `"+5.0s!"` | Motor yeniden ateşleme + `Success` |

---

### 3.6 Garaj, Yeni Araç & Sonuç Ekranı Juice

| Olay | Görsel / Animasyon | Ses & Haptic |
|---|---|---|
| **Yeni Araç Satın Alma** | Eski araç yukarı kalkar, yeni araç `1.2 m` yukarıdan düşüp süspansiyon squash'ıyla oturur + konfeti | Fanfare + `Success` |
| **Yeni Rekor (`NEW BEST`)** | Sayaç hızla sayar (dokununca atlar), `VFX_Confetti` + dönen altın `UI_Glow_Starburst` | `STG_NewBest` + `Success` |

---

### 3.7 Altıgen Yetenek Ağacı (Skill Tree) & Prestij Paneli Polish Spec

Yetenek ağacı oyuncunun tüm kazancını harcadığı **ana dopamin ekranıdır**. "Statik menü" değil, canlı ve tepkisel bir oyuncak harita gibi hissetmelidir.

#### A. Harita Gezinme & Açılış Hissi
- **Açılış Tiyatrosu (`0.28 s`):** Panel açılırken harita otomatik olarak oyuncunun alabileceği en yakın `!` düğümüne (yoksa `root_launch`'a) yumuşak kayar (`EaseOutCubic`); görünür hex düğümleri merkezden dışa **`0.02 sn` stagger** ile `0.85 → 1.00` pop-in olur.
- **Pan & Pinch Zoom:** Tek parmak sürükleme bırakıldığında anında durmaz, **`0.22 sn` atalet (inertia)** ile süzülür. Harita sınırında sert duvar yerine **elastik geri yaylanma (rubber-band)** uygulanır. İki parmak zoom aralığı `0.65× – 1.45×`; köşede tek dokunuş `"Merkeze Odakla"` butonu (`0.25 s` yumuşak dönüş).

#### B. Düğüm Durumlarının Canlılığı (Idle Juice)
- **Alınabilir (`CanAfford`, `!` rozetli):** Hex kenarında yavaş sıcak nabız parlaması (`2.0 s` döngü) + kırmızı `!` rozeti her `2.5 s`'de bir hafifçe zıplar (`hop`, `+6 px`).
- **MAX (`5/5`):** Tam parlak dal rengi + altın kenar + her `4.0 s`'de bir diyagonal **emaye parlama süpürmesi (shine sweep)**.
- **Seçili Düğüm:** Hex `1.08×` büyür, etrafında ince dönen seçim halkası belirir; alt detay kartı `0.18 s` `EaseOutBack` ile kayar.
- **Prestij Kilitli (`Yeniden Doğuş X`):** Dokununca kilit ikonu `0.22 s` yatay sallanır (**lock rattle** `±8°`) + mor rozet nabız atar + yumuşak metalik tık (cezalandırmaz, merak uyandırır).

#### C. Düğüm Satın Alma & Dal Açılış Akışı

| Oyuncu Aksiyonu | Sistem Tepkisi | Görsel / Animasyon | Ses & Haptic |
|---|---|---|---|
| **Satın Al'a dokunur (Alınabilir)** | Seviye `+1`, coin düşer | `0.05 s` `0.90×` çökme → `0.18 s` `1.28 → 1.00` (`EaseOutBack`) patlama + dal renginde `6–10` `VFX_Spark` + şok halkası + yukarı süzülen `"+%9 HIZ!"` metni (`0.65 s`) | `UI_Buy_Success` + seviyeyle yükselen `UI_Upgrade_Pip` (pitch `1.00 → 1.24`) + `Light` haptic |
| **Düğüm ilk kez `Lv.1` olur** | Çocuk düğümler görünür/alınabilir olur | Ebeveynden çocuk düğüme giden **bağlantı çizgisi `0.28 s` enerji akışıyla dolar** → uca varınca yeni komşu hex `0.80 → 1.15 → 1.00` uyanır ve `!` rozeti açılır | Yumuşak enerji "whoosh" + mini pop |
| **Düğüm `MAX` seviyeye ulaşır** | Düğüm tamamlanır | Altın starburst + ekstra `14` kıvılcım + emaye shine sweep başlar | `UI_Upgrade_Max` fanfarı + `Medium` haptic |
| **Yetersiz Bakiye ile tıklar** | Satın alma reddedilir | Satın Al butonu `0.18 s` yatay sallanır (`±10 px`), üstteki Coin pill'i kısa kırmızı yanıp söner | `UI_Buy_Denied` + `Selection` haptic |
| **Kalıcı `PP` Yeteneği alır** | Kalıcı çekirdek seviyesi `+1` | Mor-altın yıldız patlaması (`12` parçacık) + `UI_Glow_Soft` kozmik dalga | Zengin derin chime + `Medium` haptic |

#### D. Prestij (Rebirth) Ritüeli (3 Aşamalı Doruk Anı)

| Aşama | Süre | Görsel & Kamera | Ses & Haptic |
|---|---|---|---|
| **1. Basılı Tutma (Anticipation)** | `0.00 – 1.00 s` | Onay butonu dolarken ekran kenarından merkeze doğru altın/mor enerji kıvılcımları çekilir, buton hafifçe büyür ve titrer | Artan enerji pitch'i (`0.8 → 1.5`), hızlanan haptic (`0.22 s → 0.10 s`, `Light → Medium`) |
| **2. Yeniden Doğuş Patlaması** | `1.00 s` | Tek yumuşak altın/beyaz parlama (WCAG güvenli; Reduce Flash'te sadece renk geçişi) + `UI_Glow_Starburst` + `VFX_Confetti` + UI trauma `0.55` | `STG_Perfect` + `Success` haptic |
| **3. Kilit Kırılma Gösterisi** | `1.00 – 2.20 s` | Sıfırlanan düğümler dalgayla koyulaşır; kamera yeni açılan `"Yeniden Doğuş X"` düğümüne kayar, **Altın Kilit sallanıp 2 parçaya kırılır**, düğüm ışıldar; yeni Para Çarpanı (`×1.65!`) & açılan araç bandı belirir | Kilit kırılma sesi + parlak arpej + `Medium` haptic |

---

## 4. Developer İçin Parametreli JSON Konfigürasyonu (`GameFeelConfig`)

```json
{
  "gameFeel": {
    "accessibilityDefaults": {
      "screenShakeStrength": 1.0,
      "reduceFlashing": false,
      "maxFlashesPerSecond": 3
    },
    "cameraShake": {
      "useUnscaledTime": true,
      "traumaDecayPerSec": 1.6,
      "traumaExponent": 2.0,
      "maxOffsetMeters": [0.35, 0.25],
      "maxRollDegrees": 3.2,
      "frequencyHz": 18.0
    },
    "cameraFraming": {
      "baseFov": 60.0,
      "maxSpeedFov": 74.0,
      "nitroFovBonus": 10.0,
      "launchStationFovBonus": 14.0,
      "speedLineStartSpeed": 42.0,
      "lateralFollowLagSec": 0.10,
      "chargeZoomInPerSec": 0.45,
      "launchKickbackLagSec": 0.12
    },
    "hitStop": {
      "maxDurationSec": 0.075,
      "ignoreIfAlreadyActive": true,
      "onlyNewestRestores": true
    },
    "events": {
      "charge_seg_1":   { "tier": "small",  "trauma": 0.08, "badgePopScale": 1.22, "haptic": "light"   },
      "charge_seg_2":   { "tier": "medium", "trauma": 0.14, "badgePopScale": 1.28, "haptic": "medium"  },
      "charge_seg_3":   { "tier": "large",  "trauma": 0.24, "badgePopScale": 1.38, "starburst": true, "haptic": "success" },
      "launch_perfect": { "tier": "large",  "trauma": 0.58, "hitStopSec": 0.050, "hitStopScale": 0.15, "fovKick": 12.0, "haptic": "success" },
      "launch_great":   { "tier": "medium", "trauma": 0.34, "hitStopSec": 0.000, "hitStopScale": 1.00, "fovKick": 8.0,  "haptic": "medium"  },
      "ramp_big":       { "tier": "medium", "trauma": 0.30, "slowMoSec":  0.200, "slowMoScale":  0.65, "camLift": 2.2,  "haptic": "medium"  },
      "landing_hard":   { "tier": "medium", "trauma": 0.40, "hitStopSec": 0.000, "hitStopScale": 1.00, "squashY": 0.82, "haptic": "medium"  },
      "hit_cone":       { "tier": "small",  "trauma": 0.12, "hitStopSec": 0.000, "hitStopScale": 1.00, "haptic": "light"   },
      "hit_crate":      { "tier": "medium", "trauma": 0.32, "hitStopSec": 0.035, "hitStopScale": 0.15, "haptic": "medium"  },
      "hit_wall_low":   { "tier": "large",  "trauma": 0.62, "hitStopSec": 0.055, "hitStopScale": 0.08, "haptic": "heavy"   },
      "near_miss":      { "tier": "small",  "trauma": 0.06, "fovKick":    3.0,   "fovKickSec":   0.08, "haptic": "light"   },
      "nitro_activate": { "tier": "medium", "trauma": 0.35, "sustainTrauma": 0.10, "fovKick":    10.0, "haptic": "medium"  },
      "launch_station": { "tier": "large",  "trauma": 0.78, "hitStopSec": 0.060, "hitStopScale": 0.08, "fovKick": 14.0, "haptic": "success" },
      "clutch_save":    { "tier": "medium", "trauma": 0.30, "fovKick":    5.0,   "popScale":     1.12, "haptic": "success" }
    },
    "skillTreeJuice": {
      "openFocusDurationSec": 0.28,
      "nodeStaggerSec": 0.02,
      "panInertiaSec": 0.22,
      "zoomRange": [0.65, 1.45],
      "selectedNodeScale": 1.08,
      "badgeHopIntervalSec": 2.5,
      "maxNodeShineIntervalSec": 4.0,
      "buyPressScale": 0.90,
      "buyPopScale": 1.28,
      "buyPopDurationSec": 0.18,
      "buyPipPitchStep": 0.06,
      "edgeUnlockFillSec": 0.28,
      "childWakePopScale": 1.15,
      "floatingTextDurationSec": 0.65,
      "lockRattleDeg": 8.0,
      "lockRattleSec": 0.22,
      "deniedShakePx": 10.0,
      "deniedShakeSec": 0.18,
      "prestigeHoldSec": 1.00,
      "prestigeLockBreakSequenceSec": 1.20
    }
  }
}
```

---

## 5. Uygulama Önceliği (En Yüksek Hissiyat / En Düşük Maliyet Sırası)

1. **P0 (Oyunu anında bambaşka hissettirenler):**
   - `Trauma²` kamera sarsıntısı + dinamik FOV (`60° → 80°`) + `VFX_SpeedLine`.
   - Şarj gerilimi (yaklaşan kamera + mikro titreme) → Fırlatma `0.08 s` anticipation squash + kamera kickback.
   - `crate` / `wall_low` kısa hit-stop + `wall_low` sabit çarpma + iniş squash-stretch (hit-stopsuz).
2. **P1 (Ustalık & Ödül Hissi):**
   - Araca göre farklı `rollAngle` ve `landingSquash` profilleri.
   - `Near Miss` FOV yumruğu + `"CLOSE!"` pop-up + `Clutch Save` müzik LPF açılışı.
   - Nitro alev rengi evrimi ve Garaj'da yeni araç düşme/yaylanma animasyonu.
3. **P2 (Cilalama & Erişilebilirlik):**
   - Ayarlar ekranına `Ekran Sarsıntısı` ve `Parlamaları Azalt` seçenekleri.
   - Prestij onayında enerji çekimi ve kilit kırılma sekansı.
