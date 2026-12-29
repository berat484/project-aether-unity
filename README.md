# Project Aether — Unity Cross-Platform ARPG Starter Kit

Hem **Android/iOS** hem **Windows** için tek kod tabanıyla geliştirilen Genshin Impact tarzı 3. şahıs Aksiyon-RPG çekirdek mimarisi (**Unity 6 / 2022.3 LTS + URP**).

## 3 Dakikada Grey-Box Test Arenası Kurulumu

1. Unity Hub'dan yeni bir **3D (URP)** projesi oluştur (Unity 6 veya 2022.3 LTS).
2. Bu klasördeki `Assets/_Project/` dizinini Unity projenin `Assets/` klasörüne kopyala.
3. Unity üst menüsünden **`Project Aether → Setup MVP Assets`** penceresini aç ve **"Generate Default MVP ScriptableObjects"** butonuna tıkla. Tek tıkla şunlar oluşur:
   - `PlayerStamina` (`FloatVariable`), `MainInputReader` (`CrossPlatformInputReader`)
   - 7 temel reaksiyon (`Vaporize`, `ForwardVaporize`, `ElectroCharged`, `Overloaded`, `SwirlPyro`, `SwirlHydro`, `SwirlElectro`) + `ElementReactionDatabase`
   - 4 elementli başlangıç takımı (`Kael [Pyro]`, `Lyra [Hydro]`, `Vex [Electro]`, `Sora [Anemo]`)
   - `Banner_WindsOfAether` (`GachaBannerData`)
4. **Oyuncu (Player) Nesnesi:**
   - Bir `Player` objesine `CharacterController`, `StaminaController`, `WallClimbingController`, `ThirdPersonMovementController`, `PartyManager`, `ElementalCombatResolver`, `PlayerCombatController` ve `HealthComponent` ekle.
   - Inspector'da oluşturulan `MainInputReader`, `PlayerStamina`, `ElementReactionDatabase`, `WallClimbingController` ve 4 karakteri bağla.
   - Windows testi için `DesktopInputAdapter` ekle.
   - **Mobil Dokunmatik HUD (Tek Tık):** Unity üst menüsünden **`Project Aether → Create Mobile Touch HUD in Scene`** seçeneğine tıkla — Sol Sanal Joystick, Sağ Kamera Sürükleme Paneli, Başparmak Yayında Savaş/Zıplama/Koşma butonları ve Sağ Kenar 1–4 Karakter Değiştirme butonları `MainInputReader`'a otomatik bağlı olarak sahneye eklenir (`PlatformHudVisibility` ile Windows'ta otomatik gizlenir, Android/iOS'ta otomatik açılır).
5. **Kamera:**
   - `Main Camera` üzerine `ThirdPersonOrbitCamera` ekle; `_target = Player`, `_input = MainInputReader` ata.
6. **Düşman (Enemy) Kapsülü:**
   - Bir kapsüle `Enemy` layer'ı ver, `HealthComponent`, `ElementalAuraComponent` ve `BasicEnemyAI` ekle. Materyaline **`ProjectAether/URP/AnimeCelLit`** shader'ını ata.
7. **HUD (Opsiyonel Test Arayüzü):**
   - Canvas'a `StaminaBarUI`, `CombatFeedbackHudUI` ve düşman üstüne `EnemyOverheadHudUI` ekleyip referansları bağla.
8. **Play** tuşuna bas:
   - `WASD` + `Shift` (Koşma) + `Space` (Zıpla / Havada tekrar bas = **Süzül / Glide** / Duvara yürüyünce otomatik **Tırman**, tırmanırken `Space` = **Yukarı Sıçra**, `S + Space` = **Bırak**)
   - `1–4` (Anlık Karakter Değiştirme) · `Sol Tık` (Normal Saldırı) · `E` (Elemental Skill) · `Q` (Elemental Burst)

## Otomatik Asset Bütçe Koruyucu
`Assets/_Project/Editor/TextureBudgetPostprocessor.cs`, `Assets/_Project/Art/` altına eklediğin tüm dokulara otomatik olarak **Android/iOS ASTC 6×6 (UI: ASTC 4×4)** ve **Windows BC7** sıkıştırması + maksimum `2048px` sınırı uygular.

## Ekonomi, Envanter, Yükseltme & UGS Cloud Code (Cross-Save)
- **Offline Prototipleme (Anında Test):** Sahneye `PlayerInventoryManager` + `LocalMockBackendService` ekle; `Banner_WindsOfAether` asset'ini bağla. Kayıtlar `Application.persistentDataPath/aether_local_account.json` dosyasında tutulur.
- **Canlı Sunucu (UGS Cloud Code + Protected Cloud Save):** UGS paketlerini kurup `Scripting Define Symbols`'a `UGS_ENABLED` ekle ve `UgsCloudBackendService`'e geç. Sunucu modülü ve dağıtım rehberi: `CloudCode/README.md`.

Detaylı GDD, ekonomi simülasyonu ve performans bütçeleri için: `docs/GDD.md`.
