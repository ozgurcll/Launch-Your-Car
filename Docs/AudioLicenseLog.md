# Launch Your Car — Audio License Log

| Alan | Değer |
|---|---|
| Tarih | 2026-12-15 |
| Kapsam | `Assets/Audio/` altındaki 128 WAV dosyası (UI, Vehicle, World, Stingers, Ambience, Music) |
| Üretim Yöntemi | Orijinal prosedürel DSP sentezi (Python + NumPy, 44.1 kHz / 16-bit PCM WAV) |
| Lisans / Haklar | %100 proje-içi orijinal üretim — üçüncü parti telif hakkı, atıf zorunluluğu veya AI üretimi beyan gereksinimi **yoktur** |
| Mağaza Uyumluluğu | Apple App Store, Google Play ve Steam ticari dağıtım için serbesttir |

## Kategori Özeti

| Klasör | Dosya Sayısı | Kanal | Import Profili (`AudioBible.md` §6) |
|---|---|---|---|
| `Assets/Audio/UI/` | 27 | Mono | Kısa: `DecompressOnLoad` (ADPCM / tonal Vorbis 70, 22050 Hz); Orta: `CompressedInMemory` (Vorbis 60, 32000 Hz) |
| `Assets/Audio/SFX/Vehicle/` | 52 | Mono | Loop'lar: `CompressedInMemory` (ADPCM, 22050 Hz); Kısa/Orta: süreye göre ADPCM / Vorbis |
| `Assets/Audio/SFX/World/` | 24 | Mono | Tonal (`Coin`, `LaunchStation_Count`): Vorbis 70; Diğerleri: ADPCM / Vorbis 60 |
| `Assets/Audio/Stingers/` | 10 | Stereo | `CompressedInMemory`, Vorbis 75, Preserve Sample Rate (44100 Hz) |
| `Assets/Audio/Ambience/` | 4 | Mono | `CompressedInMemory`, Vorbis 45, 24000 Hz, `Preload=false`, `LoadInBackground=true` |
| `Assets/Audio/Music/` | 11 | Stereo | `Streaming`, Vorbis 55, Preserve Sample Rate (44100 Hz), `Preload=false`, `LoadInBackground=true` |

> Not: İleride herhangi bir ses dosyası harici bir kütüphaneden (CC0/ticari) veya AI aracıyla (örn. Unity MCP `fal.ai`) değiştirildiğinde, ilgili dosyanın kaynak ve lisans bilgisi bu belgeye eklenmelidir.
