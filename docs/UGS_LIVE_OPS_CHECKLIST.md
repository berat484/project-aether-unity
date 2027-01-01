# UGS Live-Ops, Güvenlik & Monetizasyon Kontrol Listesi

Project Aether'ı **test (`LocalMockBackendService`)** modundan **canlı sunucu (`UgsCloudBackendService`)** moduna taşırken takip edilecek adımlar:

## 1. Unity Dashboard Kurulumu (`cloud.unity.com`)
- [ ] Proje oluştur ve Project ID'yi Unity Editor (`Project Settings → Services`) içine bağla.
- [ ] **Authentication** etkinleştir: Anonymous (ilk giriş), Google Play Games (Android), Sign in with Apple (iOS), Unity Player Accounts (Windows Cross-Save).
- [ ] **Cloud Save** etkinleştir: Kritik ekonomi alanlarını yalnızca **Protected Data** içinde tut.
- [ ] **Cloud Code** etkinleştir.

## 2. Unity Paketleri & Semboller
- [ ] Package Manager'dan kur:
  - `com.unity.services.authentication`
  - `com.unity.services.cloudsave`
  - `com.unity.services.cloudcode`
  - `com.unity.purchasing` (IAP için)
  - `com.unity.services.analytics` (isteğe bağlı)
- [ ] `Project Settings → Player → Scripting Define Symbols` → `UGS_ENABLED` ekle.
- [ ] Sahnedeki `PlayerInventoryManager` bileşenine `LocalMockBackendService` yerine `UgsCloudBackendService` bağla.

## 3. Cloud Code Sunucu Modülü Dağıtımı
- [ ] `CloudCode/ProjectAetherServer/ProjectAetherServer.csproj` dosyasını build et:
  ```bash
  dotnet build CloudCode/ProjectAetherServer/ProjectAetherServer.csproj -c Release
  ```
- [ ] `ugs deploy` veya Unity Dashboard üzerinden `ProjectAetherServer` modülünü yükle.
- [ ] Doğrulanan endpoint'ler:
  - `ExecuteGachaPull` (banner whitelist + kriptografik RNG + pity)
  - `UpgradeCharacterLevel` / `UpgradeWeaponLevel`
  - `ConvertGemsToShards` (batch sınırı ile)
  - `PurchaseCosmetic`
  - `ClaimDailyCommission` (UTC tarih bazlı günde 1 kez)
  - `GrantReceiptValidatedGems` (anti-replay `ProcessedReceiptIds` koruması)

## 4. Mağaza Ürünleri (IAP) & Güvenlik
- [ ] Google Play Console / App Store Connect üzerinde `MonetizationCatalog.Products` ID'lerini birebir aç (`gems_60`, `gems_300`, `gems_980`, `gems_1980`, `pass_monthly_blessing`, `pass_battle_premium`).
- [ ] Canlıya çıkmadan önce `GrantReceiptValidatedGems` içinde platform makbuz doğrulama (Google Play Developer API / App Store Server API v2) çağrısını zorunlu tut.
- [ ] Gizlilik Politikası, Kullanım Koşulları ve Gacha Oran Bilgilendirmesi (odds disclosure) bağlantılarını `Settings` ekranında göster.
- [ ] Android release build için IL2CPP + ARM64 + ASTC + keystore imzalama doğrula (`docs/ANDROID_BUILD_GUIDE.md`).
