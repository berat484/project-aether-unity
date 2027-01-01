# Project Aether — Unity Cross-Platform ARPG Starter Kit

Hem **Android/iOS** hem **Windows** için tek kod tabanıyla geliştirilen Genshin Impact tarzı 3. şahıs Aksiyon-RPG (**Unity 6 / 2022.3 LTS + URP + UGS Cloud Code**).

## 1 Dakikada Aç & Oyna (Sıfır Manuel Kurulum)

Bu repo artık **doğrudan Unity Hub'dan açılabilen tam bir Unity URP projesidir** (`Packages/manifest.json` ve `ProjectSettings/` dahildir):

1. Repoyu bilgisayarına klonla:
   ```bash
   git clone https://github.com/berat484/project-aether-unity.git
   ```
2. **Unity Hub** → **Add** → **Add project from disk** → `project-aether-unity` klasörünü seç ve Unity 6 (veya 2022.3 LTS) ile aç.
3. Unity projeyi ilk kez açtığında **`GreyBoxArenaAutoLauncher`** otomatik olarak çalışır (veya istediğin zaman üst menüden **`Project Aether → 1-Click Build Playable Grey-Box Arena`** seçebilirsin):
   - 7 Element Reaksiyonu, 4 Elementli Starter Karakter (Pyro/Hydro/Electro/Anemo) + AnimeCel kapsül prefab'ları, `PlayerStamina`, `MainInputReader` ve `Banner_WindsOfAether` otomatik oluşturulur.
   - `Assets/_Project/Scenes/GreyBoxArena.unity` sahnesi (`Player`, `Main Camera`, `12m Tırmanma Duvarı`, `15m Süzülme Kulesi`, `3 Düşman`, `MainHUD`, `MobileTouchHUD` ve `LocalMockBackendService`) tamamen birbirine bağlı olarak kurulup kaydedilir.
4. Doğrudan **▶ Play** tuşuna bas:
   - `WASD` + `Shift` (Koşma) + `Space` (Zıpla / Havada tekrar bas = **Süzül / Glide** / Duvara yürüyünce otomatik **Tırman**, tırmanırken `Space` = **Yukarı Sıçra**, `S + Space` = **Bırak**)
   - `1–4` (Anlık Karakter Değiştirme) · `Sol Tık` (3 Vuruşlu Kombo) · `E` (Karaktere Özgü Elemental Skill) · `Q` (Çoklu Vuruş Elemental Burst) · `Shift` (Dodge i-frame + Koşma)
   - `G` (**Wish / Party Setup / Weapons** 3 sekmeli panel + 5★/4★/3★ meteor animasyonu) · `T` (Merkez Heykele Hızlı Seyahat) · `F` (Domain Mücadelesi Başlat)
   - Android/iOS build'inde `MobileTouchHUD` otomatik açılır; Windows'ta otomatik gizlenir.

## Manuel Menü Araçları
- `Project Aether → 1-Click Build Windhaven Island (500m Vertical Slice)`: 500m×500m **Rüzgarlı Sığınak Adası** (Kıyı İskelesi, Merkez Heykel, Batık Tapınak + Domain Kapısı, Kristal Şelalesi + Rüzgar Akımları, 120m Kadim Gözetleme Kulesi + Boss Arenası, 12 Sandık, 4 Element Bulmacası ve Pusula HUD) tek tıkla kurulur.
- `Project Aether → 1-Click Build Playable Grey-Box Arena`: Hızlı savaş testi için kompakt Grey-Box arenayı baştan kurar.
- `Project Aether → Setup MVP Assets`: Yalnızca ScriptableObject asset'lerini üretir/yeniler.
- `Project Aether → Create Mobile Touch HUD in Scene`: Aktif sahneye Mobil Dokunmatik Canvas'ı ekler.

## Otomatik Asset Bütçe Koruyucu
`Assets/_Project/Editor/TextureBudgetPostprocessor.cs`, `Assets/_Project/Art/` altına eklenen tüm dokulara otomatik **Android/iOS ASTC 6×6 (UI: ASTC 4×4)** ve **Windows BC7** sıkıştırması + maksimum `2048px` sınırı uygular.

## Ekonomi, UGS Cloud Code (Cross-Save) & .NET Çekirdek Testleri
- **Offline Test:** Sahnede varsayılan olarak `LocalMockBackendService` bağlıdır (`Application.persistentDataPath/aether_local_account.json`).
- **Canlı Sunucu:** UGS paketlerini kurup `UGS_ENABLED` tanımla ve `UgsCloudBackendService`'e geç. Sunucu modülü (`ProjectAetherServer.csproj`) ve dağıtım adımları: `CloudCode/README.md`.
- **Saf C# Çekirdek Doğrulama Testleri (Unity gerektirmeden):**
  ```bash
  dotnet run --project Tests/CoreVerification/CoreVerification.csproj
  ```

Detaylı GDD, ekonomi simülasyonu ve performans bütçeleri için: `docs/GDD.md`.
