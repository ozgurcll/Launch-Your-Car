# Launch Your Car — MVP Feature Spec v0.2

Mobil (Dikey / Portrait) · Low-poly (Roblox tarzı) · 3D arkadan takip kamerası · Tek el / tek parmak kontrol
Referans: `Assets/Concepts/` (concept_mechanic = şarj barı, concept1-3 = HUD/engeller/bölgeler)

> Tasarım ilkesi: "Ne olmalı" tanımlanır, "nasıl kodlanır" değil. Tüm sayılar **başlangıç değeridir**, ScriptableObject/JSON'dan okunmalı, koda gömülmemeli.

---

## 1. Core Loop

```
GARAJ  →  ŞARJ (3.75 sn)  →  SÜRÜŞ (benzin bitene kadar)  →  ROLL-OUT (süzülüp durma)  →  SONUÇ  →  GELİŞTİR  →  GARAJ
```

| Faz | Süre (hedef) | Oyuncu ne yapar |
|---|---|---|
| Şarj | 3.75 sn | Arabaya basılı tutup yeşil bölgede kalmaya çalışır |
| Sürüş | 10–40 sn | Sağa/sola kaydırarak yönlendirir, nitro butonuna basar |
| Roll-out | 2–6 sn | Seyirci; benzin bitti, araba yavaşlıyor |
| Sonuç | 5–10 sn | Skoru görür, "Yükselt" veya "Tekrar" der |

**Toplam tur:** 25–60 sn. Garajdan yeniden fırlatmaya **≤ 2 dokunuş** olmalı (en kritik retention kuralı).

**Kazanma/Kaybetme:** Kaybetme yok. Her tur ödül verir. İlerleme göstergesi: *en iyi mesafe (Best)*, *bölge açılışı*, *kilometre taşı ödülleri*.

- **Tur bitiş koşulu:** `fuel == 0` **ve** `speed < 2 m/s` (1 sn boyunca) **veya** oyuncu "END RUN HERE" der.
- **Roll-Out'tan kurtarma (Clutch Save):** `RollOut` fazındayken (araba henüz tam durmamışken) `fuel_can` alınırsa veya ödüllü reklam (`Extra Fuel`) tamamlanırsa motor yeniden ateşlenir ve oyun `Driving` fazına geri döner.

**Zorluk eğrisi:** Zorluğu yükselten şey düşman değil, *mesafe*. Uzaklaştıkça engel yoğunluğu ve bölge etkileri artar. Oyuncunun gücü geliştirmeyle artar; tur başına mesafe yaklaşık 3 kat uzar (aşağıda tablo).

---

## 2. Mekanik Akışları

### 2.1 Şarj (concept_mechanic.png)

**Ekranda kritik bilgi:** geri sayım (03.750), kadran (needle + yeşil bölge), "Keep the gauge in the green zone" ipucu (yalnızca ilk 3 tur).

| Oyuncu aksiyonu | Sistem tepkisi | Geri bildirim |
|---|---|---|
| Arabaya dokun ve basılı tut | Geri sayım başlar. İbre yükselir (`+0.55/sn`) | Motor devri yükselir (pitch ↑), egzozdan duman, araba titrer |
| Parmağı kaldır | İbre düşer (`−0.80/sn`). Geri sayım **durmaz** | Devir düşer, duman azalır |
| İbre yeşil bölgede | `greenTime` birikir | Kadran parlar, hafif titreşim (haptic), tekerlekler dönüp yakar |
| İbre yeşilin üstünde (kırmızı) | `greenTime` birikmez | Kadran kırmızı, rev-limiter patlaması sesi |
| Süre 0 | Fırlatma kalitesi hesaplanır, araba fırlar | Tier yazısı (PERFECT!), kamera geri çekilir (FOV +8), hız çizgileri |

**Fırlatma kalitesi:** `q = greenTime / chargeTime`

| Tier | q aralığı | `launchMult` |
|---|---|---|
| Weak | < 0.25 | 0.85 |
| Good | 0.25–0.60 | 1.00 |
| Great | 0.60–0.90 | 1.15 |
| Perfect | ≥ 0.90 | 1.30 |

Yeşil bölge: ibre `[0.55, 0.75]` (genişlik `0.20 + 0.01 × launchLvl`, maks 0.35).
Oyuncu hiç dokunmazsa timer başlamaz; araba rampada bekler (otomatik başlatma yok).

### 2.2 Sürüş ve Kontrol

- **Ekran yönü ve ergonomi:** **Dikey (Portrait)** sabitlenir; tüm sürüş ve menü etkileşimleri tek başparmakla rahatça yapılabilmelidir.
- **Yönlendirme:** Yatay kaydırma = hedef yanal konum/yön. Parmak bırakılınca araba düz gider (auto-straighten). Gaz/fren girdisi yoktur.
- **Nitro tetikleme (tek el):** Ekrandaki Nitro butonuna basarak **veya** tek başparmak akışını bozmamak için **çift dokunuş / yukarı kaydırma** ile tetiklenir.
- **Hız modeli (oyuncunun hissedeceği):** araba `vMax`'a hızlanır, benzin varken sabit tutar. Benzin bitince motor kesilir ve sürtünmeyle yavaşlar.
- **Havada:** yanal kontrol %50 zayıflar. Kanat varsa otomatik süzülür.
- **İniş:** Araba her zaman tekerleklerinin üstüne oturur (devrilme yok). Sert/dik iniş hız kaybettirir, büyük lastik bunu azaltır ve zıplatır.
- **Çarpışma:** Ölüm yok. Engel hız keser, benzin alınmaz.

**Ekranda kritik bilgi (sürüş):** mesafe (m), benzin göstergesi, nitro butonu + şarj sayısı, "END RUN HERE" butonu, bölge adı (geçişte 2 sn), mesafe tabelaları (her 100 m 3D dünyada).

| Oyuncu aksiyonu | Sistem tepkisi | Geri bildirim |
|---|---|---|
| Sağa/sola kaydır | Araba yanal hareket eder | Gövde yatar, lastik izi/toz |
| Nitro'ya bas (veya çift dokun / yukarı kaydır) | `nitroDur` sn boyunca `vMax ×1.5`, ivme ×2 | Mavi/turuncu alev, FOV +10, ekran kenarı bulanıklık, sonic sesi |
| Rampadan çık | Havaya fırlar | Kısa slow-mo (0.2 sn %70), kamera yükselir |
| Havada yüksek hızda | Kanat otomatik açılır (kanat varsa) | Kanatlar açılma animasyonu, rüzgar sesi |
| İniş | Hız kaybı + olası sekme | Toz, çarpma sesi, ufak kamera sarsıntısı, hit-stop yok (akışı bozmasın) |
| Benzin 0 | Motor kesilir | Motor sönme sesi, benzin ikonu kırmızı yanıp söner, duman |
| Durma | Tur biter | "Kısa sessizlik", sonuç paneli kayarak girer |

### 2.3 Sonuç Paneli

Kritik bilgi: **Mesafe**, **Best (yeni rekor ise vurgu)**, **Kazanılan para (kalem kalem: mesafe + toplanan + bonus)**, **tek büyük "Yükselt" önerisi** (en ucuz yükseltme), "Tekrar fırlat" butonu.
Geri bildirim: sayaç yukarı sayar (pitch yükselen tık sesi), yeni rekorda konfeti.

---

## 3. Dünya Nesneleri (MVP)

| ID | Tür | Etki | Geri bildirim |
|---|---|---|---|
| `cone` | Engel (hafif) | Hız −%10, objeyi savurur | Devrilme animasyonu, tok ses |
| `crate` | Engel (orta) | Hız −%25 | Kırılma partikülü |
| `wall_low` | Engel (ağır) | Hız −%40 | Güçlü sarsıntı |
| `ramp_small` | Rampa | Çıkış açısı 15° | Yukarı fırlayış |
| `ramp_big` | Rampa | Çıkış açısı 30° + hız ×1.1 | Slow-mo |
| `boost_pad` | Booster | 1.5 sn `vMax ×1.35` (benzin harcamaz) | Ok animasyonlu pad, whoosh |
| `launch_station` | Fırlatma istasyonu | Anlık fırlatma (3-2-1 yok): hız ×1.8 hedefine 2 sn, yukarı 25° fırlatır | Kısa (0.15 sn) kamera zoom + güçlü sarsıntı, patlama sesi |
| `fuel_can` | Toplanabilir | +1.5 sn benzin (`_maxFuel` ile sınırlı); `RollOut`'ta alınırsa motoru yeniden başlatır | Parlama + "ding"; Roll-Out kurtarmada motor ateşleme sesi + "+1.5s" |
| `coin` | Toplanabilir | +1 coin (× gelir çarpanı) | Dönen sikke, artan pitch zinciri |

**Yerleşim kuralı (chunk bazlı):** Dünya 100 m'lik parçalardan (chunk) oluşur. Her chunk'ın zorluk puanı vardır; oyun mesafeye göre chunk havuzundan seçer. Aynı tipte 3'ten fazla ardışık chunk gelmez.

**Bölgeler (MVP: 3):**

| Bölge | Mesafe | Zemin sürtünmesi (roll-out) | Özel |
|---|---|---|---|
| Sunny Meadow | 0–1000 | ×1.0 | Öğretici bölge, az engel |
| Sunny Desert | 1000–2200 | ×1.2 (kum, daha çabuk durur) | Daha çok rampa |
| Snowy Peaks | 2200–4000 | ×0.5 (buz, uzun kayar) | Daha çok booster, daha fazla engel |
| (sonsuz) | 4000+ | Son bölge tekrar eder | Engel yoğunluğu artmaya devam eder |

Bölge geçişinde atmosfer/banner bildirimi gösterilir; mesafeye bağlı tüm tek seferlik para ödülleri çakışmayı önlemek için yalnızca **Kilometre Taşları (§5)** üzerinden verilir (`firstEnterReward = 0`).

---

## 4. Geliştirmeler

### 4.1 Pasif (ana ekonomi)

| ID | Etki / seviye | Maks | Baz maliyet |
|---|---|---|---|
| `fuel` | +0.8 sn benzin | 20 | 40 |
| `speed` | `vMax` +%8 (baz 30 m/s) | 20 | 50 |
| `income` | Coin kazancı +%10 | 20 | 60 |
| `launch` | Yeşil bölge genişliği +0.01 | 15 | 70 |

### 4.2 Ekipman (araç parçaları, her slot ayrı, seviyeli)

| ID | Etki / seviye | Maks | Baz maliyet | Görsel |
|---|---|---|---|---|
| `wings` | Havada yerçekimi ×(1 − 0.04·lvl), maks −%40 süzülme | 10 | 150 | Arabaya takılan kanatlar |
| `big_tires` | Sekme katsayısı +0.05/lvl, iniş hız kaybı −%4/lvl | 10 | 120 | Lastik boyutu büyür |
| `nitro` | Lv.0 = kilitli (0 şarj). Lv.1+ şarj: `1 + floor((lvl - 1)/3)`, süre: `1.5 + 0.15·lvl` sn | 10 | 200 | Egzoz tüpü |

**Nitro yenileme (Nitro Refill — MVP kuralı):**
- Her tur başında (yalnızca `nitroLvl >= 1` ise) dolu başlar; Lv.0'da Nitro butonu gizli/kilitlidir.
- Tur içinde şarj 0 olduğunda ve aktif nitro bittiğinde **aynı buton slotu** "REFILL [fiyat]" durumuna geçer (ayrı ikinci buton açılmaz).
- **Tek dokunuşla (onaysız)** mevcut cüzdandan coin düşerek 1 tam dolum verir (maliyet: 14 başlangıç, her kullanımda ×1.5).
- Yanlışlıkla basmayı önlemek için son nitro bitiminden sonra **0.6 sn giriş kilidi (grace period)** uygulanır; bakiye yetersizse buton pasif görünür.

### 4.3 Maliyet formülü

```
cost(lvl) = round(baseCost × 1.22 ^ lvl)        // lvl 0'dan başlar
```

---

### 4.4 Ödüllü Reklam: "AUTO / Extra Fuel" butonu (concept: sağ alt sarı buton)

**Akış:** Sürüş sırasında benzin bitmeye yaklaşınca buton belirir → oyuncu basar → reklam izler → araba `+extraFuelSeconds` ek benzinle devam eder.

| Oyuncu aksiyonu | Sistem tepkisi | Geri bildirim |
|---|---|---|
| Butona basar | Oyun duraklar, ödüllü reklam açılır | Kısa geçiş, ses kısılır |
| Reklam tamamlanır | `+5 sn` benzin, motor yeniden çalışır | Motor ateşleme sesi, roket alevi, "+5s" yazısı |
| Reklam yüklenmez/iptal | Ödül yok, tur kaldığı yerden devam | "Reklam yok" mesajı |

**Kurallar:**
- Yalnızca `fuel < %25` iken (ya da `RollOut` fazında hız hâlâ > 5 m/s iken) görünür.
- **Overfill kuralı:** Reklamla kazanılan yakıt mevcut yakıta doğrudan eklenir ve `_maxFuel` üstüne taşabilir (kırpılmaz). Bar `fuel >= _maxFuel` iken %100 dolu görünür; `RollOut` fazındaysa motor yeniden çalışır ve `Driving` fazına dönülür.
- Tur başına en fazla **2 kez** (`maxAdRevivesPerRun`). Her kullanımda ek süre %30 azalır (5 → 3.5 sn).
- Buton asla zorunlu değil. Reklam hiçbir zaman otomatik açılmaz.
- Sonuç ekranında ikinci ödüllü reklam: "kazancı 2x yap" (isteğe bağlı, MVP+).
- Concept'teki sayaç (29) → bu üzerinde, benzin bitimine kalan mesafe ya da geri sayım olarak gösterilebilir. Netleşmedi, playtest'te karar verilir.

```json
"adRevive": {
  "extraFuelSeconds": 5.0,
  "decayPerUse": 0.7,
  "maxPerRun": 2,
  "allowOverfill": true,
  "showWhenFuelBelowPct": 25,
  "minSpeedToShow": 5
}
```

---

## 5. Ekonomi ve Denge

**Para formülü:**
```
coins = floor(distance × 0.2 × (1 + 0.10 × incomeLvl)) + pickedCoins
```

**Mesafe tahmini (basit simülasyonla, ramp/booster hariç; bunlar +%15–25 ekler):**
`vMax = 30 × (1 + 0.08·speedLvl)`, `F = 6 + 0.8·fuelLvl` sn, ivme 12 m/s², roll-out sürtünmesi 4 m/s².

| Tur # | Mesafe (m) | Tur geliri | Seviyeler (fuel/speed/income) |
|---|---|---|---|
| 1 | ~350 | ~70 | 1 / 0 / 0 |
| 5 | ~530 | ~115 | 4 / 2 / 1 |
| 10 | ~740 | ~205 | 6 / 5 / 4 |
| 20 | ~1380 | ~525 | 12 / 10 / 9 |
| 30 | ~2020 | ~930 | 16 / 14 / 14 |
| ~50 | ~2940 | ~1765 | 20 / 20 / 20 (pasifler maks) |

**Okuma:** İlk 10 tur hızlı tatmin (her 1–2 turda yükseltme). Pasifler ~50 turda biter. Ekipman (kanat/lastik/nitro) ve bölge açılışı bu noktadan sonra para yutağı olur. İleride "prestij" bu yüzden gerekecek (MVP dışı).

> [!NOTE]
> Bu rakamlar yalnızca bir simülasyon. Gerçek Unity fiziğinde ilk playtest sonrası kalibre edilmeli. Hedef sabit: **ilk tur ≈ 250–350 m, ilk yükseltme tur 1 sonunda alınabilir, tur süresi ≤ 45 sn**.

### Kilometre taşları (tek seferlik ödül — tek ödül kaynağı)

| Mesafe | Ödül |
|---|---|
| 250 m | 50 coin |
| 500 m | 100 coin |
| 1000 m | 250 coin (Desert bölgesi girişiyle tek ödül; ekstra bölge ödülü yok) |
| 2500 m | 600 coin |
| 5000 m | 1500 coin |

---

## 6. Game Feel Öncelikleri (MVP için)

1. **Şarj hissi:** devir sesi + ekran titremesi + kadran parlaması. Bu mekaniğin kalbi.
2. **Hız hissi:** FOV, hız çizgileri, kamera geri çekilmesi. Hız arttıkça kamera mesafesi artar.
3. **Fırlatma anı:** Kısa (0.1 sn) kamera "geri çekilme" sonra ileri patlama.
4. **Rampa havası:** Slow-mo + kamera yükselmesi.
5. **Para toplama:** Zincir pitch (art arda sikke = nota yükselir).
6. **Sonuç ekranı:** Sayaç animasyonu ve rekor kutlaması.

**Sınır:** Her efekt "ucuz" olmalı (mobil): partikül sayısı sınırlı, post-process yalnızca FOV/hız çizgisi.

---

## 7. Veri Yapıları (JSON taslağı)

```json
{
  "platform": {
    "orientation": "portrait",
    "oneHanded": true,
    "nitroTriggers": ["button", "doubleTap", "swipeUp"]
  },
  "car": {
    "id": "starter_truck",
    "baseMaxSpeed": 30,
    "baseFuelSeconds": 6.0,
    "acceleration": 12,
    "coastDecel": 4,
    "steerSensitivity": 1.0,
    "airSteerMult": 0.5
  },
  "charge": {
    "duration": 3.75,
    "needleRiseRate": 0.55,
    "needleFallRate": 0.80,
    "greenZone": { "min": 0.55, "baseWidth": 0.20, "widthPerLaunchLvl": 0.01 },
    "tiers": [
      { "id": "weak",    "minQ": 0.00, "mult": 0.85 },
      { "id": "good",    "minQ": 0.25, "mult": 1.00 },
      { "id": "great",   "minQ": 0.60, "mult": 1.15 },
      { "id": "perfect", "minQ": 0.90, "mult": 1.30 }
    ]
  },
  "upgrades": [
    { "id": "fuel",   "type": "passive",   "stat": "fuelSeconds", "perLevel": 0.8,  "mode": "add",     "baseCost": 40,  "growth": 1.22, "maxLevel": 20 },
    { "id": "speed",  "type": "passive",   "stat": "maxSpeed",    "perLevel": 0.08, "mode": "mulAdd",  "baseCost": 50,  "growth": 1.22, "maxLevel": 20 },
    { "id": "income", "type": "passive",   "stat": "coinMult",    "perLevel": 0.10, "mode": "mulAdd",  "baseCost": 60,  "growth": 1.22, "maxLevel": 20 },
    { "id": "launch", "type": "passive",   "stat": "greenWidth",  "perLevel": 0.01, "mode": "add",     "baseCost": 70,  "growth": 1.22, "maxLevel": 15 },
    { "id": "wings",  "type": "equipment", "stat": "airGravityReduction", "perLevel": 0.04, "mode": "add", "baseCost": 150, "growth": 1.22, "maxLevel": 10 },
    { "id": "big_tires", "type": "equipment", "stat": "bounce", "perLevel": 0.05, "mode": "add", "baseCost": 120, "growth": 1.22, "maxLevel": 10 },
    { "id": "nitro",  "type": "equipment", "stat": "nitro", "baseCost": 200, "growth": 1.22, "maxLevel": 10,
      "unlockAtLevel": 1, "chargesFormula": "lvl == 0 ? 0 : 1 + floor((lvl - 1)/3)", "durationBase": 1.5, "durationPerLevel": 0.15,
      "refillGracePeriodSeconds": 0.6 }
  ],
  "worldObjects": [
    { "id": "cone",  "category": "obstacle", "speedLossPct": 10 },
    { "id": "crate", "category": "obstacle", "speedLossPct": 25 },
    { "id": "wall_low", "category": "obstacle", "speedLossPct": 40 },
    { "id": "ramp_small", "category": "ramp", "launchAngle": 15 },
    { "id": "ramp_big",   "category": "ramp", "launchAngle": 30, "speedMult": 1.1 },
    { "id": "boost_pad",  "category": "booster", "speedMult": 1.35, "duration": 1.5, "consumesFuel": false },
    { "id": "launch_station", "category": "launcher", "speedMult": 1.8, "duration": 2.0, "launchAngle": 25, "hasCountdown": false },
    { "id": "fuel_can", "category": "pickup", "fuelSeconds": 1.5, "allowOverfill": false, "resumesFromRollOut": true },
    { "id": "coin",     "category": "pickup", "coins": 1 }
  ],
  "zones": [
    { "id": "meadow", "name": "Sunny Meadow", "startM": 0,    "frictionMult": 1.0, "chunkWeights": { "easy": 70, "mid": 30, "hard": 0 },  "firstEnterReward": 0 },
    { "id": "desert", "name": "Sunny Desert", "startM": 1000, "frictionMult": 1.2, "chunkWeights": { "easy": 30, "mid": 60, "hard": 10 }, "firstEnterReward": 0 },
    { "id": "snow",   "name": "Snowy Peaks",  "startM": 2200, "frictionMult": 0.5, "chunkWeights": { "easy": 10, "mid": 50, "hard": 40 }, "firstEnterReward": 0 }
  ],
  "chunk": {
    "lengthM": 100,
    "fields": ["id", "difficulty", "zoneTags", "objects[] (id, localX, localZ)"],
    "noSameTypeMoreThan": 3
  },
  "milestones": [
    { "distance": 250,  "coins": 50 },
    { "distance": 500,  "coins": 100 },
    { "distance": 1000, "coins": 250 },
    { "distance": 2500, "coins": 600 },
    { "distance": 5000, "coins": 1500 }
  ],
  "economy": {
    "coinsPerMeter": 0.2,
    "nitroRefillBaseCost": 14,
    "nitroRefillGrowth": 1.5
  },
  "saveData": ["coins", "bestDistance", "upgradeLevels{id:lvl}", "zonesUnlocked[]", "milestonesClaimed[]", "tutorialDone"]
}
```

---

## 8. MVP Kapsamı

**İçinde:** Dikey (Portrait) tek el kontrol, 1 araba, tek harita (chunk tabanlı, 3 bölge), şarj mekaniği, kaydırma kontrolü, nitro, ödüllü reklam ile ek benzin (Extra Fuel), 4 pasif + 3 ekipman, 9 dünya objesi, sonuç paneli, kilometre taşları, local kayıt.

**Dışında (bilerek):** Çoklu oyunculu/sıralama (concept'teki liderlik çubuğu), çoklu araba, kozmetik, IAP ve zorunlu/geçiş reklamları, günlük ödül, prestij, devrilme/hasar sistemi.

**İlk playtest soruları:**
1. İlk 3 turda oyuncu şarj mekaniğini ipucu olmadan anladı mı?
2. İlk turdan ikinci tura geçiş ≤ 10 sn mi?
3. 10. turda hâlâ yeni bir hedef/bölge görüyor mu?
