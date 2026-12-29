# Project Aether — UGS Cloud Code Sunucu Modülü

Bu klasördeki C# dosyaları **Unity Gaming Services (UGS) Cloud Code** üzerinde **sunucu-taraflı (server-authoritative)** olarak çalışır.

## Güvenlik Modeli
- Para birimleri (`Gold`, `AetherShards`, `AstralGems`), gacha pity sayaçları ve sahip olunan karakter/silah envanteri **Cloud Save Protected Data** içinde saklanır — oyuncu cihazı (client) bunları doğrudan değiştiremez.
- Çekiliş RNG'si `System.Security.Cryptography.RandomNumberGenerator` ile sunucuda üretilir.
- Aynı hesapla hem **Android/iOS** hem **Windows** cihazından giriş yapıldığında Cross-Save otomatik senkronize olur (UGS Authentication: Unity Player Accounts / Google / Apple Login bağlayarak).

## Kurulum & Dağıtım Adımları

1. Unity Dashboard (`cloud.unity.com`) üzerinde bir proje oluştur ve **Authentication**, **Cloud Save**, **Cloud Code** servislerini etkinleştir.
2. Unity Editor içinde Package Manager'dan şu paketleri kur:
   - `com.unity.services.authentication`
   - `com.unity.services.cloudsave`
   - `com.unity.services.cloudcode`
3. `Project Settings → Player → Scripting Define Symbols` alanına `UGS_ENABLED` ekle ve sahnedeki `PlayerInventoryManager`'a `LocalMockBackendService` yerine `UgsCloudBackendService` bağla.
4. Cloud Code C# Modülü oluşturup (`dotnet new classlib -f net8.0` + `Unity.Services.CloudCode.Core` & `Unity.Services.CloudCode.Apis` NuGet paketleri) `GachaAndEconomyModule.cs` ve `ServerAccountModels.cs` dosyalarını içine koyarak `ugs deploy` veya Unity Dashboard üzerinden yükle.
