using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Cooking
{
    /// <summary>
    /// Raw meat (~10% HP) -> cooked meat (~30% HP). Done for free at a hearth (takes time, see CookingStation)
    /// or instantly by the village cook for a small Groš fee per piece.
    /// </summary>
    public static class CookingService
    {
        public const int CookFeePerPiece = 1;

        // Phase 6: health potions brewed by the cook from medicinal herbs.
        public const int HerbsPerPotion = 3;
        public const int BrewFeePerPotion = 2;

        /// <summary>How many potions the player can afford to brew right now (herbs and Groš).</summary>
        public static int MaxBrewable(PlayerController player)
        {
            if (player == null) return 0;
            int byHerbs = player.PlayerResources.GetResource(ResourceType.Herb) / HerbsPerPotion;
            int byGros = BrewFeePerPotion > 0 ? player.PlayerResources.GetGros() / BrewFeePerPotion : byHerbs;
            return Mathf.Min(byHerbs, byGros);
        }

        /// <summary>The cook brews as many health potions as the player can afford (3 herbs + 2 Groš each).</summary>
        public static int BrewPotions()
        {
            var player = PlayerController.Instance;
            int amount = MaxBrewable(player);
            if (amount <= 0)
            {
                ScreenMessageUI.Show($"Za napitak treba {HerbsPerPotion} lekovite biljke i {BrewFeePerPotion} groša", 2f);
                return 0;
            }

            player.TrySpendResource(ResourceType.Herb, amount * HerbsPerPotion);
            player.TrySpendGros(amount * BrewFeePerPotion);
            player.AddResource(amount, ResourceType.HealthPotion);
            ScreenMessageUI.Show($"+{amount} {ResourceNames.GetDisplayName(ResourceType.HealthPotion)} (-{amount * BrewFeePerPotion} groša)", 2f);
            return amount;
        }

        /// <summary>The cook (Kuvarica) cooks everything she can afford right away.</summary>
        public static int CookAtCook(int feePerPiece = CookFeePerPiece)
        {
            var player = PlayerController.Instance;
            if (player == null) return 0;

            int raw = player.PlayerResources.GetResource(ResourceType.RawMeat);
            if (raw <= 0)
            {
                ScreenMessageUI.Show("Nemaš sirovog mesa", 1.5f);
                return 0;
            }

            int affordable = feePerPiece > 0 ? player.PlayerResources.GetGros() / feePerPiece : raw;
            int amount = Mathf.Min(raw, affordable);
            if (amount <= 0)
            {
                ScreenMessageUI.Show($"Kuvanje košta {feePerPiece} groš po komadu", 1.5f);
                return 0;
            }

            if (feePerPiece > 0) player.TrySpendGros(amount * feePerPiece);
            Cook(player, amount);
            ScreenMessageUI.Show($"Skuvano {amount} mesa (-{amount * feePerPiece} groša)", 1.8f);
            return amount;
        }

        /// <summary>Turns amount raw meat into cooked meat (no cost check besides the meat itself).</summary>
        public static bool Cook(PlayerController player, int amount)
        {
            if (player == null || amount <= 0) return false;
            if (!player.TrySpendResource(ResourceType.RawMeat, amount)) return false;
            player.AddResource(amount, ResourceType.CookedMeat);
            return true;
        }
    }
}
