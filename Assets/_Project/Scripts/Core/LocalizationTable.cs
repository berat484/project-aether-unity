using System;
using System.Collections.Generic;

namespace ProjectAether.Core
{
    public enum GameLanguage
    {
        TR = 0,
        EN = 1
    }

    /// <summary>
    /// Lightweight zero-dependency TR/EN localization table for UI, combat feedback,
    /// quests, shop, and settings screens.
    /// </summary>
    public static class LocalizationTable
    {
        public static GameLanguage CurrentLanguage { get; set; } = GameLanguage.TR;

        private static readonly Dictionary<string, (string TR, string EN)> Entries = new(StringComparer.Ordinal)
        {
            ["ui.wish"] = ("Dilek", "Wish"),
            ["ui.party"] = ("Takım", "Party"),
            ["ui.weapons"] = ("Silahlar", "Weapons"),
            ["ui.artifacts"] = ("Eserler", "Artifacts"),
            ["ui.cooking"] = ("Yemek", "Cooking"),
            ["ui.shop"] = ("Kozmetik Mağaza", "Cosmetic Shop"),
            ["ui.settings"] = ("Ayarlar", "Settings"),
            ["ui.daily"] = ("Günlük Görevler", "Daily Commissions"),
            ["ui.map"] = ("Harita & Hızlı Seyahat", "Map & Fast-Travel"),
            ["ui.claim"] = ("Ödülü Al", "Claim"),
            ["ui.claimed"] = ("Alındı", "Claimed"),
            ["ui.equip"] = ("Kuşan", "Equip"),
            ["ui.equipped"] = ("Kuşanıldı", "Equipped"),
            ["ui.buy"] = ("Satın Al", "Buy"),
            ["ui.level_up"] = ("Seviye Atla", "Level Up"),
            ["ui.quest_complete"] = ("Görev Tamamlandı!", "Quest Complete!"),
            ["ui.respawn"] = ("Merkez Heykele Dön", "Return to Statue"),
            ["settings.music"] = ("Müzik Sesi", "Music Volume"),
            ["settings.sfx"] = ("Efekt Sesi", "SFX Volume"),
            ["settings.shake"] = ("Kamera Sarsıntısı", "Camera Shake"),
            ["settings.hitstop"] = ("Vuruş Hissiyatı (Hit-Stop)", "Hit-Stop Impact"),
            ["settings.language"] = ("Dil", "Language"),
            ["reaction.vaporize"] = ("Buharlaşma", "Vaporize"),
            ["reaction.electro_charged"] = ("Elektro-Yüklü", "Electro-Charged"),
            ["reaction.overloaded"] = ("Aşırı Yüklenme", "Overloaded"),
            ["reaction.swirl"] = ("Girdap", "Swirl"),
            ["quest.side_waterfall.title"] = ("Kristal Şelale Yankısı", "Crystal Waterfall Resonance"),
            ["quest.side_watchtower.title"] = ("Gözetleme Kulesinin Muhafızı", "Guardian of the Watchtower"),
            ["shop.monthly_blessing"] = ("Aether Aylık Lütfu", "Aether Monthly Blessing"),
            ["shop.battle_pass"] = ("Rüzgarlı Sığınak Bileti", "Windhaven Chronicle Pass")
        };

        public static int EntryCount => Entries.Count;

        public static string Get(string key) => Get(key, CurrentLanguage);

        public static string Get(string key, GameLanguage lang)
        {
            if (string.IsNullOrEmpty(key) || !Entries.TryGetValue(key, out var pair))
                return key ?? string.Empty;
            return lang == GameLanguage.TR ? pair.TR : pair.EN;
        }
    }
}
