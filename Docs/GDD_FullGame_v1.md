# Launch Your Car — Full Game Design Document (v1.0 — Production)

**Tür:** Mobil 3D Arcade Vehicle Launcher / Stunt Runner  
**Platform:** iOS & Android · **Portrait (Dikey) kilitli** · Tek el / tek başparmak kontrol  
**Sanat Yönü:** *Toybox Stunt Arcade* (Pixar-meets-Hot-Wheels — `Docs/ArtBible.md` v2.0)  
**Ses Yönü:** Oyuncak kutusu sıcaklığı, pentatonik ödül skalası (`Docs/AudioBible.md`)  
**Önceki Aşama:** `Docs/GDD_MVP.md` (v0.2 + QA kararları tamamlandı; bu doküman tam oyunun üretim master spesifikasyonudur)

> **Tasarım Kuralı:** Bu belge *"nasıl kodlanacağını"* değil *"ne olması gerektiğini"* tanımlar. Tüm formüller ve tablolar **veri odaklıdır**; tüm sayılar ScriptableObject/JSON yapılandırmalarından okunmalıdır.

---

## 1. Oyun Vizyonu & MVP'den Tam Oyuna Geçiş

**Tek Cümlelik Fantezi:**  
*"Oyuncak kutusundan fırlayan roketli arabaları mükemmel zamanlamayla ateşle, havada süzül, engelleri aş ve her turda biraz daha çılgın bir araçla rekor kır."*

### MVP → Full Game Fark Özeti

| Alan | MVP (Tamamlandı) | Full Game v1.0 (Hedef) |
|---|---|---|
| Araçlar | 1 araç (`starter_truck`) | **11 benzersiz araç** (özel stat + Signature Perk + farklı sürüş hissiyatı) |
| Yükseltme | 4 pasif (Lv.20) + 3 ekipman (Lv.10) | **Global Garaj Yükseltmeleri:** 4 pasif (Lv.25 / Launch Lv.15) + 3 ekipman (Lv.12) + görsel kademe evrimi |
| Sürüş Derinliği | Yön + Nitro + 9 obje | **+ Stunt Combo Sistemi** (Air-Time, Near Miss, Boost/Ramp zinciri → `Row_Bonus`) |
| Dünya & Biyomlar | 3 bölge (0–4000 m) | **3 Toybox Biyomu** (`Sunny Valley`, `Red Canyon`, `Alpine Peaks`) + **5000 m+ Overdrive Döngüsü** |
| Meta-İlerleyiş | 5 Kilometre Taşı | **9 Kilometre Taşı (250 m – 10.000 m)** + **3 Aktif Mini Görev** + **11 Araç Koleksiyonu** |
| Monetizasyon | Extra Fuel Reklamı | Extra Fuel Reklamı (sürüş içi) + **Sonuç Ekranı 2x Coin Reklamı** (isteğe bağlı, zorunlu reklam yok) |

---

## 2. Oyunun Akışı & Üç Katmanlı Döngü

### 2.1 Mikro Döngü (Tek Tur: 17–70 sn)

```
GARAJ (Araç / Yükseltme)
   │  [1 dokunuş: LAUNCH!]
   ▼
ŞARJ (3.75 sn — Yeşil bölgede tut)
   │  [Süre = 0 → Tier patlaması]
   ▼
SÜRÜŞ (Benzin bitene kadar yön + Nitro + Stunt Combo)
   │  [Benzin = 0]
   ▼
ROLL-OUT (Süzülüp durma — Clutch Save fırsatı: fuel_can / Extra Fuel Ad)
   │  [Hız < 2 m/s (1 sn) veya END RUN HERE]
   ▼
SONUÇ (Mesafe + Coin + Stunt Bonus + 2x Ad + Hızlı Yükseltme)
   │  [1 dokunuş: LAUNCH AGAIN] ──► ŞARJ   (veya [GARAGE] ──► GARAJ)
```

- **Altın Retention Kuralı:** Sonuç ekranından yeni fırlatmaya geçiş **≤ 1–2 dokunuş** ve **≤ 3 saniye** olmalıdır.
- **Kazanma / Kaybetme:** Ölüm, can veya "Game Over" yoktur. Her tur pozitif ilerleme (coin, görev ilerlemesi veya yeni rekor) üretir.

### 2.2 Orta Döngü (Tek Oturum: 5–12 dk / ~8–15 Tur)
- Oyuncu her 1–2 turda bir yükseltme alır → her 3–4 turda bir Mini Görev tamamlar → her 6–12 turda bir yeni araç veya yeni biyom açar.
- **Karar İkilemi (Meaningful Choice):** Oyuncu cüzdanındaki parayı *"Hemen ucuz pasif yükseltme mi alayım, yoksa 3 tur biriktirip yeni araç mı açayım?"* sorusu etrafında harcar.

### 2.3 Makro Döngü (Çok Günlü İlerleyiş: 100–120 Tur / 3–5 Gün)
- **Hedef 1 (İlk 5 dk — Tur 7):** İlk yeni araç (`Dune Buggy`) açılır.
- **Hedef 2 (İlk 15 dk — Tur 19–22):** `Muscle Car` + **Red Canyon** biyomu (1.200 m).
- **Hedef 3 (Orta Oyun — Tur 45–55):** `Ice Cream Van` (farm) → `Rally Hatch` + **Alpine Peaks** (2.800 m).
- **Hedef 4 (İleri Oyun — Tur 70–95):** `Fire Truck` → `Military Jeep` → `Monster Van` → **Overdrive Döngüsü** (5.000 m+).
- **Hedef 5 (Final — Tur 100–110):** `Cyber Wedge` → Efsanevi **`Jet Racer`** (100.000 coin) ile **10.000 m** ustalık kilometre taşını devirmek.

---

## 3. Çekirdek Mekanikler & Yeni Sistem Akışları

### 3.1 Şarj Mekaniği — Revize v3.0 Kadran & 3 Kademeli Para Çarpanı (`3.75 sn`)

> **Konsept Referansı:** `Assets/Concepts/ConceptV3_ChargeGauge_Supercell.png` · **Sprite'lar:** `Assets/Art/UI/Gauge/` (`UI_Gauge_Bg`, `UI_Gauge_ArcFill`, `UI_Gauge_Needle` pivot `0.5, 0.16`, `UI_Gauge_MultSeg_Bg`, `UI_Gauge_MultSeg_Fill`).

**Temel Kural (Neden `targetGreenSeconds = 2.40 sn`?):**
- Toplam şarj süresi `3.75 sn`'dir. İbrenin `0`'dan yeşil bölge başlangıcına (`0.55`) çıkması `1.00 sn` sürer (`riseRate = 0.55/sn`), dolayısıyla geriye en fazla `2.75 sn` kalır.
- Üstteki 3 kademeli barın `%100` dolma hedefi **`targetGreenSeconds = 2.40 sn`** olarak tanımlanır (`0.35 sn` insani tepki payı bırakır — böylece usta oyuncu gerçekten `3/3 MAX PERFECT! x2.0!` yapabilir).
- **Birikimli (Non-Decaying) Dolum:** İbre yeşil bölgeden çıktığında (altına düştüğünde veya kırmızıya taştığında) dolmuş barlar **geri boşalmaz**; yalnızca ibre yeşil bölgedeyken dolmaya devam eder.
- **Ekranda Kritik Bilgi:** Üstte yay boyunca dizilmiş 3 kademe barı (`+22°` Sol / `0°` Orta / `−22°` Sağ), ortada kadran + ibre + yeşil/kırmızı bölge, altta canlı **Coin Çarpan Rozeti** (`x1.0` → `x1.25` → `x1.5` → `x2.0!`) ve üstte geri sayım (`03.750`).

| Oyuncu Aksiyonu | Sistem Tepkisi | Görsel / İşitsel / Haptic Geri Bildirim |
|---|---|---|
| Arabaya dokun ve basılı tut | Sayaç (`3.750s`) başlar. İbre `+0.55/sn` yükselir | Motor devri pitch ↑ (`veh.charge.rev`), egzoz dumanı, araba mikro titrer, kamera yaklaşır |
| Parmağı kaldır | İbre `−0.80/sn` düşer (sayaç **durmaz**) | Devir düşüşü (`veh.charge.release`), duman azalır |
| İbre Yeşil Bölgede | `greenTime` birikir; üstteki 3 bar sırayla dolar (`fill01 = clamp01(greenTime / 2.40)`) | Kadran içi yeşil glow, ritmik hafif haptic, `veh.charge.green` |
| **Bar 1 Dolar (`≥ 0.80 s`)** | Kademe `1` kilitlenir: `launchCoinMult = x1.25` (`Good`) | Sol bar parlak **Yeşil (`#39D353`)**, alt rozet `x1.25` pop-scale, chime + `Light` haptic |
| **Bar 2 Dolar (`≥ 1.60 s`)** | Kademe `2` kilitlenir: `launchCoinMult = x1.50` (`Great`) | Orta bar parlak **Altın (`#FFD600`)**, alt rozet `x1.5` pop-scale, yüksek chime + `Medium` haptic |
| **Bar 3 Dolar (`≥ 2.40 s`)** | Kademe `3` kilitlenir: `launchCoinMult = x2.00` (`MAX PERFECT!`) | Sağ bar **Turuncu-Altın (`#FF8A1E`)**, alt rozet `x2.0!`, kadran arkasında `UI_Glow_Starburst` + iki `ICON_Star` parlar, `Success` haptic |
| İbre Kırmızı Bölgede | `greenTime` artmaz (mevcut barlar korunur) | Kırmızı uyarı glow, egzoz geri tepmesi + `veh.charge.limiter` |
| Süre = `0.000` | Kilitlenen kademeye göre `launchMult` (hız) ve `launchCoinMult` (tur para çarpanı) uygulanır, araç fırlar | `0.08 sn` sıkışma → `0.12 sn` patlama, FOV artışı, hız çizgileri, Overlay `TierPopup` (0.85 sn) + Tier stinger |

| Kademe (Tier) | Dolum Eşiği (`greenTime`) | Dolu Bar | Hız Çarpanı (`launchMult`) | Tur Para Çarpanı (`launchCoinMult`) |
|---|---|---|---|---|
| **Weak** *(0/3)* | `< 0.80 sn` (`< 33.3%`) | `0 / 3` | `×0.85` | **`×1.00`** |
| **Good** *(1/3)* | `0.80 – 1.59 sn` (`33.3–66.5%`) | `1 / 3` (Yeşil) | `×1.00` | **`×1.25`** |
| **Great** *(2/3)* | `1.60 – 2.39 sn` (`66.6–99.9%`) | `2 / 3` (Altın) | `×1.15` | **`×1.50`** |
| **MAX PERFECT!** *(3/3)* | `≥ 2.40 sn` (`100%`) | `3 / 3` (Turuncu-Altın) | `×1.30` | **`×2.00`** |

> **Ödül Uygulama Kuralı:** `launchCoinMult`, tur sonunda kazanılan **Mesafe + Toplanan + Stunt** coinlerine çarpılır (Kilometre Taşı / Milestone ödüllerine çarpılmaz). İlk dokunuş yapılmadan sayaç başlamaz. İpucu metni yalnızca ilk 3 turda gösterilir.

### 3.2 Sürüş, Kontrol ve Ekipman Akışı (Portrait, Tek El)

| Oyuncu Aksiyonu | Sistem Tepkisi | Görsel / İşitsel / Haptic Geri Bildirim |
|---|---|---|
| Ekranda sağa/sola kaydır | Yanal hedef konuma kayar (`lateralSpeed`, havada `×0.5`); bırakınca düzleşir | Araç gövdesi yana yatar (araca özel `rollAngle`), lastik izi |
| Nitro'ya bas / Çift dokun / Yukarı kaydır | `nitroDur` sn boyunca `vMax ×1.5`, ivme `×2` (Lv.0'da kilitli) | Seviyeye göre renklenen alev, FOV +10, hız çizgileri, `veh.nitro.burst`, orta haptic |
| Nitro şarjı = 0 → `REFILL` tıkla | `0.6 sn` grace period sonrası onaysız coin düşer, 1 tam dolum verir | Coin düşüş sesi + anında dolum parlaması (yetersiz bakiyede pasif) |
| Rampadan çık | `15°` (küçük) veya `30°` (büyük, hız `×1.1`) açıyla havalanır | Büyük rampada `0.22 sn` `0.65×` slow-mo, kamera yükselir |
| Havada uçuş | `wings` seviyesi + araç hava bonusu yerçekimini azaltır | Kanatlar açılır, rüzgar sesi artar, kanat ucu izi (wingtip trail) |
| İniş | Düşey hız eşiğine göre hız kaybı ve sekme (`big_tires` + araç bonusu) | Süspansiyon squash-stretch, biyom renginde toz bulutu, hafif sarsıntı |
| `RollOut`'ta `fuel_can` / `Extra Fuel` al | **Clutch Save:** Motor yeniden ateşlenir, `Driving` fazına geri dönülür | Müzik LPF açılır, motor kükremesi, `"+1.5s"` / `"+5.0s"` bildirimi |
| `END RUN HERE` (0.4 sn basılı tut) | Dolum tamamlanınca tur anında sonuç ekranına geçer | Dolum barı + yükselen tık sesi; erken bırakılırsa iptal |

### 3.3 YENİ: Stunt & Hız Zinciri (Stunt Combo Sistemi)

MVP'de boş veya düşük kalan `Row_Bonus` satırını canlandıran, oyuncuya *"sadece düz gitme, risk al ve ustalaş!"* diyen hafif beceri katmanıdır.

- **Ekranda Kritik Bilgi:** Yalnızca combo aktifken (`≥ 2` zincir) mesafe sayacının hemen altında küçük bir rozet (`x1.4 STUNT`) + ince eriyen süre çizgisi görünür. HUD'ı kalabalıklaştırmaz.
- **Combo Süresi:** Her aksiyon combo zamanlayıcısını **3.5 sn** olarak yeniler.
- **Sıfırlanma:** Süre dolduğunda mevcut birikmiş stunt puanı güvenli şekilde kasaya (`runStuntBonusCoins`) aktarılır ve sayaç kapanır. Bir engele çarpıldığında (`cone` hariç — veya Heavy Bumper / Armored araçlarda hariç) **aktif combo çarpanı sıfırlanır** (birikmiş eski bonuslar korunur).

| Stunt Aksiyonu | Tetikleme Koşulu | Taban Bonus Coin | Çarpan Artışı | Geri Bildirim |
|---|---|---|---|---|
| **Air Time** | Rampadan sonra havada geçirilen her `0.5 sn` | `+2` | `+0.10` | Kanat rüzgarı + kısa parıltı |
| **Big Jump** | Tek atlayışta `≥ 2.0 sn` havada kalmak | `+10` | `+0.25` | `"BIG AIR!"` küçük pop + chime |
| **Near Miss** | `crate` veya `wall_low` engelini `< 1.1 m` yanal mesafeden geçmek | `+6` | `+0.20` | Kısa "whoosh" sesi + hafif haptic + `"CLOSE!"` |
| **Boost Chain** | `boost_pad` veya `launch_station` üzerinden geçmek | `+8` | `+0.20` | Kamera zoom + enerji parıltısı |
| **Perfect Landing** | İnişte düz ve düşük hız kaybıyla teker koymak | `+5` | `+0.15` | Temiz lastik sesi + kıvılcım |

- **Maksimum Çarpan:** `x2.50` (`comboMultiplier = min(2.5, 1.0 + accruedMult)`).
- **Sonuç Hesabı:** `stuntBonusCoins = floor(rawStuntPoints × comboMultiplier × incomeMult)`.

### 3.4 YENİ: Mini Görevler (3 Aktif Hedef)

- Garajda (veya Sonuç ekranında tek satır bildirimle) aynı anda **3 aktif mini görev** bulunur.
- Tamamlanan görev otomatik ödül verir (veya tek tıkla "TOPLA") ve anında havuzdan yeni bir görev gelir.
- **Görev Havuzu Örnekleri (Veri Odaklı):**
  - *Tek turda `X` rampa kullan* (3 / 5 / 8)
  - *Toplam `X` coin topla* (50 / 150 / 400)
  - *`X` kez Perfect fırlatma yap* (1 / 2 / 3)
  - *Tek turda `X` kez Near Miss yap* (3 / 6 / 10)
  - *Havada toplam `X` sn kal* (8 / 20 / 40)
  - *`X` kez `fuel_can` topla* (2 / 5 / 10)
  - *`X` farklı araçla tur at* (2 / 3) *(oyuncuyu koleksiyonu denemeye teşvik eder)*
- **Ödül Ölçeği:** `missionReward = round(baseReward × (1 + 0.15 × completedMissionTier))` — ortalama olarak oyuncunun o anki tur gelirinin **%35–50'si** kadar ek itici güç sağlar.

---

## 4. Araç Kadrosu, Açma & Yükseltme Mekaniği (11 Mevcut + Ölçeklenebilir)

### 4.1 Yeni Araba Açma & Yükseltme Nasıl Çalışır? (2 Katmanlı Sistem)

Oyuncunun hem yeni araba alırken **asla güç kaybetmemesi**, hem aradaki arabaları pas geçmemesi hem de 20+ arabaya kadar ölçeklenebilmesi için sistem iki net katmana ayrılır:

#### A. Yeni Araba Açma Akışı (Mesafe Kilidi → Coin ile Satın Alma)
Her arabanın Garajda **3 net durumu** vardır:
1. **`LOCKED` (Mesafe Kilidi):** Oyuncu henüz gerekli rekor mesafeye ulaşmamıştır. Garajda 3D modeli döner ve önizlenebilir, altında hedef yazar (ör. *"Red Canyon'a ulaş — 1.200 m"*). Bu, oyuncuya net hedef verir ve ara araçları pas geçmesini engeller.
2. **`UNLOCKED` (Satın Alınabilir):** Hedef mesafeye ulaşıldığı an kilit kırılır (Sonuç ekranında *"YENİ ARAÇ MAĞAZADA AÇILDI!"* kutlaması çıkar). Oyuncu artık Coin ile satın alabilir.
3. **`OWNED / EQUIPPED` (Sahip Olunan / Seçili):** Satın alındığı an otomatik kuşandırılır; oyuncu sahip olduğu araçlar arasında serbestçe geçiş yapabilir.

#### B. Yükseltme Akışı (Global Garaj + 5 Yıldızlı Araç Tune)
- **Katman 1 — Global Garaj Yükseltmeleri (Zorunlu / Çekirdek):** `Fuel`, `Speed`, `Income`, `Launch`, `Wings`, `Big Tires`, `Nitro` seviyeleri **tüm araçlarda ortaktır** ve yeni araç alınca **asla sıfırlanmaz**. Oyuncu yeni araç aldığı saniye eski aracından daha güçlü hisseder.
- **Katman 2 — Araç Seviyesi / Car Tune (`1★ → 5★`, Opsiyonel Derinlik):** Oyuncu favori bir aracını sevdiyse, aracın kartındaki tek bir `"TUNE"` butonuyla o aracı `Lv.1 → Lv.5` yükseltebilir. Her Tune seviyesi o aracın **temel statlarını `+%8`** ve **Signature Perk etkisini `+%10`** güçlendirir. *(Not: v1.0'da sadece Katman 1 ile çıkılıp Katman 2 v1.1'de açılabilir; veri şeması ikisine de hazırdır.)*

| Oyuncu Aksiyonu | Sistem Tepkisi | Görsel / İşitsel / Haptic Geri Bildirim |
|---|---|---|
| Hedef mesafeyi geçer (örn. 1.200 m) | İlgili araç `LOCKED → UNLOCKED` olur | Sonuç ekranında kilit kırılma animasyonu + `"YENİ ARAÇ AÇILDI"` + garaj ikonunda bildirim noktası |
| Garajda kilitli araca dokunur | 3D sahnede araç döner, statları ve perk'i görünür | Satın al butonu pasif, üstünde kilit ikonu + `"1.200 m gerekli"` yazar |
| Açık aracı Coin ile satın alır | Coin düşer, araç `OWNED + EQUIPPED` olur | Araç 3D sahnede gökten düşerek / parlayarak iner (pop-scale), `UI_Buy_Success` + konfeti + Success haptic |
| Sahip olunan araca `TUNE (★)` basar | Aracın `tuneLevel` +1 artar (maks 5), stat/perk güncellenir | Yıldız dolar, araç etrafında tamir/kıvılcım efekti, `UI_Upgrade_Pip` |

### 4.2 11 Araçlık Denge ve Yetenek Tablosu (Mevcut Prefablar)

> Sıralama (`sortOrder`) oyuncunun ilerleyiş ritmine göre dizilmiştir (`car_07_cyber_wedge` görsel ve fantezi olarak Tier 4 endgame'de yer alır). Her yeni biyom girişinde 1–2 yeni araç mağazada açılır.

| Sıra | ID (`Prefab`) | Vitrin Adı (EN / TR) | Tier / Sınıf | Kilit Mesafesi | Fiyat (Coin) | Hız Çarp. | Baz Yakıt | Sürüş / Ağırlık Hissi | Benzersiz Pasif Yetenek (Signature Perk) |
|---|---|---|---|---|---|---|---|---|---|
| 0 | `starter_truck` (`PF_StarterTruck`) | **Starter Truck** / Başlangıç Kamyoneti | T0 · Dengeli | `0 m` | `0` (Açık) | `×1.00` | `+0.0s` | Orta yatma, standart yaylanma | **All-Rounder:** Dengeli temel sürüş (pasif yok) |
| 1 | `car_01_dune_buggy` (`PF_Car_01_DuneBuggy`) | **Dune Buggy** / Kum Buggy'si | T1 · Hafif / Hava | `250 m` | `450` | `×1.07` | `+0.5s` | Çok keskin yön (`×1.20`), hafif gövde | **Featherframe:** Havada ek `−%15` yerçekimi, `+%5` sekme |
| 2 | `car_02_muscle_car` (`PF_Car_02_MuscleCar`) | **Muscle Car** / Klasik V8 | T1 · Hız / Drag | `650 m` | `1.200` | `×1.16` | `+0.5s` | Yere yakın, sert süspansiyon, tok çıkış | **Supercharger:** `Great`/`Perfect` fırlatmada ek `+%15` launch hızı + `+%5` coin |
| 3 | `car_03_school_bus` (`PF_Car_03_SchoolBus`) | **School Bus** / Okul Otobüsü | T2 · Ağır / Tank | `1.200 m` *(B2)* | `2.600` | `×1.16` | `+1.5s` | Ağır yatma (`×0.85` çeviklik), tok iniş | **Heavy Bumper:** Engel hız kaybı `−%50`; `cone` hız kesmez |
| 4 | `car_04_ice_cream_van` (`PF_Car_04_IceCreamVan`) | **Ice Cream Van** / Dondurma Kamyonu | T2 · Ekonomi / Farm | `1.700 m` | `4.800` | `×1.22` | `+1.5s` | Yumuşak yaylı, eğlenceli salınım | **Sweet Magnet:** `3.5 m` yarıçap **yalnızca `coin`** mıknatısı (`fuel_can` hariç) + tüm coinlere `+%35` bonus |
| 5 | `car_05_rally_hatch` (`PF_Car_05_RallyHatch`) | **Rally Hatch** / Ralli Canavarı | T2 · Çevik / Boost | `2.400 m` *(B3)* | `8.500` | `×1.32` | `+2.0s` | Çok çevik (`×1.18`), keskin tepki | **Turbo Grip:** Boost Pad & Nitro süresi `+%25`; çöl sürtünme cezasını yok sayar |
| 6 | `car_06_fire_truck` (`PF_Car_06_FireTruck`) | **Fire Truck** / İtfaiye Roketi | T3 · Dayanıklı / Yakıt | `3.200 m` | `14.500` | `×1.38` | `+3.0s` | Ağır ama güçlü ivme, derin motor sesi | **Mega Tank:** `fuel_can` `+%40` ek yakıt verir; Clutch Save'de `2 sn` bedava boost |
| 7 | `car_08_military_jeep` (`PF_Car_08_MilitaryJeep`) | **Military Jeep** / Zırhlı Cip | T3 · Zırhlı / Off-Road | `4.200 m` *(B4)* | `23.000` | `×1.45` | `+2.5s` | Stabil, sarsılmaz arazi süspansiyonu | **Armored Chassis:** Tüm engel hız kayıpları `−%60`; iniş hız kaybı `−%30` |
| 8 | `car_09_monster_van` (`PF_Car_09_MonsterVan`) | **Monster Van** / Canavar Minibüs | T3 · Zıplama / Stunt | `5.200 m` | `36.000` | `×1.55` | `+3.0s` | Yüksek yaylanma, devasa iniş squash'ı | **Mega Bounce:** Ek `+%25` sekme, rampalardan `+%15` çıkış hızı + `+%20` coin |
| 9 | `car_07_cyber_wedge` (`PF_Car_07_CyberWedge`) | **Cyber Wedge** / Siber Kama | T4 · Aero / Nitro | `6.500 m` *(B5)* | `58.000` | `×1.70` | `+3.5s` | Jilet gibi keskin (`×1.15`), alçak aero | **Flux Capacitor:** Her tur `+1` ücretsiz Nitro şarjı, Nitro sırasında yakıt tüketimi `0`, yeşil şarj bölgesi `+%20` geniş |
| 10 | `car_10_jet_racer` (`PF_Car_10_JetRacer`) | **Jet Racer** / Süpersonik Jet | T4 · Efsanevi Apex | `8.000 m` *(B6)* | `95.000` | `×1.90` | `+4.0s` | Ultra pürüzsüz, uçak gibi süzülme | **Afterburner Wings:** Yerleşik `−%25` hava yerçekimi, `+1` ücretsiz Nitro, rampalarda otomatik kısa art yakıcı itişi + `+%35` coin |

### 4.3 Car Tune (`1★ → 5★`) Maliyet & Etki Formülü (Katman 2)
```text
tuneCost(tuneLvl) = round(car.unlockCost × 0.35 × (1.65 ^ (tuneLvl - 1)))   // Starter Truck için baz maliyet: 150 coin
tunedStatBonus    = 1 + 0.08 × (tuneLvl - 1)   // Lv.5'te +%32 temel hız/yakıt
tunedPerkBonus    = 1 + 0.10 × (tuneLvl - 1)   // Lv.5'te +%40 perk gücü
```

### 4.4 Araç Seçim Ekranı (Garaj — Vehicle Shop) Kritik Bilgileri
- Araç adı, Tier/Yıldız rozeti, 3 özet stat çubuğu (`Hız`, `Yakıt`, `Dayanıklılık/Özel`), tek satır Signature Perk açıklaması, kilit mesafesi veya fiyat / `"SEÇİLİ"` / `"SEÇ"` / `"TUNE ★"` durumu.

---

## 5. Geliştirme Sistemi (Pasifler + Ekipman Evrimi)

### 5.1 Pasif Geliştirmeler (Global)

| ID | Ad | Etki / Seviye | Maks Sv. | Baz Maliyet | Büyüme (`growth`) | Toplam Maks Etki |
|---|---|---|---|---|---|---|
| `fuel` | Yakıt Deposu | `+0.65 sn` | `25` | `40` | `1.22` | `+16.25 sn` yakıt |
| `speed` | Maks. Hız | `+%7` `vMax` | `25` | `50` | `1.22` | `+%175` hız çarpanı |
| `income` | Para Geliri | `+%10` coin | `25` | `60` | `1.22` | `×3.50` gelir |
| `launch` | Fırlatma Alanı | `+0.01` yeşil genişlik | `15` | `70` | `1.22` | `0.20 → 0.35` genişlik |

### 5.2 Ekipman Geliştirmeleri (Global + Görsel Kademeler)

| ID | Ad | Etki / Seviye | Maks Sv. | Baz Maliyet | Büyüme | Görsel Evrim Kademeleri |
|---|---|---|---|---|---|---|
| `wings` | Kanatlar | Havada yerçekimi `−%4/sv` | `12` | `150` | `1.24` | Lv.1: Kanatlar takılır · Lv.6: Beyaz kanat ucu izi · Lv.10: Parlak altın iz |
| `big_tires` | Büyük Lastik | Sekme `+%5/sv`, iniş kaybı `−%4/sv` | `12` | `120` | `1.24` | Lv.1: `wheel_big` aktif · Lv.6: Jant/ölçek `×1.08` · Lv.10: İnişte şok halkası |
| `nitro` | Nitro | Lv.0 kilitli; Lv.1+: `1 + floor((lvl-1)/3)` şarj, süre `1.5 + 0.15·lvl` sn | `12` | `200` | `1.25` | Lv.1: Turuncu alev (`equip_nitro`) · Lv.5: Mavi plazma alev · Lv.10: Mor-altın süper alev |

- **Maliyet Formülü:** `cost(lvl) = round(baseCost × growth ^ lvl)` (`lvl` 0'dan başlar).
- **Nitro Refill (Sürüş İçi):** Aynı Nitro buton slotunda şarj `0` olunca açılır, `0.6 sn` grace period, onaysız tek dokunuş. Maliyet: `round(14 × 1.5 ^ refillCountInRun)`.

---

## 6. Dünya Tasarımı, Biyom Genişleme Haritası ve Yeni Engel/Booster Dengesi

### 6.1 Ölçeklenebilir Biyom Yol Haritası (3 Mevcut → 6+ Biyom & Dinamik Overdrive)

> **Ölçekleme Kuralı:** `Overdrive` sabit bir metrede değil, her zaman **`lastBiomeEndMeters`** sonrasında başlar. Yeni biyom eklendiğinde `ZoneCatalog`'a 1 kayıt eklenir ve Overdrive otomatik ileri kayar; mevcut sistemler bozulmaz.

| # | Biyom ID | Vitrin Adı | Mesafe Aralığı | Durum | Benzersiz Fizik / Oynanış Mekaniği | Biyomda Açılan Araçlar |
|---|---|---|---|---|---|---|
| **B1** | `meadow` | **Sunny Valley** | `0 – 1.200 m` | **Mevcut** | Standart asfalt (`sürtünme ×1.00`), öğretici slalom | `Starter Truck`, `Dune Buggy`, `Muscle Car` |
| **B2** | `desert` | **Red Canyon** | `1.200 – 2.400 m` | **Mevcut** | Kumlu/sıcak asfalt (`sürtünme ×1.15`), dar `wall_low` kapıları | `School Bus`, `Ice Cream Van` |
| **B3** | `snow` | **Alpine Peaks** | `2.400 – 4.200 m` | **Mevcut** | Kaygan buzlu zemin (`sürtünme ×0.55` — uzun roll-out!), yoğun engel koridoru | `Rally Hatch`, `Fire Truck` |
| **B4** | `coastal` | **Tropical Pier** | `4.200 – 6.000 m` | **Planlandı** | **Yan Rüzgar Bölgeleri** (havada yanal itiş — kanatlı uçuşa ustalık katar) | `Military Jeep`, `Monster Van` *(+ yeni: Hover Buggy / Lifeguard Truck)* |
| **B5** | `volcano` | **Lava Ridge** | `6.000 – 8.000 m` | **Planlandı** | **Termal Hava Akımları** (havada ani yükselme) + yoğun kaya barikatları | `Cyber Wedge` *(+ yeni: Magma Drill / Armored Tank)* |
| **B6** | `neon_city` | **Neon Skyway** | `8.000 – 10.500 m` | **Planlandı** | **Çift Hız Şeridi** + yüksek hızlı yoğun trafik engelleri, en yüksek coin yoğunluğu | `Jet Racer` *(+ yeni: Formula X / Space Shuttle Car)* |
| **∞** | `overdrive` | **Overdrive Loop +N** | `lastBiomeEndMeters+` (her `2.500 m`) | **Aktif** | Mevcut biyomlar sırayla döner; her döngüde coin **`+%20`**, engel yoğunluğu **`+%15`** (tavan `+%45`) | Sonsuz ustalık & rekor |

> **Ödül Kuralı (QA Y-4):** Tüm biyomlarda `firstEnterReward = 0`. Tüm mesafe bazlı tek seferlik para ödülleri yalnızca **Kilometre Taşları (§7.2)** üzerinden verilir.

### 6.2 Harita Revizyonu: Booster & Rampaları Kısma, Engelleri Çoğaltma

*Mevcut MVP Analizi:* Mevcut 9 chunk'ın **%100'ünde** rampa veya booster vardı (hatta 3'ünde 100 m içinde 2 adet!). Bu durum sürüşü sürekli uçuş/boost haline getirip engellerin önemini azaltıyor, rampanın ve boost'un nadir/heyecanlı hissini öldürüyordu.

**Yeni Kural 1 — Chunk Havuzu Tip Dağılımı (Çoğu Chunk'ta Booster/Rampa YOKTUR!):**
- **%60 Saf Engel & Slalom Chunk'ları:** `0` rampa, `0` booster, `0` launch station. Yalnızca engeller, şerit kapıları, coin hattı (+ opsiyonel riskli `fuel_can`).
- **%25 Stunt / Rampa Chunk'ları:** Yoğun engellerin ardından **en fazla 1** rampa (`ramp_small` veya `ramp_big`) + havada coin yayı.
- **%15 Hız / Fırlatma Chunk'ları:** Dar bir engel geçidinden ödül olarak çıkılan **en fazla 1** `boost_pad` veya nadir `launch_station`.

**Yeni Kural 2 — Küresel Spawner Mesafe Cooldown'ı (Arka Arkaya Çıkma Yasağı):**
Chunk seçilse bile, aşağıdaki minimum mesafe dolmadıysa ilgili yardımcı obje spawn edilmez (yerine engel veya coin satırı gelir):

| Obje Türü | Eski Sıklık | Yeni Minimum Aralık (Cooldown) | Oyuncu Hissiyatı |
|---|---|---|---|
| `ramp_small` | ~Her 150 m | **Min. 300 m** (ort. 350–450 m) | Ritim kıran mini sıçrama |
| `ramp_big` | ~Her 200 m | **Min. 600 m** (ort. 700–900 m) | Beklenen büyük atlayış anı |
| `boost_pad` | ~Her 180 m | **Min. 450 m** (ort. 500–650 m) | Dar koridor sonrası hız ödülü |
| `launch_station` | ~Her 300 m | **Min. 1.200 m** (biyom başına 1–2 kez!) | **Nadir Süper Olay (Jackpot!)** |
| `fuel_can` | ~Her 150 m | **Min. 400 m** (riskli şeritte) | Benzin kararını anlamlı kılar |

**Yeni Kural 3 — Artırılmış Engel Bütçesi (100 m Chunk = 4 Satır × 25 m):**
Yol genişliği `11 m` (3 şerit: Sol `−3.2 m`, Orta `0 m`, Sağ `+3.2 m`).

| Zorluk | Eski Engel / 100 m | Yeni Engel / 100 m | Yardımcı (Ramp/Boost) Şansı | Örnek Engel Desenleri |
|---|---|---|---|---|
| **Easy** (`Sunny Valley`) | `1–2` | **`4 – 5` engel** (`cone` + tekli `crate`) | Chunkların %70'inde **0** | Geniş slalom, tek şeritli kasa, öğretici kaçınma |
| **Mid** (`Red Canyon`) | `2–3` | **`6 – 8` engel** (`crate` + `wall_low` + `cone`) | Chunkların %75'inde **0** | İkili şerit kapatma kapıları, merdiven slalom (Sol→Orta→Sağ) |
| **Hard** (`Alpine Peaks`+) | `3–4` | **`8 – 11` engel** (`wall_low` + ikili `crate` geçitleri) | Chunkların %80'inde **0** | Yüksek hızlı refleks koridoru, `Near Miss` fırsatları, riskli yakıt şeridi |

**Adil Tasarım Garantisi:**
1. **Asla Duvar Örme:** Aynı Z satırında en fazla **2 şerit** kapatılabilir; en az 1 şerit (`≥ 3.2 m`) daima açıktır.
2. **İmkansız S-Dönüşü Yok:** Ardışık iki `25 m` satırda açık şerit en soldan en sağa aniden atlamaz (yüksek hızda adil tepki süresi).
3. **Aynı Chunk Yasağı:** Aynı `chunkId` arka arkaya 2 kez, aynı zorluk şablonu 3 kez gelemez.

### 6.3 Dünya Nesneleri (9 Çekirdek Obje + Stunt Kuralları)

| ID | Kategori | Temel Etki | Stunt / Araç Etkileşimi |
|---|---|---|---|
| `cone` | Engel (Hafif) | Hız `−%10`, havaya savrulur | Combo'yu bozmaz; `School Bus` hız kaybı `%0` |
| `crate` | Engel (Orta) | Hız `−%25`, kıymıklara ayrılır | Aktif combo'yu sıfırlar; `< 1.1 m` geçiş = Near Miss |
| `wall_low` | Engel (Ağır) | Hız `−%40`, sabit kalır (havaya uçmaz!) | Güçlü sarsıntı + combo sıfırlanır; `< 1.1 m` geçiş = Near Miss |
| `ramp_small` | Rampa | Çıkış `15°` (min. 300 m aralıkla) | Air Time combo başlatır |
| `ramp_big` | Rampa | Çıkış `30°`, hız `×1.10`, `0.22s` `0.65×` slow-mo (min. 600 m aralıkla) | Yüksek Air Time + `Big Jump` fırsatı |
| `boost_pad` | Booster | `1.5 sn` `vMax ×1.35`, yakıt yemez (min. 450 m aralıkla) | Boost Chain combo + `Rally Hatch` +%25 süre |
| `launch_station` | Fırlatıcı | Anlık fırlatma (`3-2-1` yok): `25°`, `2.0 sn` `×1.80` (min. 1.200 m aralıkla) | `0.15 sn` kamera zoom + patlama + Boost Chain |
| `fuel_can` | Pickup | `+1.5 sn` yakıt (`_maxFuel` sınırlı, min. 400 m); `RollOut`'ta Clutch Save | `Fire Truck` +%40 yakıt |
| `coin` | Pickup | `+1` temel coin (gelir & araç çarpanlı) | Pentatonik yükselen pitch; `Ice Cream Van` 3.5m mıknatıs |

---

## 7. Ekonomi, Matematiksel Denge ve Monetizasyon

### 7.1 Çekirdek Formüller

```text
vMax_eff      = baseMaxSpeed(30) × car.speedMult × (1 + 0.07 × speedLvl)
fuel_eff      = (baseFuel(6.0) + car.fuelBonus) + (0.65 × fuelLvl)
airGravMult   = max(0.35, 1.0 - (0.04 × wingsLvl) - car.airGravityBonus)
bounceCoeff   = min(0.85, (0.05 × bigTiresLvl) + car.bounceBonus)
landingLoss   = max(0.05, 0.25 × (1 - 0.04 × bigTiresLvl) × car.landingLossMult)
obstacleLoss  = obj.speedLossPct × car.obstacleLossMult

distanceCoins = floor(distance × 0.20 × (1 + 0.10 × incomeLvl) × (1 + car.coinBonus) × overdriveCoinMult × launchCoinMult)
pickupCoins   = floor(pickedCoins × (1 + 0.10 × incomeLvl) × (1 + car.coinBonus) × launchCoinMult)
stuntCoins    = floor(rawStuntPoints × comboMult × (1 + 0.10 × incomeLvl) × launchCoinMult)
totalRunCoins = distanceCoins + pickupCoins + stuntCoins + milestoneRewards   // Milestone ödülleri launchCoinMult ile çarpılmaz!
```

### 7.2 Kilometre Taşları (9 Aşama — Tek Ödül Kaynağı)

| Mesafe | Ödül (Coin) | İlerleyiş Bağlamı |
|---|---|---|
| `250 m` | `50` | İlk tur tatmini |
| `500 m` | `100` | İlk yükseltme dalgası / `Dune Buggy` desteği |
| `1.000 m` | `250` | İlk 1 km başarısı |
| `1.600 m` | `450` | `Red Canyon` derinlik ödülü |
| `2.500 m` | `800` | `Alpine Peaks` öncesi sıçrama |
| `3.500 m` | `1.400` | `Alpine Peaks` ustalık |
| `5.000 m` | `2.500` | **Overdrive Döngüsü** açılış ödülü |
| `7.500 m` | `4.500` | Endgame `Monster Van` / `Cyber Wedge` köprüsü |
| `10.000 m` | `8.000` | Büyük final başarısı (`Jet Racer` ustalık tacı) |

### 7.3 Simülasyonla Doğrulanmış İlerleyiş Eğrisi (Yeni Engel Yoğunluğu + Mesafe Kilitleriyle)

| Tur # | Açılan / Aktif Araç | Kilit / Fiyat | Ortalama Mesafe | Önemli Olay |
|---|---|---|---|---|
| `1` | `Starter Truck` | `0 m / 0 c` | `~270 m` | İlk tur sonunda 1–2 pasif yükseltme |
| `7` | **`Dune Buggy`** | `250 m / 450 c` | `~350 m` | İlk 5 dk içinde 2. araç açılır |
| `19` | **`Muscle Car`** | `650 m / 1.200 c` | `~725 m` | Hız patlaması, `Red Canyon` hazırlığı |
| `34` | **`School Bus`** | `1.200 m / 2.600 c` | `~1.270 m` | **`Red Canyon`** açılışı; artan engelleri ezip geçer! |
| `45` | **`Ice Cream Van`** | `1.700 m / 4.800 c` | `~1.850 m` | Coin mıknatısı ile hızlı ekonomi büyümesi |
| `54` | **`Rally Hatch`** | `2.400 m / 8.500 c` | `~2.500 m` | **`Alpine Peaks`** girişi |
| `69` | **`Fire Truck`** | `3.200 m / 14.500 c` | `~4.050 m` | Uzun buzlu pist & yüksek yakıt dayanıklılığı |
| `82` | **`Military Jeep`** | `4.200 m / 23.000 c` | `~5.630 m` | **`Tropical Pier` / Overdrive** yoğun engel zırhı |
| `90` | **`Monster Van`** | `5.200 m / 36.000 c` | `~6.590 m` | Stunt / rampa sıçramaları |
| `97` | **`Cyber Wedge`** | `6.500 m / 58.000 c` | `~7.240 m` | **`Lava Ridge`**; pasif & ekipmanlar maksa yaklaşır |
| `105` | **`Jet Racer`** | `8.000 m / 95.000 c` | `~8.330 → 10.000 m+` | **`Neon Skyway`** ve 10.000 m ustalık kilometre taşı! |

> **Önemli Kontrol:** Artırılan engeller sayesinde `School Bus` ve `Military Jeep` gibi zırhlı araçlar artık gerçek stratejik değere sahip; en yüksek seviyede bile bir tur süresi **`~65–70 sn`** bandında kalır.

### 7.4 Monetizasyon (Oyuncu Dostu — Sıfır Zorunlu Reklam)

| Nokta | Tür | Kural & Sınır |
|---|---|---|
| **Extra Fuel (Sürüş İçi)** | Ödüllü Reklam | Yakıt `< %25` veya `RollOut` (hız `> 5 m/s`). `+5.0 sn` → 2. kullanımda `+3.5 sn`. `allowOverfill: true`. Tur başına maks `2`. |
| **Sonuç 2x Coin (YENİ)** | Ödüllü Reklam | Sonuç ekranında `totalRunCoins ≥ 100` ise tek seferlik `"2x COIN"` butonu çıkar (yalnızca mesafe + pickup + stunt coinlerini 2'ye katlar; Milestone ödüllerini 2'ye katlamaz!). |
| **Ücretsiz Günlük/Saatlik Destek** | — | MVP/v1.0 dışı (ileriki live-ops güncellemesine saklanır). |

---

## 8. Game Feel & Juice Master Kılavuzu (Toybox Stunt Arcade)

Oyunun "ucuz prototip" değil, **elinden bırakılamayan cilalı bir mobil arcade** gibi hissettirmesi için 6 temel hissiyat katmanı:

1. **Beklenti & Patlama (Anticipation → Release):**
   - Şarj `0.000` olduğunda araba `0.08 sn` arkaya çöker (pitch/squash), sonra kamera `0.12 sn` geride kalıp arabaya yetişir (**elastic kickback**).
2. **Hız Algısı (Speed Framing):**
   - Kamera FOV değeri hıza paralel `60° → 72°` arası kayar; Nitro/Launch Station'da `78°`'ye çıkar.
   - Hız `> 45 m/s` olduğunda kenar `VFX_SpeedLine` saydamlığı hıza oranlı açılır.
3. **Araca Göre Ağırlık & Süspansiyon Karakteri:**
   - Hafif araçlar (`Dune Buggy`, `Rally Hatch`): hızlı yatma (`12°`), çabuk toparlanma, keskin yön tepkisi.
   - Ağır araçlar (`School Bus`, `Fire Truck`, `Monster Van`): yavaş ama tok yatma (`7°`), derin iniş çökmesi (`squash 0.84`), kalın iniş tozu.
   - Aero araçlar (`Cyber Wedge`, `Jet Racer`): minimum yatma (`5°`), yere yapışık iz, mavi/turuncu egzoz art izi.
4. **Rampa & Hava Draması:**
   - `ramp_big` çıkışında `0.22 sn` `0.65×` slow-mo + kamera yükselip aşağı bakar (oyuncu zeminin altından kaydığını ve yüksekliği hisseder).
   - İnişte **hit-stop YOKTUR** (akışı bozar); yerine `0.15 sn` squash-stretch + biyom rengi toz bulutu + kısa kamera düşey yaylanması uygulanır.
5. **Ödül Ritmi & Pentatonik Merdiven:**
   - Ardışık coin toplamada ses pitch'i pentatonik skalada yükselir (her 8. coin'de ekstra parlak chime).
   - Sonuç ekranı sayaçları `1.2 sn`'de yükselir (ekrana dokununca anında tamamlanır); yeni rekor kırıldığında `VFX_Confetti` + altın starburst + `STG_NewBest`.
6. **Haptic (Titreşim) Haritası:**

| Olay | Haptic Tipi | Not |
|---|---|---|
| UI Buton / Satın alma | `Selection` / `Light` | Anlık dokunsal tık |
| Şarj yeşil bölgede tutma | `Light` (her `0.25 sn` nabız) | Göz kadranda olmasa bile hissedilir |
| Perfect Fırlatma / Yeni Rekor | `Success` | Çift belirgin darbe |
| `crate` / `wall_low` çarpma | `Medium` / `Heavy` | Çarpışma şiddetine göre |
| Nitro ateşleme / Launch Station | `Medium` | Patlama anında tek vuruş |
| Near Miss / Fuel Can / Clutch Save | `Light` | Kısa keskin onay |

---

## 9. Developer İçin Veri Yapıları (Full Game JSON Şeması)

Mevcut `ScriptableObjects/Configs/` yapısının genişletilmiş tam sürümüdür. Mevcut alan adları korunmuş, yeni tam oyun alanları eklenmiştir.

```json
{
  "platform": {
    "orientation": "portrait",
    "oneHanded": true,
    "nitroTriggers": ["button", "doubleTap", "swipeUp"]
  },
  "chargeGaugeV3": {
    "durationSeconds": 3.75,
    "targetGreenSeconds": 2.40,
    "decayWhenOutsideGreen": false,
    "needleRiseRate": 0.55,
    "needleFallRate": 0.80,
    "needlePivot": [0.5, 0.16],
    "segmentAnglesDeg": [22, 0, -22],
    "tiers": [
      { "id": "weak",    "segmentsFilled": 0, "minFill01": 0.000, "speedMult": 0.85, "coinMult": 1.00, "badgeText": "x1.0",  "colorHex": "#FFFFFF" },
      { "id": "good",    "segmentsFilled": 1, "minFill01": 0.333, "speedMult": 1.00, "coinMult": 1.25, "badgeText": "x1.25", "colorHex": "#39D353" },
      { "id": "great",   "segmentsFilled": 2, "minFill01": 0.666, "speedMult": 1.15, "coinMult": 1.50, "badgeText": "x1.5",  "colorHex": "#FFD600" },
      { "id": "perfect", "segmentsFilled": 3, "minFill01": 1.000, "speedMult": 1.30, "coinMult": 2.00, "badgeText": "x2.0!", "colorHex": "#FF8A1E" }
    ],
    "appliesCoinMultToMilestones": false
  },
  "vehicleProgression": {
    "upgradesAreGlobal": true,
    "unlockMode": "distanceThenCoin",
    "carTune": { "enabled": false, "maxLevel": 5, "statBonusPerLevel": 0.08, "perkBonusPerLevel": 0.10, "costMultOfPrice": 0.35, "costGrowth": 1.65 }
  },
  "vehicles": [
    { "id": "starter_truck",       "sortOrder": 0,  "prefabName": "PF_StarterTruck",       "tier": 0, "archetype": "balanced",     "unlockDistanceMeters": 0,    "unlockCost": 0,     "speedMult": 1.00, "fuelBonusSeconds": 0.0, "steerMult": 1.00, "airGravityBonus": 0.00, "bounceBonus": 0.00, "landingLossMult": 1.00, "obstacleLossMult": 1.00, "coinBonus": 0.00, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 9.0,  "landingSquash": 0.90 }, "perk": { "id": "none",              "paramA": 0.0,  "paramB": 0.0  } },
    { "id": "car_01_dune_buggy",   "sortOrder": 1,  "prefabName": "PF_Car_01_DuneBuggy",   "tier": 1, "archetype": "glider",       "unlockDistanceMeters": 250,  "unlockCost": 450,   "speedMult": 1.07, "fuelBonusSeconds": 0.5, "steerMult": 1.20, "airGravityBonus": 0.15, "bounceBonus": 0.05, "landingLossMult": 0.95, "obstacleLossMult": 1.00, "coinBonus": 0.00, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 12.0, "landingSquash": 0.92 }, "perk": { "id": "featherframe",      "paramA": 0.15, "paramB": 0.20 } },
    { "id": "car_02_muscle_car",   "sortOrder": 2,  "prefabName": "PF_Car_02_MuscleCar",   "tier": 1, "archetype": "drag",         "unlockDistanceMeters": 650,  "unlockCost": 1200,  "speedMult": 1.16, "fuelBonusSeconds": 0.5, "steerMult": 1.00, "airGravityBonus": 0.00, "bounceBonus": 0.00, "landingLossMult": 1.00, "obstacleLossMult": 1.00, "coinBonus": 0.05, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 7.5,  "landingSquash": 0.93 }, "perk": { "id": "supercharger",      "paramA": 0.15, "paramB": 0.0  } },
    { "id": "car_03_school_bus",   "sortOrder": 3,  "prefabName": "PF_Car_03_SchoolBus",   "tier": 2, "archetype": "juggernaut",   "unlockDistanceMeters": 1200, "unlockCost": 2600,  "speedMult": 1.16, "fuelBonusSeconds": 1.5, "steerMult": 0.85, "airGravityBonus": 0.00, "bounceBonus": 0.05, "landingLossMult": 0.90, "obstacleLossMult": 0.50, "coinBonus": 0.05, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 7.0,  "landingSquash": 0.85 }, "perk": { "id": "heavy_bumper",      "paramA": 0.50, "paramB": 1.0  } },
    { "id": "car_04_ice_cream_van","sortOrder": 4,  "prefabName": "PF_Car_04_IceCreamVan", "tier": 2, "archetype": "farmer",       "unlockDistanceMeters": 1700, "unlockCost": 4800,  "speedMult": 1.22, "fuelBonusSeconds": 1.5, "steerMult": 0.95, "airGravityBonus": 0.00, "bounceBonus": 0.05, "landingLossMult": 0.95, "obstacleLossMult": 0.90, "coinBonus": 0.35, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 10.5, "landingSquash": 0.87 }, "perk": { "id": "sweet_magnet",      "paramA": 3.5,  "paramB": 0.35 } },
    { "id": "car_05_rally_hatch",  "sortOrder": 5,  "prefabName": "PF_Car_05_RallyHatch",  "tier": 2, "archetype": "boost_master", "unlockDistanceMeters": 2400, "unlockCost": 8500,  "speedMult": 1.32, "fuelBonusSeconds": 2.0, "steerMult": 1.18, "airGravityBonus": 0.05, "bounceBonus": 0.10, "landingLossMult": 0.90, "obstacleLossMult": 0.85, "coinBonus": 0.10, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 11.0, "landingSquash": 0.91 }, "perk": { "id": "turbo_grip",        "paramA": 0.25, "paramB": 1.0  } },
    { "id": "car_06_fire_truck",   "sortOrder": 6,  "prefabName": "PF_Car_06_FireTruck",   "tier": 3, "archetype": "tanker",       "unlockDistanceMeters": 3200, "unlockCost": 14500, "speedMult": 1.38, "fuelBonusSeconds": 3.0, "steerMult": 0.88, "airGravityBonus": 0.00, "bounceBonus": 0.10, "landingLossMult": 0.85, "obstacleLossMult": 0.65, "coinBonus": 0.10, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 6.5,  "landingSquash": 0.84 }, "perk": { "id": "mega_tank",         "paramA": 0.40, "paramB": 2.0  } },
    { "id": "car_08_military_jeep","sortOrder": 7,  "prefabName": "PF_Car_08_MilitaryJeep","tier": 3, "archetype": "armored",      "unlockDistanceMeters": 4200, "unlockCost": 23000, "speedMult": 1.45, "fuelBonusSeconds": 2.5, "steerMult": 1.02, "airGravityBonus": 0.05, "bounceBonus": 0.15, "landingLossMult": 0.70, "obstacleLossMult": 0.40, "coinBonus": 0.15, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 7.0,  "landingSquash": 0.88 }, "perk": { "id": "armored_chassis",   "paramA": 0.60, "paramB": 0.30 } },
    { "id": "car_09_monster_van",  "sortOrder": 8,  "prefabName": "PF_Car_09_MonsterVan",  "tier": 3, "archetype": "bouncer",      "unlockDistanceMeters": 5200, "unlockCost": 36000, "speedMult": 1.55, "fuelBonusSeconds": 3.0, "steerMult": 0.94, "airGravityBonus": 0.10, "bounceBonus": 0.25, "landingLossMult": 0.75, "obstacleLossMult": 0.60, "coinBonus": 0.20, "extraNitroCharges": 0, "feel": { "rollAngleDeg": 9.5,  "landingSquash": 0.80 }, "perk": { "id": "mega_bounce",       "paramA": 0.25, "paramB": 0.15 } },
    { "id": "car_07_cyber_wedge",  "sortOrder": 9,  "prefabName": "PF_Car_07_CyberWedge",  "tier": 4, "archetype": "aero_nitro",   "unlockDistanceMeters": 6500, "unlockCost": 58000, "speedMult": 1.70, "fuelBonusSeconds": 3.5, "steerMult": 1.15, "airGravityBonus": 0.12, "bounceBonus": 0.15, "landingLossMult": 0.85, "obstacleLossMult": 0.75, "coinBonus": 0.25, "extraNitroCharges": 1, "feel": { "rollAngleDeg": 5.5,  "landingSquash": 0.94 }, "perk": { "id": "flux_capacitor",    "paramA": 0.20, "paramB": 0.0  } },
    { "id": "car_10_jet_racer",    "sortOrder": 10, "prefabName": "PF_Car_10_JetRacer",    "tier": 4, "archetype": "apex_jet",     "unlockDistanceMeters": 8000, "unlockCost": 95000, "speedMult": 1.90, "fuelBonusSeconds": 4.0, "steerMult": 1.12, "airGravityBonus": 0.25, "bounceBonus": 0.20, "landingLossMult": 0.80, "obstacleLossMult": 0.70, "coinBonus": 0.35, "extraNitroCharges": 1, "feel": { "rollAngleDeg": 5.0,  "landingSquash": 0.94 }, "perk": { "id": "afterburner_wings", "paramA": 1.25, "paramB": 1.0  } }
  ],
  "chunkSpawnerRules": {
    "chunkLengthMeters": 100,
    "rowsPerChunk": 4,
    "lanesX": [-3.2, 0.0, 3.2],
    "maxBlockedLanesPerRow": 2,
    "chunkTypeWeights": { "obstacleOnly": 60, "stuntRamp": 25, "boostOrLaunch": 15 },
    "obstacleBudgetPerChunk": { "easy": [4, 5], "mid": [6, 8], "hard": [8, 11] },
    "globalMinDistanceCooldownMeters": {
      "ramp_small": 300,
      "ramp_big": 600,
      "boost_pad": 450,
      "launch_station": 1200,
      "fuel_can": 400
    }
  },
  "upgrades": [
    { "id": "fuel",      "category": "passive",   "perLevel": 0.65, "baseCost": 40,  "growth": 1.22, "maxLevel": 25 },
    { "id": "speed",     "category": "passive",   "perLevel": 0.07, "baseCost": 50,  "growth": 1.22, "maxLevel": 25 },
    { "id": "income",    "category": "passive",   "perLevel": 0.10, "baseCost": 60,  "growth": 1.22, "maxLevel": 25 },
    { "id": "launch",    "category": "passive",   "perLevel": 0.01, "baseCost": 70,  "growth": 1.22, "maxLevel": 15 },
    { "id": "wings",     "category": "equipment", "perLevel": 0.04, "baseCost": 150, "growth": 1.24, "maxLevel": 12, "visualTiers": [1, 6, 10] },
    { "id": "big_tires", "category": "equipment", "perLevel": 0.05, "secondaryPerLevel": 0.04, "baseCost": 120, "growth": 1.24, "maxLevel": 12, "visualTiers": [1, 6, 10] },
    { "id": "nitro",     "category": "equipment", "perLevel": 0.15, "baseValue": 1.5, "baseCost": 200, "growth": 1.25, "maxLevel": 12, "levelsPerExtraCharge": 3, "refillGracePeriodSeconds": 0.6, "visualTiers": [1, 5, 10] }
  ],
  "stuntCombo": {
    "decaySeconds": 3.5,
    "maxMultiplier": 2.5,
    "nearMissLateralThreshold": 1.1,
    "bigJumpAirSeconds": 2.0,
    "actions": {
      "airTimeHalfSec": { "baseCoins": 2,  "multGain": 0.10 },
      "bigJump":        { "baseCoins": 10, "multGain": 0.25 },
      "nearMiss":       { "baseCoins": 6,  "multGain": 0.20 },
      "boostChain":     { "baseCoins": 8,  "multGain": 0.20 },
      "perfectLanding": { "baseCoins": 5,  "multGain": 0.15 }
    }
  },
  "zones": [
    { "id": "meadow",    "displayName": "Sunny Valley",  "startM": 0,    "endM": 1200,  "status": "live",    "frictionMult": 1.00, "specialHazard": "none",        "firstEnterReward": 0, "weights": { "easy": 65, "mid": 35, "hard": 0  } },
    { "id": "desert",    "displayName": "Red Canyon",    "startM": 1200, "endM": 2400,  "status": "live",    "frictionMult": 1.15, "specialHazard": "none",        "firstEnterReward": 0, "weights": { "easy": 25, "mid": 55, "hard": 20 } },
    { "id": "snow",      "displayName": "Alpine Peaks",  "startM": 2400, "endM": 4200,  "status": "live",    "frictionMult": 0.55, "specialHazard": "ice_slide",   "firstEnterReward": 0, "weights": { "easy": 10, "mid": 45, "hard": 45 } },
    { "id": "coastal",   "displayName": "Tropical Pier", "startM": 4200, "endM": 6000,  "status": "planned", "frictionMult": 0.95, "specialHazard": "crosswind",   "firstEnterReward": 0, "weights": { "easy": 5,  "mid": 40, "hard": 55 } },
    { "id": "volcano",   "displayName": "Lava Ridge",    "startM": 6000, "endM": 8000,  "status": "planned", "frictionMult": 1.10, "specialHazard": "thermal_up",  "firstEnterReward": 0, "weights": { "easy": 0,  "mid": 35, "hard": 65 } },
    { "id": "neon_city", "displayName": "Neon Skyway",   "startM": 8000, "endM": 10500, "status": "planned", "frictionMult": 0.90, "specialHazard": "speed_lanes", "firstEnterReward": 0, "weights": { "easy": 0,  "mid": 25, "hard": 75 } }
  ],
  "overdrive": {
    "startsAfterLastLiveBiome": true,
    "loopLengthMeters": 2500,
    "coinBonusPerLoop": 0.20,
    "obstacleDensityPerLoop": 0.15,
    "maxObstacleDensityBonus": 0.45
  },
  "missions": {
    "activeSlots": 3,
    "types": ["use_ramps_single_run", "collect_coins_total", "perfect_launch_count", "near_miss_single_run", "air_time_total", "collect_fuel_total", "drive_unique_cars"]
  },
  "milestones": [
    { "distance": 250,   "coins": 50 },
    { "distance": 500,   "coins": 100 },
    { "distance": 1000,  "coins": 250 },
    { "distance": 1600,  "coins": 450 },
    { "distance": 2500,  "coins": 800 },
    { "distance": 3500,  "coins": 1400 },
    { "distance": 5000,  "coins": 2500 },
    { "distance": 7500,  "coins": 4500 },
    { "distance": 10000, "coins": 8000 }
  ],
  "monetization": {
    "extraFuelAd": { "extraFuelSeconds": 5.0, "decayPerUse": 0.7, "maxPerRun": 2, "allowOverfill": true, "showWhenFuelBelowPct": 25, "minSpeedToShow": 5 },
    "resultsDoubleCoinAd": { "enabled": true, "minEligibleCoins": 100, "appliesToMilestones": false }
  },
  "saveDataV2": [
    "saveVersion",
    "coins",
    "bestDistance",
    "selectedCarId",
    "ownedCarIds[]",
    "carTuneLevels{carId:1..5}",
    "upgradeLevels{id:lvl}",
    "milestonesClaimed[]",
    "activeMissions[{id,type,target,progress,reward}]",
    "completedMissionCount",
    "totalRuns",
    "tutorialDone",
    "soundEnabled",
    "hapticsEnabled"
  ]
}
```

---

## 10. Üretim Yol Haritası (Kapsam Disiplini)

### v1.0 İçinde (Şimdi Yapılacaklar)
1. **Araç Sistemi:** 11 mevcut prefab'ın (`PF_StarterTruck` + `PF_Car_01..10`) `VehicleCatalogSO` + Signature Perk + Garaj Vehicle Shop ekranına bağlanması.
2. **Denge Güncellemesi:** Pasif Lv.25 / Ekipman Lv.12 tavanları, 9 Kilometre Taşı, Overdrive Loop (`5.000 m+`), biyom isim hizalaması (`Sunny Valley` / `Red Canyon` / `Alpine Peaks`).
3. **Stunt Combo & Mini Görevler:** Sürüş içi `Near Miss / Air Time / Boost Chain` çarpanı (`Row_Bonus`) + 3 slotlu Mini Görev sistemi.
4. **Game Feel & Sonuç 2x Reklam:** Araca özel yatma/squash hissiyatı, ekipman görsel kademeleri, Haptic haritası, Sonuç 2x Coin ödüllü reklamı.

### v1.1+ (Bilinçli Olarak Sonraya Bırakılanlar)
- Araç boyama / skin kozmetikleri
- Günlük giriş takvimi (Daily Login Streak) ve Çark
- Prestige / Rebirth sistemi (10.000 m sonrası uzun ömür için)
- Asenkron Ghost / Liderlik Tablosu (oyuncu dostları / global sıralama)
- Yeni biyomlar (Volkanik Kanyon, Neon Şehir)

---

## 11. Playtest Doğrulama Hedefleri (v1.0 Çıkış Kriterleri)

| Metrik / Soru | Hedef Değer |
|---|---|
| İlk 5 dakikada (Tur 6–8) yeni araç (`Dune Buggy`) açılıyor mu? | **Evet** |
| Yeni araç alındığında oyuncu ilk 10 saniyede sürüş farkını (hız/ağırlık/perk) hissediyor mu? | **Evet** |
| En güçlü araçta (`Jet Racer`) tek tur süresi sıkıcı olmadan bitiyor mu? | **`60–75 sn`** |
| Stunt Combo HUD'ı göz yormadan risk-ödül kararı yarattı mı? | **Test edilecek** |
| Sonuç → Tekrar Fırlatma geçişi akıcı mı? | **`≤ 2 dokunuş`** |
