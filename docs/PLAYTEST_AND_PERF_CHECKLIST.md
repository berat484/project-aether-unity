# Unity Editor Playtest & Android/Windows Performans Test Rehberi

> Bu projedeki tüm çekirdek testler `dotnet` ile doğrulandı; Unity Editor Play Mode ve APK/EXE derlemesi senin yerel Unity 6 kurulumunda tek tıkla çalıştırılacak şekilde hazırlandı.

## 1. Unity Editor İlk Tam Doğrulama (3 Adım)
1. `project-aether-unity` reposunu **Unity 6** ile aç ve `git pull origin main` olduğundan emin ol.
2. Üst menüden **`Project Aether → QA → Full Playtest & Build Health Check`** penceresini aç:
   - `URP Pipeline`: `[PASS]` olmalı (pembe shader hatasını önler).
   - `AnimeCelLit Shader`: `[PASS]` olmalı.
   - `Input System`: `[WARN]` görürsen yanındaki **Switch** butonuna bas (New Input System Only).
   - `Scenes`: **Build Windhaven** ve **Build GreyBox** ile iki sahneyi de oluştur, ardından **Sync List** tıkla.
   - `Scene Systems`: `Audio:OK Juice:OK Inventory:OK` olmalı.
   - `Scene Budget`: Mobil hedef için benzersiz materyal / draw call sayısını kontrol et (`≤ 200`).
3. **Play Scene** tuşuna bas ve **`F3`** (mobilde **3 parmak dokunuş**) ile canlı **FPS / ms / Bellek** göstergesini aç.

## 2. Oynanış QA Kontrol Listesi (Playtest)
- [ ] **Hareket & Keşif:** `WASD`, `Shift` (koşma), `Space` (zıplama / havada süzülme / duvara tırmanma), rüzgar akımı.
- [ ] **Savaş & Juice:** `Sol Tık` 3 vuruşlu kombo, `E` Skill, `Q` Burst, element reaksiyonları (**Vaporize / Electro-Charged / Overloaded / Swirl**), hit-stop, kamera sarsıntısı ve hit-flash.
- [ ] **Parti & Karakterler:** `1–4` anlık değişim, swap sesi ve 8 karakterin farklı Skill/Burst efektleri.
- [ ] **Düşmanlar & Boss:** `Slime`, `Elemental Mage`, `Shield Bruiser Golem` ve Kuzey Kulesi `Pyro Guardian Boss` (AoE telegraph & kalkan kırma).
- [ ] **Görevler & Dünya:** 4 NPC diyaloğu, **1 Ana + 4 Yan Görev** ilerlemesi, `M` Minimap & Fast-Travel, `N` Day/Night, `B` Artifacts & Cooking, `F` Kamp Ateşi / Domain kapısı.
- [ ] **Ekonomi & UI:** `G` Wish (pity + meteor animasyonu), `Esc` Daily Commissions / Cosmetic Shop / Settings.
- [ ] **Konsol:** Playtest boyunca **0 kırmızı `Exception` / `NullReferenceException`**.

## 3. Windows x64 Build & Test
1. **`Project Aether → Build → Build Windows x64 (.exe)`** tıkla.
2. Çıktı: `Builds/Windows/ProjectAether.exe`.
3. `F3` açıkken kontrol hedefleri:
   - **FPS:** 60–144 FPS (kare süresi ≤ 16.6 ms)
   - **Bellek:** Sabit / sızıntısız (5 dk savaşta sürekli artmamalı)

## 4. Android APK Build & Gerçek Telefon Testi
1. Unity Hub'da **Android Build Support + OpenJDK + SDK/NDK** kurulu olduğundan emin ol.
2. Profil için **`Project Aether → Build → Build Android Dev APK (Profiler Enabled)`**, paylaşım için **`Build Android APK (Windhaven Island)`** tıkla.
3. Çıktı: `Builds/Android/ProjectAether.apk` (`IL2CPP` + `ARM64` + `ASTC` + `Landscape` + `API 24+`).
4. Telefonda **3 parmak dokunuş** ile FPS göstergesini aç:
   - **Orta segment hedef:** 30–60 FPS (≤ 33.3 ms / kare)
   - **Draw Call bütçesi:** ≤ 200 / kare (`Unity Profiler → Rendering` ile doğrula)
   - **Dokunmatik ergonomi:** Sol joystick, sağ kamera kaydırma, `ATK / SKILL / BURST / JUMP / DASH` ve `P1–P4` rahat erişilebilir olmalı.
