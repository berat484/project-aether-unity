# Android APK Build & Telefonda Test Rehberi

Project Aether'ı kendi Android telefonunda 60 FPS test etmek için 5 adım:

## 1. Unity Hub'dan Android Modülünü Ekle
1. **Unity Hub → Installs** sekmesine git.
2. Kurulu **Unity `6000.7.1f1 LTS`** sürümünün yanındaki dişli ikonuna → **Add modules** tıkla.
3. Şunları işaretle ve kur:
   - **Android Build Support**
   - **OpenJDK** *(alt kutucuk)*
   - **Android SDK & NDK Tools** *(alt kutucuk)*

## 2. Tek Tıkla Mobil Ayarlarını Uygula
Unity Editor içinde üst menüden **`Project Aether → Configure Android Build (IL2CPP + ARM64 + ASTC)`** seçeneğine tıkla. Bu işlem otomatik olarak:
- **Scripting Backend:** `IL2CPP`
- **Target Architecture:** `ARM64`
- **Orientation:** Yatay (`Landscape Left / Right`)
- **Texture Compression:** `ASTC`
- **Min API Level:** Android 7.0 (`API 24`) ayarlarını yapar.

## 3. Platformu Android'e Geçir
1. **File → Build Profiles** (veya `Ctrl + Shift + B`) aç.
2. Sol listeden **Android** seç → **Switch Platform** tıkla.
3. `Assets/_Project/Scenes/GreyBoxArena.unity` sahnesinin **Scene List** içinde işaretli olduğundan emin ol.

## 4. Telefonda Geliştirici Seçenekleri & USB Hata Ayıklama
1. Android telefonunda **Ayarlar → Telefon Hakkında → Derleme Numarası** üzerine 7 kez dokun.
2. **Ayarlar → Geliştirici Seçenekleri → USB Hata Ayıklama (USB Debugging)** aç.
3. Telefonu USB kablosuyla PC'ye bağla ve ekranda çıkan **"USB hata ayıklamaya izin ver"** penceresini onayla.

## 5. Build & Run (Doğrudan Telefona Yükle)
- **Build Profiles** penceresinde **Run Device** olarak kendi telefonunu seç ve **`Build And Run`** butonuna bas (veya sadece **`Build`** ile `.apk` dosyasını kaydedip telefona at).
- Oyun telefonda açıldığında **`MobileTouchHUD` otomatik görünür**: Sol başparmakla yürü/tırman, sağ ekranla kamerayı çevir, sağ alttan `ATK / SKILL / BURST / JUMP / DASH` ve sağ kenardan `P1–P4` ile oyna!
