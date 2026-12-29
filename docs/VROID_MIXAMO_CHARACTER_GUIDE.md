# VRoid Studio + Mixamo → Project Aether (5 Dakikada 3D Anime Karakter)

Bu rehberle kapsül karakterini 5 dakikada **kendi özgün 3D Anime karakterinle (Kael - Pyro Kılıç)** değiştirebilirsin.

---

## Adım 1: VRoid Studio'da Karakteri Oluştur (Ücretsiz)
1. **VRoid Studio**'yu indir (Steam veya `vroid.com/en/studio`).
2. İlk karakterin **Kael (Pyro Kılıç)** için yüz, saç ve kıyafetini tasarla.
3. Sağ üstten **Export → Export as VRM** seç (VRM 0.x veya VRM 1.0 ikisi de çalışır) ve `Kael.vrm` olarak kaydet.

## Adım 2: Unity'ye UniVRM Kur ve `.vrm` Dosyasını İçeri Al
1. Unity'de **Window → Package Manager → `+` → Add package from git URL** ile şu 2 paketi ekle *(veya GitHub'dan `UniVRM` `.unitypackage` indirip sürükle)*:
   - `https://github.com/vrm-c/UniVRM.git?path=/Assets/VRMShaders`
   - `https://github.com/vrm-c/UniVRM.git?path=/Assets/VRM` *(VRM 0.x için)* veya `.../Assets/VRM10` *(VRM 1.0 için)*
2. `Kael.vrm` dosyasını Unity'de `Assets/_Project/Art/Characters/` klasörüne sürükle — Unity otomatik olarak Humanoid rig'li prefab'a dönüştürür.

## Adım 3: Tek Tıkla Project Aether'a Bağla
1. Unity üst menüsünden **`Project Aether → Setup Humanoid Character & Animator`** penceresini aç.
2. **`1. Create / Update Humanoid AnimatorController`** butonuna tıkla (`Assets/_Project/Animations/ProjectAether_Humanoid.controller` oluşur).
3. **`VRoid / FBX Model`** kutusuna içeri aldığın `Kael` prefab'ını sürükle.
4. **`Target CharacterData`** kutusuna `Assets/_Project/ScriptableObjects/Characters/char_pyro_blade.asset` dosyasını sürükle.
5. **`Convert Materials to AnimeCelLit`** kutucuğunu işaretli bırak ve **`2. Bind Character to Project Aether`** butonuna tıkla!
   - Karakterin dokuları korunarak `ProjectAether/URP/AnimeCelLit` shader'ına çevrilir, `AnimatorController` atanır ve `char_pyro_blade` içine bağlanır.
   - `WeaponSocketBinder`, karakterin **Sağ El kemiğine (`RightHand`)** otomatik kılıç takar!

## Adım 4: Ücretsiz Mixamo Animasyonlarını Ekle (İsteğe Bağlı — Hemen Canlandır)
1. `mixamo.com`'a ücretsiz giriş yap ve **Animations** sekmesinden şu klipleri **`FBX for Unity (.fbx)` + `Without Skin`** olarak indir:
   - `Idle` (Standing Idle) · `Run` (Fast Run) · `Jump` · `Glide` (Floating / Falling Idle) · `Climb` (Climbing)
   - `Attack1 / Attack2 / Attack3` (Sword And Shield Slash 1-2-3) · `Skill` (Magic/Sword Cast) · `Burst` (Power Up / Heavy Slash)
2. İndirdiğin `.fbx` dosyalarını `Assets/_Project/Animations/Mixamo/` klasörüne at.
3. Hepsini seç → Inspector → **Rig** sekmesi → **Animation Type: `Humanoid`** → **Apply**.
4. `Assets/_Project/Animations/ProjectAether_Humanoid.controller` dosyasını çift tıkla ve her state'in (`Idle`, `Run`, `Jump`, `Glide`, `Climb`, `Attack1..3`, `Skill`, `Burst`) **Motion** alanına ilgili Mixamo klibini sürükle!

## Adım 5: ▶ Play!
Artık sahnede `1` (`Kael`) seçiliyken kendi 3D Anime karakterinle koşup tırmanabilir, planörle süzülebilir ve elindeki kılıçla 3 vuruşluk kombo + Pyro Skill atabilirsin!
*(Aynı 30 saniyelik adımı **Lyra, Vex, Sora** için tekrarlayarak tüm 4'lü takımı tamamlayabilirsin.)*
