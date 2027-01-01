using UnityEngine;

namespace ProjectAether.Economy
{
    /// <summary>
    /// Transparent, configurable banner definition.
    /// Production gacha pulls MUST execute server-side (e.g., UGS Cloud Code);
    /// this asset mirrors banner metadata for UI disclosure and local balance simulation.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Economy/Gacha Banner Data")]
    public class GachaBannerData : ScriptableObject
    {
        public string BannerId = "banner_standard_01";
        public string DisplayTitle = "Winds of Aether";

        [Header("Transparent Odds & Pity [PLACEHOLDER]")]
        [Range(0.001f, 0.1f)] public float BaseFiveStarRate = 0.008f;
        [Range(0.01f, 0.25f)] public float BaseFourStarRate = 0.055f;
        public int SoftPityStart = 65;
        public float SoftPityStepIncrease = 0.06f;
        public int HardPityFiveStar = 80;
        public int HardPityFourStar = 10;
        public int PullCostInShards = 160;

        [Header("Pools (Item IDs)")]
        public string FeaturedFiveStarId = "char_aether_5";
        public string[] StandardFiveStarIds = { "char_pyro_5", "char_hydro_5", "char_electro_5" };
        public string[] FeaturedFourStarIds = { "char_electro_bow", "char_anemo_wind" };
        public string[] ThreeStarIds = { "wpn_iron_3", "wpn_oak_3", "wpn_spark_3" };
    }
}
