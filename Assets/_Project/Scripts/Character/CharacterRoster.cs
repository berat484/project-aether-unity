using System.Collections.Generic;
using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Central ScriptableObject catalog mapping CharacterId -> CharacterData
    /// so Gacha pulls and the Inventory UI can equip any owned 4★ or 5★ character into the live party.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Characters/Character Roster")]
    public class CharacterRoster : ScriptableObject
    {
        public List<CharacterData> AllCharacters = new();

        public CharacterData FindById(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || AllCharacters == null) return null;
            for (int i = 0; i < AllCharacters.Count; i++)
            {
                if (AllCharacters[i] != null && AllCharacters[i].CharacterId == characterId)
                    return AllCharacters[i];
            }
            return null;
        }
    }
}
