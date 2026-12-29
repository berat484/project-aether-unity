# Project Aether — Oyun Tasarım Dokümanı (GDD) & Unity Cross-Platform Mimarisi

> **Hedef Platformlar:** Android, iOS ve Windows (Tek Unity URP Kod Tabanı)  
> **Ekip Modeli:** Solo Geliştirici (1 Kişi)  
> **İş Modeli:** Ücretsiz (F2P) + Kozmetik & Şeffaf Pity'li Gacha  
> **Ağ Modeli:** Tek Oyunculu + Online Sunucu-Taraflı Ekonomi (Faz 2'de İsteğe Bağlı Co-op)  
> **Sürüm:** v1.0 (`[PLACEHOLDER]` etiketli sayısal değerler ilk playtest sonrası ayarlanacak başlangıç hipotezleridir.)

---

## 1. Stratejik Karar: Tek Oyunculu mu, Çok Oyunculu mu?

Tek kişilik bir ekip + F2P Kozmetik/Gacha modeli için **en doğru mimari hibrit "Tek Oyunculu Oynanış + Online Hesap/Ekonomi"** yaklaşımıdır:

| Boyut | Karar | Gerekçe |
| :--- | :--- | :--- |
| **Faz 1 Oynanış** | **Tek Oyunculu (Single-Player)** | Gerçek zamanlı aksiyon RPG'de (kombo, dash, tırmanma, element auraları, boss hitbox'ları) 150–200ms ping altında *client prediction + lag compensation* yazmak solo geliştirme süresini **3–4 kat** uzatır. Genshin Impact'in kendisi bile zamanın ~%95'inde tek oyunculu oynanır. |
| **Hesap, Kayıt & Ekonomi** | **Online & Sunucu-Taraflı (Server-Authoritative)** | Gacha ve kozmetik mağazası olan bir oyunda para birimi, envanter ve çekiliş RNG'si **asla** istemci cihazda hesaplanamaz (APK/bellek müdahalesiyle kırılır). **Unity Gaming Services (UGS): Authentication + Economy + Cloud Code + Cloud Save** tek kişi tarafından yönetilebilir, sunucu bakımı gerektirmez ve cross-save (Mobil ↔ Windows) sağlar. |
| **Faz 2 (Oyun Tuttuktan Sonra)** | **İsteğe Bağlı 2–4 Kişilik Co-op** | Çekirdek kod *ScriptableObject + soyutlanmış girdi* ile kurulduğu için, oyun topluluk oluşturduğunda **Unity Netcode for GameObjects (NGO) + UGS Relay/Lobby** ile zindan/boss Co-op modu temiz biçimde eklenebilir. |

---

## 2. Tasarım Sütunları (Design Pillars)

Verilecek her tasarım ve teknik karar şu 4 sütuna göre ölçülür:
1. **Dört Tuşta Sistemik Derinlik:** Mobilde 4 temel aksiyonla (Saldırı, Skill, Burst, Dash/Zıpla) rahatça oynanabilen; ancak **takım değişimi + element reaksiyonlarıyla** ustalaşma tavanı yüksek savaş.
2. **Görüş Hattı Odaklı Keşif:** Oyuncuyu görev oklarıyla değil, yüksek kuleler, renk kontrastı, tırmanma ve süzülme özgürlüğüyle dünyaya çeken açık keşif.
3. **Adil & Şeffaf F2P Ekonomi:** Hiç para harcamayan oyuncu tüm hikâye ve keşif içeriğini tamamlayabilir; gacha oranları ve pity sayaçları %100 görünürdür; güç yerine **karakter çeşitliliği + kozmetik** değer üretir.
4. **Tek Kaynak, İki Platform:** Aynı Unity URP projesi mobil başparmak ergonomisinde 60 FPS, Windows klavye+mouse/gamepad'de 120+ FPS çalışır.

---

## 3. Çekirdek Oynanış Döngüleri

```mermaid
flowchart LR
    A["Anlık Döngü (0-30 sn): Element Uygula -> Karakter Değiştir -> Reaksiyon Tetikle"] --> B["Oturum Döngüsü (10-30 dk): Keşif / Domain / Boss -> Materyal & Ekipman"]
    B --> C["Uzun Vadeli Döngü (Haftalar): Takım Sinerjisi + Yeni Karakter/Kozmetik + Endgame"]
    C --> A
```

- **Anlık Döngü (0–30 sn):** Karakter A ile düşmana *Hydro* uygula → Tek tuşla Karakter B'ye geç → *Pyro* Skill ile **Vaporize (1.5×–2.0×)** patlat → Enerji parçacıkları topla → Burst aç.
- **Oturum Döngüsü (10–30 dk):** Haritada bir nirengi noktasına tırman/süzül → Mini bulmaca veya düşman kampını temizle → Sandık & yükseltme materyali kazan → Karakter/silah seviyesini artır.
- **Uzun Vadeli Döngü (Haftalar):** Günlük görevler & keşif başarımlarıyla *Aether Kristali* biriktir → Yeni oynanış stili sunan karakterler veya kozmetik görünümler aç → Haftalık Boss & Süreli Arena (Endgame) rekorlarını zorla.

---

## 4. Element & Reaksiyon Matrisi (MVP: 4 Element, 6 Reaksiyon)

Solo geliştirme için Genshin'in 7 elementi yerine **4 çekirdek element** ile başlamak, 6 benzersiz reaksiyonla %85 derinliği %40 geliştirme maliyetiyle verir:
- **Pyro (Ateş)** · **Hydro (Su)** · **Electro (Elektrik)** · **Anemo (Rüzgar)**

| Uygulanan Aura (Mevcut) | Tetikleyen Element | Reaksiyon Adı | Tür | Formül / Etki `[PLACEHOLDER]` | Tasarım Amacı |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Hydro** | **Pyro** | **Vaporize (Buharlaşma)** | Amplifying | Tetikleyen hasar × **1.5** | Tek hedef yüksek burst hasarı |
| **Pyro** | **Hydro** | **Forward Vaporize** | Amplifying | Tetikleyen hasar × **2.0** (aurayı tamamen tüketir) | Zamanlama ödüllendiren ağır vuruş |
| **Hydro** | **Electro** | **Electro-Charged** | Transformative | 3 sn boyunca sn başına `Base * (1 + EM%)` AoE zincir şok | Kalabalık gruplarda sürekli hasar & kısa sersemletme |
| **Pyro** | **Electro** | **Overloaded** | Transformative | `Base * 2.0 * (1 + EM%)` Pyro patlama + geri itme + ağır kalkan kırma | Ağır zırhlı/kalkanlı düşmanları kırma |
| **Pyro / Hydro / Electro** | **Anemo** | **Swirl (Girdap)** | Transformative | `Base * 0.6 * (1 + EM%)` + mevcut elementi 6m yarıçaptaki düşmanlara yayar | Alan kontrolü & zincirleme reaksiyon kurulumu |

> **Internal Cooldown (ICD) Kuralı `[PLACEHOLDER]`:** Aynı karakterin normal saldırıları her **2.5 saniyede** veya **her 3 vuruşta 1** element aurası uygular; böylece hızlı silahlar sistemi kırmaz. Elemental Skill ve Burst ICD'den muaftır.

---

## 5. Ekonomi & Monetizasyon Modeli (Ücretsiz + Kozmetik / Gacha)

### Para Birimleri & Akış (Faucet / Drain)

| Para Birimi | Tür | Kaynaklar (Faucet) | Tüketim (Drain) | Günlük Hedef / Tavan |
| :--- | :--- | :--- | :--- | :--- |
| **Gold (Altın)** | Yumuşak Para | Düşmanlar, sandıklar, görevler, zindanlar | Karakter/silah/yetenek yükseltme, üretim | Faucet/Drain ≈ `1.05` erken, `0.95` geç oyun |
| **Aether Shards** | Kazanılabilir Sert Para | Günlük görev (`60`), keşif sandıkları, başarımlar, etkinlikler, Battle Pass ücretsiz hat | Banner çekilişi (`160` / çekiliş), belirli kozmetikler | F2P oyuncu ayda ~`45–60` çekiliş kazanır `[PLACEHOLDER]` |
| **Astral Gems** | Ücretli Sert Para | Uygulama içi satın alma (IAP), Aylık Kart, Ücretli Battle Pass | **1:1** Aether Shard dönüşümü + Doğrudan Kozmetik Kostüm/Planör/Silah Görünümü | Hiçbir oynanış bölgesi bu para birimine kilitlenmez |
| **Vitality (Enerji)** | Oturum Kapısı | 8 dakikada 1 yenilenir (tavan: `160`) | Boss ve materyal zindanlarından ödül alma (`20` / zindan) | İçerik tüketim hızını dengeler, günlük alışkanlık kurar |

### Şeffaf Pity'li Gacha Parametreleri `[PLACEHOLDER]`
- **5★ (Efsanevi) Temel Oran:** `%0.8`
- **Soft Pity Başlangıcı:** `65.` çekilişten itibaren her çekilişte +%6 artış
- **Hard Pity (Kesin Garanti):** `80.` çekilişte kesin 5★
- **50/50 Garantisi:** İlk 5★ öne çıkan banner karakteri değilse, bir sonraki 5★ **%100 banner karakteridir** (garanti sonraki banner'a devredilir).
- **4★ Garantisi:** Her **10 çekilişte** kesin en az bir 4★ karakter veya silah.
- **Kozmetik Mağazası (Gacha-Dışı Doğrudan Satış):** Karakter kostümleri, planör kanatları, silah efektleri doğrudan satın alınabilir — gacha sevmeyen oyuncular için risksiz gelir akışı sağlar.

### 90 Günlük Arketip Simülasyon Hedefi `[PLACEHOLDER]`

| Oyuncu Profili | Günlük Süre | 30 Günde Çekiliş | 90 Günde 5★ Hedefi | P2W Güç Farkı Sınırı |
| :--- | :---: | :---: | :---: | :--- |
| **Gündelik (F2P)** | 15–20 dk | ~35 | 1–2 adet 5★ | Tüm hikâye & keşif %100 erişilebilir |
| **Düzenli (F2P)** | 45–60 dk | ~55 | 2–3 adet 5★ | Endgame tam yıldız 4★ takımla da geçilebilir |
| **Hafif Harcayan (Aylık Kart + BP)** | 45 dk | ~85 | 4–5 adet 5★ | Çeşitlilik ve konfor avantajı |

---

## 6. Vertical Slice (Dikey Kesit) Harita & Seviye Tasarımı

Solo geliştirme için ilk hedef **500m × 500m** tek bir ada (**"Rüzgarlı Sığınak Adası"**):

```
                [Kuzey: Kadim Gözetleme Kulesi - 120m Yüksek Landmark / Boss Arenası]
                                       /         \
               [Batı: Batık Tapınak]--             --[Doğu: Kristal Şelalesi (Hydro Bulmacası)]
                          \                                   /
                           ----[Merkez: Başlangıç Köyü & Heykel]----
                                             |
                                [Güney: Kıyı İskelesi (İlk 30 sn Onboarding)]
```

- **İlk 30 Saniye (Onboarding):** Oyuncu Güney kıyısında başlar → Önünde parlak Merkez Heykeli (Üçgen Kuralı) → 15 saniyede ilk tırmanma ve süzülme rampası → İlk kolay düşman grubunda garanti **Vaporize** tetikleme öğreticisi.
- **POI Yoğunluğu:** 12 sandık, 4 element meşalesi bulmacası, 3 düşman kampı, 1 tekrarlanabilir Domain (zindan), 1 mekanik Boss (kalkanını kırmak için element reaksiyonu gerekir).
- **Kural:** Tüm ada önce **Grey-Box (dokusuz küpler)** olarak inşa edilip hem Windows'ta hem Android telefonda oynanabilirlik testinden geçmeden sanat/modelleme aşamasına geçilmez.

---

## 7. Unity URP Mobil + Windows Teknik Mimarisi & Bütçeleri

### Hedef Performans Bütçeleri

| Metrik | Mobil (Orta Segment Android/iOS) | Windows PC |
| :--- | :--- | :--- |
| **Hedef FPS** | 30–60 FPS (ayarlanabilir) | 60–144 FPS |
| **Karakter LOD0 / LOD1 / LOD2 / LOD3** | 15K / 8K / 3K / 800 üçgen | Aynı mesh + yüksek mipmap |
| **Doku Sıkıştırma** | Albedo & Normal: **ASTC 6×6**, UI: **ASTC 4×4** | Albedo: **BC7**, Normal: **BC5** |
| **Shader Limiti (Opaque Fragment)** | ≤ 60 ALU, ≤ 8 doku örneği, `ddx/ddy` yok | Aynı shader + ek Rim/Bloom |
| **VFX Overdraw** | Maks. 3 katman, ≤ 400 partikül | Maks. 6 katman, ≤ 2000 partikül |
| **Draw Call Bütçesi** | ≤ 200 / kare (SRP Batcher + GPU Instancing zorunlu) | ≤ 1.200 / kare |

### Klasör Mimarisi (Unity 6 / 2022.3 LTS + URP)

```text
Assets/
└── _Project/
    ├── Art/ (Characters, Environment, VFX, UI)
    ├── Audio/ (SFX, Music)
    ├── ScriptableObjects/
    │   ├── Characters/       # CharacterData asset'leri
    │   ├── Elements/         # ElementReactionData & ElementReactionDatabase
    │   ├── Events/           # GameEvent kanalları (OnPartySwapped, OnReactionTriggered)
    │   ├── Economy/          # GachaBannerData asset'leri
    │   └── Input/            # CrossPlatformInputReader
    ├── Scripts/
    │   ├── Core/Events/      # ScriptableObject olay & reaktif değişken sistemi
    │   ├── Elements/         # Aura, ICD, Reaksiyon & Hasar motoru
    │   ├── Character/        # Quick-Swap PartyManager, Stamina, Movement/Glide/Climb
    │   └── Economy/          # Deterministik Gacha Pity motoru (sunucuya taşınabilir)
    └── Shaders/
        └── URP_AnimeCelLit.shader  # Mobil+PC SRP Batcher uyumlu Anime Cel-Shader + Outline
```
