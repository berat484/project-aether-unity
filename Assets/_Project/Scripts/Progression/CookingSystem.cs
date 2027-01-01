using System;
using System.Collections.Generic;

namespace ProjectAether.Progression
{
    public readonly struct FoodRecipe
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly float HealPercent;
        public readonly float AtkBuffPercent;
        public readonly float CritRateBuff;
        public readonly float BuffDurationSeconds;
        public readonly long GoldCost;
        public readonly string Description;

        public FoodRecipe(
            string id,
            string displayName,
            float healPercent,
            float atkBuffPercent,
            float critRateBuff,
            float buffDurationSeconds,
            long goldCost,
            string description)
        {
            Id = id;
            DisplayName = displayName;
            HealPercent = healPercent;
            AtkBuffPercent = atkBuffPercent;
            CritRateBuff = critRateBuff;
            BuffDurationSeconds = buffDurationSeconds;
            GoldCost = goldCost;
            Description = description;
        }
    }

    public struct ActiveFoodBuff
    {
        public string FoodName;
        public float AtkBuffPercent;
        public float CritRateBuff;
        public float RemainingSeconds;

        public bool IsActive => RemainingSeconds > 0f;
    }

    /// <summary>
    /// Pure C# cooking recipe catalog and pantry transactions.
    /// </summary>
    public static class CookingCatalog
    {
        public static readonly FoodRecipe[] Recipes =
        {
            new FoodRecipe(
                "food_aether_fish",
                "Aether Grilled Fish",
                0.35f,
                0f,
                0f,
                0f,
                400L,
                "Restores 35% Max HP to the party."),
            new FoodRecipe(
                "food_windhaven_roast",
                "Windhaven Roast",
                0f,
                0.20f,
                0f,
                180f,
                750L,
                "Increases party ATK by 20% for 180s."),
            new FoodRecipe(
                "food_thunder_tart",
                "Thunder Berry Tart",
                0f,
                0f,
                0.15f,
                180f,
                800L,
                "Increases party Crit Rate by 15% for 180s."),
            new FoodRecipe(
                "food_sanctuary_elixir",
                "Sanctuary Elixir",
                0.50f,
                0.10f,
                0f,
                120f,
                1200L,
                "Restores 50% Max HP and increases ATK by 10% for 120s.")
        };

        public static bool TryFindRecipe(string recipeId, out FoodRecipe recipe)
        {
            if (!string.IsNullOrEmpty(recipeId))
            {
                for (int i = 0; i < Recipes.Length; i++)
                {
                    if (string.Equals(Recipes[i].Id, recipeId, StringComparison.Ordinal))
                    {
                        recipe = Recipes[i];
                        return true;
                    }
                }
            }

            recipe = default;
            return false;
        }

        public static bool TryCookRecipe(string recipeId, ref long playerGold, Dictionary<string, int> pantry, out FoodRecipe recipe)
        {
            if (pantry == null || !TryFindRecipe(recipeId, out recipe))
            {
                recipe = default;
                return false;
            }

            if (playerGold < recipe.GoldCost)
            {
                return false;
            }

            playerGold -= recipe.GoldCost;
            pantry.TryGetValue(recipeId, out int currentCount);
            pantry[recipeId] = currentCount + 1;
            return true;
        }

        public static bool TryConsumeFood(string recipeId, Dictionary<string, int> pantry, out FoodRecipe recipe)
        {
            if (pantry == null || !TryFindRecipe(recipeId, out recipe))
            {
                recipe = default;
                return false;
            }

            if (!pantry.TryGetValue(recipeId, out int currentCount) || currentCount <= 0)
            {
                return false;
            }

            pantry[recipeId] = currentCount - 1;
            return true;
        }
    }
}
