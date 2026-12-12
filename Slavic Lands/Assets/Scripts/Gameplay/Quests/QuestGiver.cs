using System.Collections.Generic;
using Data.Economy;
using Data.Interaction;
using Gameplay.Interaction;
using UnityEngine;

namespace Gameplay.Quests
{
    /// <summary>
    /// The village elder (Starešina). Put next to NPCDialogueTrigger: E builds a dialogue from the quest state -
    /// offer the next quest, report progress, or take the finished quest and pay the reward.
    /// </summary>
    public class QuestGiver : MonoBehaviour, IDialogueProvider
    {
        [TextArea(2, 3)]
        [SerializeField] private string[] _idleLines =
        {
            "Šuma hrani, ali i ubija. Ne idi bez hrane.",
            "Kovač može da ti ojača oružje i oklop, ako mu doneseš materijal."
        };

        public DialogueDataSO BuildDialogue()
        {
            var quests = QuestManager.Instance;
            if (quests == null) return null;

            var chain = quests.Chain;
            if (quests.AllDone)
                return DialogueDataSO.CreateRuntime(chain.AllDoneLines);

            var quest = quests.Current;

            if (!quests.HasActiveQuest)
            {
                var offer = DialogueDataSO.CreateRuntime(WithTitle(quest));
                offer.AddResponse("Prihvatam.", DialogueResponseAction.Custom, () =>
                {
                    quests.Accept();
                    DialogueManager.Instance?.ContinueWith(DialogueDataSO.CreateRuntime("Neka te bogovi čuvaju."));
                });
                offer.AddResponse("Ne sada.", DialogueResponseAction.EndDialogue);
                return offer;
            }

            if (quests.IsCurrentComplete)
            {
                var done = DialogueDataSO.CreateRuntime(
                    quest.Objective == QuestObjective.Deliver ? "Vidim da si doneo šta sam tražio." : "Čujem da si uspeo.");
                done.AddResponse("Evo, završeno je.", DialogueResponseAction.Custom, () =>
                {
                    if (quests.TryTurnIn(out var reward))
                    {
                        string text = string.IsNullOrEmpty(quest.CompletionText) ? "Hvala ti." : quest.CompletionText;
                        DialogueManager.Instance?.ContinueWith(DialogueDataSO.CreateRuntime(text, reward));
                    }
                    else
                    {
                        DialogueManager.Instance?.ContinueWith(DialogueDataSO.CreateRuntime(reward));
                    }
                });
                return done;
            }

            // In progress: progress + a random tip.
            string progress = quest.Objective == QuestObjective.UnlockDungeonLevel
                ? $"\"{quest.Title}\" još nije gotov."
                : $"\"{quest.Title}\" - {quests.GetProgress()}/{quest.Amount}.";
            var lines = new List<string> { progress };
            if (_idleLines != null && _idleLines.Length > 0)
                lines.Add(_idleLines[Random.Range(0, _idleLines.Length)]);
            return DialogueDataSO.CreateRuntime(lines.ToArray());
        }

        private static string[] WithTitle(QuestDefinition quest)
        {
            var lines = new List<string>();
            if (quest.Intro != null) lines.AddRange(quest.Intro);
            lines.Add($"Zadatak: {quest.Title}\nNagrada: {quest.RewardGros} groša, {quest.RewardXp} XP");
            return lines.ToArray();
        }
    }
}
