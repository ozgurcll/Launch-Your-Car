# Launch Your Car — Prestij (Rebirth) & Altıgen Yetenek Ağacı (Skill Tree) Spec v1.0

**Bağlantılı Dokümanlar:** `Docs/GDD_FullGame_v1.md`, `Docs/ArtBible.md`  
**Görsel Referans:** Altıgen (Hex) dallanan yetenek ağacı + mor `"Yeniden Doğuş X"` (Prestige Gate) kilit sistemi  
**Tasarım Amacı:** Çok sayıda yeni biyom ve araba eklenirken oyunun uzun vadeli ilerleyişini (meta-progression) kilitlenmeden ölçeklemek; Prestij yapan oyuncuyu kalıcı güç + hız + yeni araçla ödüllendirirken Prestij yapmayan oyuncuya doğal bir gelişim tavanı koymak.

---

## 1. Sistemin Kalbi: Neden Prestij + Yetenek Ağacı?

- **Prestij Yapmayan Oyuncu (`P0`):** Ağacın yalnızca ilk 2 halkasını açabilir. Tüm açık düğümleri makslasa bile **`~1.050 m`** civarında doğal tavana (soft cap) ulaşır; sonraki biyomları, derin yetenekleri (Uzay Yerçekimi, Mega Rampalar, Paraları Parçala) ve üst araçları göremez.
- **Prestij Yapan Oyuncu (`P1+`):** Normal para ve ağaç seviyelerini sıfırlar ama karşılığında **4 kalıcı kazanç** elde eder:
  1. **Prestij Seviyesi (`P + 1`):** Yetenek ağacındaki `"Yeniden Doğuş X"` kilitli derin halkaları açar.
  2. **Kalıcı Para Çarpanı (`prestigeCoinMult`):** Eski 15 dakikada geldiği mesafeye artık 4–5 dakikada fırlar (güç fantezisi!).
  3. **Prestij Puanı (`PP`):** Asla sıfırlanmayan **Kalıcı Prestij Çekirdeği** yeteneklerini açar.
  4. **Yeni Prestij Arabası / Araç Kilidi:** Her prestij basamağında yeni araçların kilidi açılır — **sahip olunan arabalar asla silinmez!**

---

## 2. Prestij (Rebirth) Döngüsü & Güven Sözleşmesi

### 2.1 Prestij Koşulu ve Risk-Ödül Kararı
- Prestij butonu, oyuncunun mevcut döngüdeki en iyi mesafesi (`cycleBestDistance`) o seviyenin **Hedef Mesafesine (`reqDist`)** ulaştığında aktif olur.
- **Erken vs Geç Prestij Kararı:** Oyuncu hedefe ulaştığı an prestij yapıp taban `PP` alabilir; **VEYA** 2–3 tur daha kasıp hedef mesafeyi aşarak **ekstra bonus `PP`** kazanabilir!

### 2.2 Ne Sıfırlanır, Ne Kalıcı Olarak Korunur?

| SIFIRLANIR (Her Prestij'de) | KALICI KORUNUR (Asla Sıfırlanmaz) |
|---|---|
| Mevcut `coins` (`0` + `pp_start_coins` bonusu) | `prestigeLevel` ve `prestigeCoinMult` |
| Normal Skill Tree düğüm seviyeleri (`0`; `pp_keep_equip` varsa ekipmanlar `Lv.1` kalır) | `prestigePoints (PP)` ve tüm **Kalıcı Prestij Çekirdeği** yetenekleri |
| `cycleBestDistance` (`0 m`) | **Tüm sahip olunan arabalar (`ownedCarIds`)** ve araç yıldızları (`carTuneLevels`) |
| Döngü Kilometre Taşları *(tekrar kazanılabilir — taze ödül yağmuru!)* | Tüm zamanların rekoru (`allTimeBestDistance`) |
| — | `tutorialDone`, `soundEnabled`, `hapticsEnabled` |

> **Kritik Retention Kuralı:** Oyuncunun açtığı arabalar **ASLA silinmez**. Arabayı elinden almak mobilde en yüksek bırakma (churn) sebebidir.

---

## 3. Prestij Basamakları, Biyom & Araç Eşleştirme Haritası

Her prestij basamağı **yeni bir biyom derinliğini**, **yeni bir ağaç halkasını** ve **1–2 yeni aracı** açar. Yeni biyom/araba eklendikçe `P7+` satırları aynı formülle sonsuza kadar büyür.

| Prestij | Hedef Mesafe (`reqDist`) | Doğal Tavan (Marj) | Kalıcı Para Çarpanı | Taban `PP` | Açılan Biyom / Derinlik | Açılan Araçlar (Kilit Kırılır / Hediye) |
|---|---|---|---|---|---|---|
| **P0** *(Başlangıç)* | `850 m` | `~1.080 m` (`+%27`) | `×1.00` | `3 PP` | `Sunny Valley` (0–1.200 m) | `Starter Truck`, `Dune Buggy`, `Muscle Car` |
| **P1** | `1.700 m` | `~2.100 m` (`+%24`) | `×1.65` | `5 PP` | **`Red Canyon`** (1.200–2.400 m) | `School Bus` *(P1 Hediye/Açık)*, `Ice Cream Van` |
| **P2** | `2.800 m` | `~3.600 m` (`+%28`) | `×2.42` | `7 PP` | **`Alpine Peaks`** (2.400–4.200 m) | `Rally Hatch` *(P2)* |
| **P3** | `4.500 m` | `~5.800 m` (`+%29`) | `×3.28` | `9 PP` | **`Tropical Pier`** (4.200–6.000 m) | `Fire Truck` *(P3)*, `Military Jeep` |
| **P4** | `6.800 m` | `~8.800 m` (`+%29`) | `×4.20` | `11 PP` | **`Lava Ridge`** (6.000–8.000 m) | `Monster Van` *(P4)* |
| **P5** | `9.500 m` | `~12.500 m` (`+%31`) | `×5.18` | `13 PP` | **`Neon Skyway`** (8.000–10.500 m) | `Cyber Wedge` *(P5)* |
| **P6** | `13.000 m` | `~17.000 m` (`+%31`) | `×6.20` | `15 PP` | **`Overdrive Loop` / Yeni Biyom 7+** | `Jet Racer` *(P6 Efsanevi)* |
| **P7+** | `round(900 × 1.42^P)` | `~+%30` | Formülle artar | `3 + 2·P` | Gelecek yeni biyomlar & araçlar | Gelecek yeni araçlar |

---

## 4. Altıgen Yetenek Ağacı (Hexagonal Skill Tree — 24 Normal Düğüm)

Mevcut düz yükseltme listesi yerine geçen ana gelişim haritasıdır. Merkezdeki kök düğümden **4 renk kodlu ana dala** ayrılır. Bir düğümü almak için: **(1) Ebeveyn düğümde ≥ 1 seviye** + **(2) Gerekli `prestigeLevel` sağlanmış** + **(3) Yeterli Coin** gerekir.

```mermaid
flowchart TB
    ROOT["KÖK: Hızlı Fırlatma (P0)"]
    ROOT --> E1["[SARI] Ekonomi Dalı\nPara · Mıknatıs · Hava Parası"]
    ROOT --> S1["[MAVİ] Hız & Fırlatma Dalı\nHız · Yakıt · Nitro · Yuvarlanma · Rampalar"]
    ROOT --> A1["[YEŞİL/PEMBE] Hava & Zıplama Dalı\nKanat · Lastik · Trambolin · Uzay Yerçekimi"]
    ROOT --> M1["[MOR] Zırh & Smash Dalı\nSmash Power · Paraları Parçala · Durdurulamaz"]
```

### 4.1 Kök Düğüm (Merkez — Altın)

| ID | Ad | Min P | Maks | Baz Maliyet | Büyüme | Ebeveyn | Etki |
|---|---|---|---|---|---|---|---|
| `root_launch` | **Hızlı Fırlatma** | `P0` | `1` | `0` | `1.0` | — | Başlangıçta sahip olunur; 4 ana dalı açar |

### 4.2 Dal 1 — Ekonomi & Altın (Sarı / Turuncu — 6 Düğüm)

| ID | Ad | Min P | Maks | Baz Maliyet | Büyüme | Ebeveyn | Etki / Seviye |
|---|---|---|---|---|---|---|---|
| `eco_coins` | **Daha Fazla Para** | `P0` | `5` | `40` | `1.45` | `root_launch` | Mesafe & genel coin geliri `+%12/sv` |
| `eco_super_coins` | **Süper Paralar** | `P0` | `5` | `140` | `1.50` | `eco_coins` | Yoldan toplanan coin değeri `+%20/sv` |
| `eco_air_coins` | **Hava Paraları** | `P1` | `5` | `450` | `1.55` | `eco_super_coins` | Havada & Stunt Combo coin bonusu `+%25/sv` |
| `eco_magnet` | **Altın Mıknatısı** | `P1` | `3` | `600` | `1.80` | `eco_coins` | Tüm araçlar için coin çekim yarıçapı `+1.0 m/sv` |
| `eco_mega_coins` | **Mega Paralar** | `P3` | `3` | `4.500` | `2.00` | `eco_super_coins` | Toplam tur geliri `×1.15/sv` (çarpımsal!) |
| `eco_jackpot` | **Altın Yağmuru** | `P5` | `3` | `28.000` | `2.20` | `eco_mega_coins` | Her `500 m`'de sürpriz altın patlaması `+%40/sv` |

### 4.3 Dal 2 — Hız, Yakıt, Fırlatma & Yuvarlanma (Mavi — 8 Düğüm)

| ID | Ad | Min P | Maks | Baz Maliyet | Büyüme | Ebeveyn | Etki / Seviye |
|---|---|---|---|---|---|---|---|
| `spd_top` | **Süper Fırlatma** | `P0` | `5` | `45` | `1.45` | `root_launch` | Maksimum hız `+%9/sv` |
| `spd_fuel` | **Geniş Depo** | `P0` | `5` | `40` | `1.45` | `spd_top` | Yakıt deposu `+1.0 sn/sv` |
| `spd_nitro` | **Nitro Sistemi** | `P0` | `3` | `180` | `1.70` | `spd_top` | Lv.1'de Nitro'yu açar (1 şarj); `+0.35 sn/sv` süre |
| `spd_mega_launch` | **Mega Fırlatma** | `P1` | `5` | `380` | `1.55` | `spd_top` | Perfect/Great çıkış hızı `+%8/sv` + yeşil alan `+0.02/sv` |
| `spd_roll` | **Süper Yuvarlanma** | `P1` | `5` | `420` | `1.55` | `spd_mega_launch` | Roll-out sürtünmesi `−%7/sv` |
| `spd_mega_roll` | **Mega Rulo** | `P2` | `3` | `1.800` | `1.85` | `spd_roll` | Roll-out sürtünmesi ek `−%8/sv` + `+1` Nitro şarjı (Lv.3'te) |
| `spd_ultra_launch` | **Ultra Fırlatma** | `P3` | `3` | `5.200` | `2.00` | `spd_mega_launch` | Fırlatma anında `+0.6 sn/sv` ücretsiz süper itiş |
| `spd_mega_ramps` | **Mega Rampalar** | `P5` | `3` | `32.000` | `2.20` | `spd_mega_roll` | Rampa & Launch Station itiş gücü `+%20/sv` |

### 4.4 Dal 3 — Hava, Zıplama & Yerçekimi (Yeşil / Pembe — 7 Düğüm)

| ID | Ad | Min P | Maks | Baz Maliyet | Büyüme | Ebeveyn | Etki / Seviye |
|---|---|---|---|---|---|---|---|
| `air_wings` | **Daha Uzun Zıplamalar** | `P0` | `5` | `120` | `1.50` | `spd_top` | Lv.1'de Kanatları açar; hava yerçekimi `−%5/sv` |
| `air_tires` | **Zıplayıcı Lastikler** | `P0` | `3` | `110` | `1.60` | `air_wings` | Lv.1'de Büyük Lastiği açar; sekme `+%8/sv`, iniş kaybı `−%6/sv` |
| `air_super_glide` | **Süper Zıplamalar** | `P1` | `5` | `400` | `1.55` | `air_wings` | Havada hız koruma `+%8/sv` + ek `−%4/sv` yerçekimi |
| `air_trampoline` | **Trambolinler** | `P2` | `4` | `1.500` | `1.75` | `air_tires` | Her sekmede hız kaybı `−%10/sv` + ekstra sekme yüksekliği |
| `air_mega_glide` | **Mega Zıplamalar** | `P3` | `3` | `4.800` | `2.00` | `air_super_glide` | Rampa çıkış açısı & süzülme süresi `+%15/sv` |
| `air_space_grav` | **Uzay Yerçekimi** | `P4` | `3` | `14.000` | `2.10` | `air_mega_glide` | Düşük yerçekimi `−%10/sv` *(tüm yerçekimi tavanı min `0.30×`)* |
| `air_super_space` | **Süper Uzay Yerçekimi** | `P5` | `2` | `38.000` | `2.40` | `air_space_grav` | Ek `−%10/sv` yerçekimi + havada yakıt tüketimi `−%35/sv` |

### 4.5 Dal 4 — Zırh & Parçalama / Smash (Mor — 4 Düğüm)

| ID | Ad | Min P | Maks | Baz Maliyet | Büyüme | Ebeveyn | Etki / Seviye |
|---|---|---|---|---|---|---|---|
| `sm_power` | **Smash Power** | `P0` | `5` | `90` | `1.50` | `eco_coins` | Engel çarpma hız kaybı `−%8/sv` |
| `sm_coin_break` | **Paraları Parçala** | `P1` | `5` | `480` | `1.55` | `sm_power` | Kırılan her `cone`/`crate` engelinden `+6 coin/sv` kazan |
| `sm_super_smash` | **Süper Smash** | `P2` | `4` | `1.700` | `1.80` | `sm_power` | `crate` çarpışması combo bozmaz; `wall_low` hız kaybı `−%12/sv` |
| `sm_juggernaut` | **Durdurulamaz** | `P4` | `3` | `15.000` | `2.10` | `sm_super_smash` | Nitro aktifken tüm engelleri `0` hız kaybıyla ezer + `+25 coin/sv` |

---

## 5. Kalıcı Prestij Çekirdeği (6 `PP` Yeteneği — ASLA Sıfırlanmaz)

Prestij yaparken kazanılan **Prestij Puanları (`PP`)** ile ayrı bir sekmede (veya ağacın altındaki `"PRESTİJ GÜÇLERİ"` panelinde) alınır. Oyuncunun her yeni döngüde çok daha hızlı gelişmesini sağlar.

| ID | Ad | Maks | Maliyet (`PP`) | Kalıcı Etki / Seviye |
|---|---|---|---|---|
| `pp_start_coins` | **Hızlı Başlangıç** | `5` | `2, 3, 5, 8, 12` | Prestij sonrası `+(300 × prestigeLevel × lvl)` başlangıç parasıyla başla |
| `pp_perm_speed` | **Kalıcı Motor** | `5` | `3, 5, 8, 12, 18` | Tüm araçlara kalıcı `+%5/sv` taban hız |
| `pp_perm_fuel` | **Kalıcı Rezerv** | `5` | `3, 5, 8, 12, 18` | Tüm araçlara kalıcı `+0.6 sn/sv` taban yakıt |
| `pp_keep_equip` | **Atölye Hafızası** | `1` | `6` | Prestij sonrası `Wings`, `Big Tires` ve `Nitro` `Lv.1` açık başlar (büyük QoL!) |
| `pp_extra_pp` | **Prestij Ustası** | `5` | `4, 7, 11, 16, 24` | Prestij yaparken kazanılan `PP` miktarı `+%20/sv` |
| `pp_discount` | **Usta İndirimi** | `5` | `4, 7, 11, 16, 24` | Tüm normal Skill Tree düğüm maliyetleri `−%6/sv` (maks `−%30`) |

---

## 6. Matematiksel Denge Formülleri

```text
// 1. Prestij Gereksinimi & Ödülü
reqDist(P)        = [850, 1700, 2800, 4500, 6800, 9500, 13000][P]   // P >= 7: round(900 × 1.42^P)
prestigeCoinMult  = 1 + (0.50 × P) + (0.15 × P^1.5)
basePP(P)         = 3 + (2 × P)
overDistRatio     = max(0, (cycleBestDistance - reqDist(P)) / reqDist(P))
earnedPP          = floor(basePP(P) × (1 + 0.50 × overDistRatio) × (1 + 0.20 × pp_extra_pp_lvl))

// 2. Normal Düğüm Maliyeti
nodeCost(lvl)     = round(baseCost × (growth ^ lvl) × (1 - 0.06 × pp_discount_lvl))

// 3. Güvenli Fizik Tavanları (Oyun kırılmasın diye)
airGravityMult    = max(0.30, 1.0 - totalAirGravityReduction)        // Sıfır/ters yerçekimi yasak!
rollDecel         = max(1.40, baseCoastDecel(4.5) × (1 - min(0.68, totalRollReduction)))
obstacleLossPct   = max(0.00, baseLoss × (1 - min(0.90, totalSmashReduction)))
```

---

## 7. Mekanik Akışları & Mobil (Portrait) Kritik UI Kuralları

### 7.1 Ekranda Kritik Bilgiler
- **Yetenek Ağacı Ekranı:** Tek parmakla **sürükle (pan)**, iki parmakla **yakınlaştır/uzaklaştır (pinch zoom)**; üstte `Coin`, `PP`, `Prestij Seviyesi (P1)` ve `"PRESTİJ YAP"` butonu.
- **Düğüm Durumları (görsellerle birebir):**
  - *Sahip Olunan / Dolu:* Parlak dal rengi + `5/5`.
  - *Alınabilir (Paran yetiyor):* Koyu zemin + sağ üstte **kırmızı `!` rozeti** (oyuncunun gözünü hemen çeker!).
  - *Prestij Kilitli:* Koyu zemin + **Altın Kilit ikonu** + altında mor rozet `"Yeniden Doğuş X"`.
- **Düğüm Detay Kartı:** Düğüme dokununca ekranın alt/üst kısmında tek kompakt kart açılır: Ad, etki açıklaması, `Seviye X/Y`, Maliyet, `"SATIN AL"` (veya `"Yeniden Doğuş X Gerekli"`).

### 7.2 Oyuncu Aksiyonu → Sistem Tepkisi → Geri Bildirim

| Oyuncu Aksiyonu | Sistem Tepkisi | Görsel / İşitsel / Haptic Geri Bildirim |
|---|---|---|
| Alınabilir düğüme tıklar | Detay kartı açılır; ikinci tık (veya karttaki Satın Al) seviyeyi artırır | Hex düğüm renklenir + pop-scale, komşu yeni düğümler çizgi animasyonuyla belirir, `UI_Buy_Success` |
| Prestij kilitli düğüme tıklar | Detay kartında ne işe yaradığı ve hangi Prestij'de açılacağı görünür | Kilit hafif sallanır, mor `"Yeniden Doğuş X gerekli"` vurgusu (merak ve hedef yaratır!) |
| Hedef mesafeye ulaşınca | `"PRESTİJ HAZIR!"` rozeti parlar | Garajda ve ağaçta altın/mor nabız parlaması |
| `"PRESTİJ YAP"` butonuna basar | Özet modalı açılır: **Kazanılacaklar** (`+X PP`, `×Y Para`, `Yeni Araç`) vs **Sıfırlanacaklar** | Net iki sütunlu karşılaştırma |
| Onay butonunu `1.0 sn` basılı tutar | Döngü sıfırlanır, kalıcı ödüller eklenir, yeni araç/halkalar açılır | Ekran parlaması (starburst) + konfeti + `STG_Perfect` + yeni açılan düğümlerin kilitlerinin kırılma animasyonu |

---

## 8. Developer İçin JSON Veri Yapısı (`SkillTree & Prestige`)

```json
{
  "prestige": {
    "coinMultLinear": 0.50,
    "coinMultPower": 0.15,
    "coinMultExponent": 1.5,
    "basePPStart": 3,
    "basePPPerLevel": 2,
    "overDistancePPBonusFactor": 0.50,
    "confirmHoldSeconds": 1.0,
    "tiers": [
      { "level": 0, "reqDistance": 850,   "unlockCarIds": ["car_03_school_bus", "car_04_ice_cream_van"] },
      { "level": 1, "reqDistance": 1700,  "unlockCarIds": ["car_05_rally_hatch"] },
      { "level": 2, "reqDistance": 2800,  "unlockCarIds": ["car_06_fire_truck", "car_08_military_jeep"] },
      { "level": 3, "reqDistance": 4500,  "unlockCarIds": ["car_09_monster_van"] },
      { "level": 4, "reqDistance": 6800,  "unlockCarIds": ["car_07_cyber_wedge"] },
      { "level": 5, "reqDistance": 9500,  "unlockCarIds": ["car_10_jet_racer"] },
      { "level": 6, "reqDistance": 13000, "unlockCarIds": [] }
    ],
    "infiniteReqBase": 900,
    "infiniteReqGrowth": 1.42
  },
  "skillTreeNodes": [
    { "id": "root_launch",      "branch": "core",    "parentId": "",                "minPrestige": 0, "maxLevel": 1, "baseCost": 0,     "growth": 1.00, "stat": "unlock_root",      "perLevel": 1.0,  "hexCoord": [0, 0] },
    { "id": "eco_coins",        "branch": "economy", "parentId": "root_launch",     "minPrestige": 0, "maxLevel": 5, "baseCost": 40,    "growth": 1.45, "stat": "coinMultAdd",      "perLevel": 0.12, "hexCoord": [-1, 0] },
    { "id": "eco_super_coins",  "branch": "economy", "parentId": "eco_coins",       "minPrestige": 0, "maxLevel": 5, "baseCost": 140,   "growth": 1.50, "stat": "pickupCoinAdd",    "perLevel": 0.20, "hexCoord": [-2, 1] },
    { "id": "eco_air_coins",    "branch": "economy", "parentId": "eco_super_coins", "minPrestige": 1, "maxLevel": 5, "baseCost": 450,   "growth": 1.55, "stat": "stuntCoinAdd",     "perLevel": 0.25, "hexCoord": [-3, 1] },
    { "id": "eco_magnet",       "branch": "economy", "parentId": "eco_coins",       "minPrestige": 1, "maxLevel": 3, "baseCost": 600,   "growth": 1.80, "stat": "magnetRadiusAdd",  "perLevel": 1.0,  "hexCoord": [-1, 1] },
    { "id": "eco_mega_coins",   "branch": "economy", "parentId": "eco_super_coins", "minPrestige": 3, "maxLevel": 3, "baseCost": 4500,  "growth": 2.00, "stat": "coinMultFactor",   "perLevel": 0.15, "hexCoord": [-2, 2] },
    { "id": "eco_jackpot",      "branch": "economy", "parentId": "eco_mega_coins",  "minPrestige": 5, "maxLevel": 3, "baseCost": 28000, "growth": 2.20, "stat": "distanceJackpot",  "perLevel": 0.40, "hexCoord": [-2, 3] },

    { "id": "spd_top",          "branch": "speed",   "parentId": "root_launch",     "minPrestige": 0, "maxLevel": 5, "baseCost": 45,    "growth": 1.45, "stat": "maxSpeedAdd",      "perLevel": 0.09, "hexCoord": [1, 0] },
    { "id": "spd_fuel",         "branch": "speed",   "parentId": "spd_top",         "minPrestige": 0, "maxLevel": 5, "baseCost": 40,    "growth": 1.45, "stat": "fuelSecondsAdd",   "perLevel": 1.0,  "hexCoord": [1, 1] },
    { "id": "spd_nitro",        "branch": "speed",   "parentId": "spd_top",         "minPrestige": 0, "maxLevel": 3, "baseCost": 180,   "growth": 1.70, "stat": "nitroUnlockDur",   "perLevel": 0.35, "hexCoord": [2, 0] },
    { "id": "spd_mega_launch",  "branch": "speed",   "parentId": "spd_top",         "minPrestige": 1, "maxLevel": 5, "baseCost": 380,   "growth": 1.55, "stat": "launchPowerAdd",   "perLevel": 0.08, "hexCoord": [2, 1] },
    { "id": "spd_roll",         "branch": "speed",   "parentId": "spd_mega_launch", "minPrestige": 1, "maxLevel": 5, "baseCost": 420,   "growth": 1.55, "stat": "rollFrictionRed",  "perLevel": 0.07, "hexCoord": [3, 1] },
    { "id": "spd_mega_roll",    "branch": "speed",   "parentId": "spd_roll",        "minPrestige": 2, "maxLevel": 3, "baseCost": 1800,  "growth": 1.85, "stat": "megaRollRed",      "perLevel": 0.08, "hexCoord": [4, 2] },
    { "id": "spd_ultra_launch", "branch": "speed",   "parentId": "spd_mega_launch", "minPrestige": 3, "maxLevel": 3, "baseCost": 5200,  "growth": 2.00, "stat": "launchBoostSec",   "perLevel": 0.60, "hexCoord": [2, 2] },
    { "id": "spd_mega_ramps",   "branch": "speed",   "parentId": "spd_mega_roll",   "minPrestige": 5, "maxLevel": 3, "baseCost": 32000, "growth": 2.20, "stat": "rampBoostMult",    "perLevel": 0.20, "hexCoord": [5, 2] },

    { "id": "air_wings",        "branch": "air",     "parentId": "spd_top",         "minPrestige": 0, "maxLevel": 5, "baseCost": 120,   "growth": 1.50, "stat": "wingsGravityRed",  "perLevel": 0.05, "hexCoord": [1, -1] },
    { "id": "air_tires",        "branch": "air",     "parentId": "air_wings",       "minPrestige": 0, "maxLevel": 3, "baseCost": 110,   "growth": 1.60, "stat": "bounceAdd",        "perLevel": 0.08, "hexCoord": [2, -1] },
    { "id": "air_super_glide",  "branch": "air",     "parentId": "air_wings",       "minPrestige": 1, "maxLevel": 5, "baseCost": 400,   "growth": 1.55, "stat": "glideGravityRed",  "perLevel": 0.04, "hexCoord": [1, -2] },
    { "id": "air_trampoline",   "branch": "air",     "parentId": "air_tires",       "minPrestige": 2, "maxLevel": 4, "baseCost": 1500,  "growth": 1.75, "stat": "bounceKeepSpeed",  "perLevel": 0.10, "hexCoord": [3, -1] },
    { "id": "air_mega_glide",   "branch": "air",     "parentId": "air_super_glide", "minPrestige": 3, "maxLevel": 3, "baseCost": 4800,  "growth": 2.00, "stat": "rampAirBonus",     "perLevel": 0.15, "hexCoord": [1, -3] },
    { "id": "air_space_grav",   "branch": "air",     "parentId": "air_mega_glide",  "minPrestige": 4, "maxLevel": 3, "baseCost": 14000, "growth": 2.10, "stat": "spaceGravityRed",  "perLevel": 0.10, "hexCoord": [2, -4] },
    { "id": "air_super_space",  "branch": "air",     "parentId": "air_space_grav",  "minPrestige": 5, "maxLevel": 2, "baseCost": 38000, "growth": 2.40, "stat": "airFuelSave",      "perLevel": 0.35, "hexCoord": [3, -5] },

    { "id": "sm_power",         "branch": "smash",   "parentId": "eco_coins",       "minPrestige": 0, "maxLevel": 5, "baseCost": 90,    "growth": 1.50, "stat": "obstacleLossRed",  "perLevel": 0.08, "hexCoord": [-1, -1] },
    { "id": "sm_coin_break",    "branch": "smash",   "parentId": "sm_power",        "minPrestige": 1, "maxLevel": 5, "baseCost": 480,   "growth": 1.55, "stat": "breakCoinReward",  "perLevel": 6.0,  "hexCoord": [-1, -2] },
    { "id": "sm_super_smash",   "branch": "smash",   "parentId": "sm_power",        "minPrestige": 2, "maxLevel": 4, "baseCost": 1700,  "growth": 1.80, "stat": "heavyLossRed",     "perLevel": 0.12, "hexCoord": [-2, -1] },
    { "id": "sm_juggernaut",    "branch": "smash",   "parentId": "sm_super_smash",  "minPrestige": 4, "maxLevel": 3, "baseCost": 15000, "growth": 2.10, "stat": "nitroCrushCoins",  "perLevel": 25.0, "hexCoord": [-3, -1] }
  ],
  "permanentPerks": [
    { "id": "pp_start_coins", "maxLevel": 5, "costsPP": [2, 3, 5, 8, 12],  "perLevel": 300 },
    { "id": "pp_perm_speed",  "maxLevel": 5, "costsPP": [3, 5, 8, 12, 18], "perLevel": 0.05 },
    { "id": "pp_perm_fuel",   "maxLevel": 5, "costsPP": [3, 5, 8, 12, 18], "perLevel": 0.60 },
    { "id": "pp_keep_equip",  "maxLevel": 1, "costsPP": [6],               "perLevel": 1.0 },
    { "id": "pp_extra_pp",    "maxLevel": 5, "costsPP": [4, 7, 11, 16, 24],"perLevel": 0.20 },
    { "id": "pp_discount",    "maxLevel": 5, "costsPP": [4, 7, 11, 16, 24],"perLevel": 0.06 }
  ],
  "saveDataV3Additions": [
    "prestigeLevel",
    "prestigePoints",
    "cycleBestDistance",
    "allTimeBestDistance",
    "skillNodeLevels{nodeId:lvl}",
    "permanentPerkLevels{perkId:lvl}"
  ]
}
```
