using System;
using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Data.Economy
{
    public enum QuestObjective
    {
        [Tooltip("Bring resources to the elder (taken on turn-in).")]
        Deliver,
        [Tooltip("Kill entities whose EntitySO / object name matches Target (Wolf, Drekavac...).")]
        Kill,
        [Tooltip("Unlock dungeon level Amount (reach the exit of the level before it).")]
        UnlockDungeonLevel,
        [Tooltip("Reach player level Amount.")]
        ReachPlayerLevel
    }

    [Serializable]
    public class QuestDefinition
    {
        public string Title;
        [TextArea(2, 4)] public string[] Intro;
        public QuestObjective Objective;
        public ResourceType Resource;
        [Tooltip("Kill quests: EntitySO name (Wolf, Bear, Drekavac, Rusalka, Milosnica).")]
        public string Target;
        [Min(1)] public int Amount = 1;
        [Tooltip("Short objective text for the HUD tracker, e.g. 'Donesi drvo'.")]
        public string ObjectiveText;
        [TextArea(2, 3)] public string CompletionText;
        [Min(0)] public int RewardGros;
        [Min(0)] public int RewardXp;
    }

    /// <summary>
    /// The village elder's quest chain (Phase 3). Quests follow the natural progression: forest -> dungeon 1 -> 2 -> 3.
    /// The defaults below are used when no asset is assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "ElderQuests", menuName = "Economy/Quest Chain")]
    public class QuestChainSO : ScriptableObject
    {
        public string ElderName = "Starešina Radomir";

        [TextArea(2, 4)]
        public string[] AllDoneLines =
        {
            "Učinio si za selo više nego iko pre tebe.",
            "Kažu da tamnica ide još dublje... Kad budeš spreman, selo će te čekati."
        };

        public List<QuestDefinition> Quests = new List<QuestDefinition>
        {
            new QuestDefinition
            {
                Title = "Drva za zimu", Objective = QuestObjective.Deliver, Resource = ResourceType.Wood, Amount = 10,
                ObjectiveText = "Donesi drvo",
                Intro = new[] { "Dobro došao, putniče. Ja sam Radomir, starešina ovog sela.", "Zima je blizu, a ognjišta su prazna. Donesi mi 10 drva iz šume." },
                CompletionText = "Ognjišta će goreti. Hvala ti.", RewardGros = 15, RewardXp = 10
            },
            new QuestDefinition
            {
                Title = "Vukovi oko sela", Objective = QuestObjective.Kill, Target = "Wolf", Amount = 3,
                ObjectiveText = "Ubij vukove",
                Intro = new[] { "Vukovi su noćas odneli dve ovce.", "Ubij tri vuka. Drži štit gore - napadaju brzo." },
                CompletionText = "Stado je opet bezbedno.", RewardGros = 25, RewardXp = 15
            },
            new QuestDefinition
            {
                Title = "Koža za kovača", Objective = QuestObjective.Deliver, Resource = ResourceType.Hide, Amount = 5,
                ObjectiveText = "Donesi kožu",
                Intro = new[] { "Kovaču treba koža za kaiševe i oklope.", "Donesi mi 5 koža. Kovač će ti zauzvrat lakše ojačati opremu." },
                CompletionText = "Kovač će biti zadovoljan.", RewardGros = 20, RewardXp = 15
            },
            new QuestDefinition
            {
                Title = "Silazak u tamu", Objective = QuestObjective.UnlockDungeonLevel, Amount = 2,
                ObjectiveText = "Pređi prvi nivo tamnice",
                Intro = new[] { "Ispod brda je stara tamnica. Iz nje noću dopire vrisak Drekavca.", "Siđi i pronađi izlaz prvog nivoa. Pazi - Drekavac zasvetli pre nego što skoči." },
                CompletionText = "Vratio si se živ. Malo ko je to uspeo.", RewardGros = 40, RewardXp = 25
            },
            new QuestDefinition
            {
                Title = "Tišina u tamnici", Objective = QuestObjective.Kill, Target = "Drekavac", Amount = 5,
                ObjectiveText = "Ubij Drekavce",
                Intro = new[] { "Vrisak Drekavca ne da deci da spavaju.", "Ubij petoricu. Blokiraj ili izmakni kad zasvetle." },
                CompletionText = "Noćas će selo spavati mirno.", RewardGros = 50, RewardXp = 30
            },
            new QuestDefinition
            {
                Title = "Gvozdena volja", Objective = QuestObjective.Deliver, Resource = ResourceType.Iron, Amount = 8,
                ObjectiveText = "Donesi gvožđe",
                Intro = new[] { "Na drugom nivou tamnice ima gvožđa, ali i Rusalki.", "Njihove strele usporavaju - drži distancu i uzvrati lukom. Donesi mi 8 gvožđa." },
                CompletionText = "Od ovoga ćemo iskovati nove motike i mačeve.", RewardGros = 60, RewardXp = 35
            },
            new QuestDefinition
            {
                Title = "Vodene utvare", Objective = QuestObjective.Kill, Target = "Rusalka", Amount = 4,
                ObjectiveText = "Ubij Rusalke",
                Intro = new[] { "Rusalke mame naše ljude u dubinu.", "Ubij četiri Rusalke." },
                CompletionText = "Pesma iz dubine je utihnula.", RewardGros = 70, RewardXp = 40
            },
            new QuestDefinition
            {
                Title = "Zlato iz dubine", Objective = QuestObjective.Deliver, Resource = ResourceType.Gold, Amount = 5,
                ObjectiveText = "Donesi zlato",
                Intro = new[] { "Treći nivo krije zlato. Čuva ga Milosnica - lebdi i nikad ne sleće.", "Samo luk može da je dosegne. Donesi mi 5 zlata." },
                CompletionText = "Zlato za nove zvona i nove zidove. Selo ti duguje.", RewardGros = 100, RewardXp = 50
            },
            new QuestDefinition
            {
                Title = "Gospodarica neba", Objective = QuestObjective.Kill, Target = "Milosnica", Amount = 3,
                ObjectiveText = "Ubij Milosnice",
                Intro = new[] { "Milosnice se množe i sve češće izlaze iz tamnice.", "Ubij tri. Neka ti strele budu oštre." },
                CompletionText = "Ti si pravi junak ovog kraja.", RewardGros = 120, RewardXp = 60
            }
        };
    }
}
