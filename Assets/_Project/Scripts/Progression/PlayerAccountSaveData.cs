using System;
using System.Collections.Generic;
using ProjectAether.Economy;

namespace ProjectAether.Progression
{
    /// <summary>
    /// Cross-save account snapshot shared between local offline testing and UGS Cloud Save.
    /// Kept pure C# (no UnityEngine types) so it serializes cleanly on both client and server.
    /// </summary>
    [Serializable]
    public class PlayerAccountSaveData
    {
        public int SchemaVersion = 1;
        public long Gold = 25000;
        public int AetherShards = 1600;
        public int AstralGems = 0;
        public int Vitality = 160;
        public long LastVitalityUtcSeconds;

        public List<OwnedCharacterRecord> Characters = new();
        public List<OwnedWeaponRecord> Weapons = new();
        public List<ItemStackRecord> Materials = new();
        public List<BannerPityRecord> BannerPities = new();
        public List<string> UnlockedCosmeticIds = new();
    }

    [Serializable]
    public class OwnedCharacterRecord
    {
        public string CharacterId;
        public int Level = 1;
        public int AscensionRank = 0;
        public int DuplicateRank = 0;
        public string EquippedWeaponUid;
    }

    [Serializable]
    public class OwnedWeaponRecord
    {
        public string Uid;
        public string WeaponId;
        public int Level = 1;
        public int RefinementRank = 1;
    }

    [Serializable]
    public class ItemStackRecord
    {
        public string ItemId;
        public int Quantity;
    }

    [Serializable]
    public class BannerPityRecord
    {
        public string BannerId;
        public PityState State;
    }
}
