using System;
using Data.Economy;
using Entities;
using Gameplay.Dungeon;
using Gameplay.Player;
using Gameplay.Resources;
using SaveSystem;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Quests
{
    /// <summary>
    /// Tracks the village elder's quest chain (one quest at a time, in order). Lives on the player and is saved
    /// with the player save. Quests reward Groš and XP.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] private QuestChainSO _chain;

        private PlayerController _player;
        private int _index;
        private bool _active;
        private int _progress;

        public static QuestManager Instance { get; private set; }

        public bool IsLoaded { get; private set; }

        public QuestChainSO Chain
        {
            get
            {
                if (_chain == null) _chain = ScriptableObject.CreateInstance<QuestChainSO>();
                return _chain;
            }
            set => _chain = value;
        }

        public event Action OnQuestChanged;

        public bool AllDone => _index >= Chain.Quests.Count;
        public bool HasActiveQuest => _active && !AllDone;
        public QuestDefinition Current => AllDone ? null : Chain.Quests[_index];
        public int CurrentIndex => _index;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable() => EntityBase.AnyDied += HandleEntityDied;
        private void OnDisable() => EntityBase.AnyDied -= HandleEntityDied;

        private void Start()
        {
            // No save (new game): mark as loaded so the first save writes quest data.
            IsLoaded = true;
        }

        // --- PROGRESS ---

        /// <summary>Current progress towards the active quest's Amount.</summary>
        public int GetProgress()
        {
            var quest = Current;
            if (quest == null) return 0;

            switch (quest.Objective)
            {
                case QuestObjective.Deliver:
                    return _player != null && _player.PlayerResources != null
                        ? Mathf.Min(quest.Amount, _player.PlayerResources.GetResource(quest.Resource))
                        : 0;
                case QuestObjective.Kill:
                    return Mathf.Min(quest.Amount, _progress);
                case QuestObjective.UnlockDungeonLevel:
                    return DungeonManager.Instance != null && DungeonManager.Instance.UnlockedLevel >= quest.Amount ? quest.Amount : 0;
                case QuestObjective.ReachPlayerLevel:
                    return _player != null ? Mathf.Min(quest.Amount, _player.PlayerProfile.PlayerLevelData.CurrentLevel) : 0;
                default:
                    return 0;
            }
        }

        public bool IsCurrentComplete => HasActiveQuest && GetProgress() >= Current.Amount;

        /// <summary>HUD line, e.g. "Donesi drvo 4/10" (empty when nothing is active).</summary>
        public string GetTrackerText()
        {
            if (!HasActiveQuest) return string.Empty;
            var quest = Current;
            string objective = string.IsNullOrEmpty(quest.ObjectiveText) ? quest.Title : quest.ObjectiveText;
            string line = quest.Objective == QuestObjective.UnlockDungeonLevel
                ? objective
                : $"{objective} {GetProgress()}/{quest.Amount}";
            string done = IsCurrentComplete ? $"\n<color=#7CFC7C>Vrati se kod: {Chain.ElderName}</color>" : string.Empty;
            return $"<b>{quest.Title}</b>\n{line}{done}";
        }

        private void HandleEntityDied(EntityBase entity)
        {
            if (!HasActiveQuest || entity == null) return;
            var quest = Current;
            if (quest.Objective != QuestObjective.Kill) return;
            if (!string.Equals(entity.KindName, quest.Target, StringComparison.OrdinalIgnoreCase)) return;
            if (_progress >= quest.Amount) return;

            _progress++;
            if (_progress >= quest.Amount)
                ScreenMessageUI.Show($"Zadatak ispunjen: {quest.Title}\nVrati se kod: {Chain.ElderName}", 2.5f);
            OnQuestChanged?.Invoke();
            _player?.SavePlayer();
        }

        // --- ACTIONS (called from the elder's dialogue) ---

        public void Accept()
        {
            if (AllDone || _active) return;
            _active = true;
            _progress = 0;
            ScreenMessageUI.Show($"Novi zadatak: {Current.Title}", 2f);
            OnQuestChanged?.Invoke();
            _player?.SavePlayer();
        }

        /// <summary>Gives the reward and moves to the next quest. Deliver quests take the resources.</summary>
        public bool TryTurnIn(out string message)
        {
            message = string.Empty;
            if (!IsCurrentComplete) return false;

            var quest = Current;
            if (quest.Objective == QuestObjective.Deliver && !_player.TrySpendResource(quest.Resource, quest.Amount))
            {
                message = $"Nemaš dovoljno: {ResourceNames.GetDisplayName(quest.Resource)}.";
                return false;
            }

            if (quest.RewardGros > 0) _player.PlayerResources.AddGros(quest.RewardGros);
            if (quest.RewardXp > 0) _player.PlayerProfile.PlayerLevelData.AddXp(quest.RewardXp);

            message = $"Nagrada: {quest.RewardGros} groša, {quest.RewardXp} XP";
            ScreenMessageUI.Show($"Zadatak završen: {quest.Title}\n{message}", 2.5f);

            _index++;
            _active = false;
            _progress = 0;
            OnQuestChanged?.Invoke();
            _player.SavePlayer();
            return true;
        }

        /// <summary>Cheat panel: accepts the current quest if needed and fulfils its objective; the elder still gives the reward.</summary>
        public void CompleteCurrentObjective()
        {
            if (AllDone) return;
            if (!_active) Accept();

            var quest = Current;
            switch (quest.Objective)
            {
                case QuestObjective.Deliver:
                    int missing = quest.Amount - _player.PlayerResources.GetResource(quest.Resource);
                    if (missing > 0) _player.PlayerResources.AddResource(missing, quest.Resource);
                    break;
                case QuestObjective.Kill:
                    _progress = quest.Amount;
                    break;
                case QuestObjective.UnlockDungeonLevel:
                    if (DungeonManager.Instance != null && DungeonManager.Instance.UnlockedLevel < quest.Amount)
                        DungeonManager.Instance.LoadProgress(quest.Amount);
                    break;
                case QuestObjective.ReachPlayerLevel:
                    var level = _player.PlayerProfile.PlayerLevelData;
                    while (level.CurrentLevel < quest.Amount && level.CurrentLevel < level.MaxLevel)
                        level.AddXp(level.XpToNextLevel - level.CurrentXp);
                    break;
            }

            OnQuestChanged?.Invoke();
            _player.SavePlayer();
        }

        // --- SAVE ---

        public QuestSaveData ToSaveData() => new QuestSaveData { CurrentIndex = _index, Active = _active, Progress = _progress };

        public void LoadFromSaveData(QuestSaveData data)
        {
            if (data != null)
            {
                _index = Mathf.Clamp(data.CurrentIndex, 0, Chain.Quests.Count);
                _active = data.Active && !AllDone;
                _progress = Mathf.Max(0, data.Progress);
            }

            IsLoaded = true;
            OnQuestChanged?.Invoke();
        }
    }
}
