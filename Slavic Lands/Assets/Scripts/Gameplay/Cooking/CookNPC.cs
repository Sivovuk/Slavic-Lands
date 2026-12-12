using Data.Interaction;
using Gameplay.Player;
using Gameplay.Resources;
using UnityEngine;

namespace Gameplay.Cooking
{
    /// <summary>
    /// The village cook (Kuvarica). Put next to NPCDialogueTrigger: offers to cook all raw meat instantly for a fee.
    /// </summary>
    public class CookNPC : MonoBehaviour, IDialogueProvider
    {
        [SerializeField, Min(0)] private int _feePerPiece = CookingService.CookFeePerPiece;

        [TextArea(2, 3)]
        [SerializeField] private string[] _smallTalk =
        {
            "Sirovo meso jedva da te okrepi. Kuvano vredi triput više!",
            "Ognjište je tu pored - možeš i sam da kuvaš, samo budi strpljiv.",
            "Donesi mi lekovitog bilja iz šume i skuvaću ti napitak. Po kiši bilje brže raste.",
            "Noću se ne šetaj šumom bez kuvanog mesa u torbi - zveri tada ne praštaju."
        };

        public DialogueDataSO BuildDialogue()
        {
            var player = PlayerController.Instance;
            int raw = player != null ? player.PlayerResources.GetResource(ResourceType.RawMeat) : 0;
            string tip = _smallTalk != null && _smallTalk.Length > 0 ? _smallTalk[Random.Range(0, _smallTalk.Length)] : "Gladan si?";

            int herbs = player != null ? player.PlayerResources.GetResource(ResourceType.Herb) : 0;
            int potions = CookingService.MaxBrewable(player);

            if (raw <= 0 && herbs < CookingService.HerbsPerPotion)
                return DialogueDataSO.CreateRuntime(tip,
                    $"Donesi mi sirovog mesa i skuvaću ti ga. Za napitak zdravlja treba mi {CookingService.HerbsPerPotion} lekovite biljke.");

            string offer = raw > 0 ? $"Imaš {raw} komada sirovog mesa ({_feePerPiece} groš po komadu)." : "Nemaš mesa za kuvanje.";
            if (herbs > 0)
                offer += $" Imaš i {herbs} lekovitog bilja - napitak je {CookingService.HerbsPerPotion} biljke + {CookingService.BrewFeePerPotion} groša.";

            var data = DialogueDataSO.CreateRuntime(tip, offer);
            if (raw > 0)
                data.AddResponse($"Skuvaj meso ({raw * _feePerPiece} groša)", DialogueResponseAction.Custom,
                    () => CookingService.CookAtCook(_feePerPiece));
            if (potions > 0)
                data.AddResponse($"Napravi napitke (x{potions})", DialogueResponseAction.Custom,
                    () => CookingService.BrewPotions());
            data.AddResponse("Ne, hvala.", DialogueResponseAction.EndDialogue);
            return data;
        }
    }
}
