# Sklonjeno za kasnije faze

Ovi fajlovi su napisani u prvoj verziji Faze 4, pre novog plana. Stoje van Unity projekta da se ne bi kompajlirali.
Kad dođe njihova faza, vrate se u `Slavic Lands/Assets/Scripts` i dodaju se veze opisane ispod.

- `Faza9_Inventar/` - InventoryUI (taster I)
- `Backlog_Kovceg/` - PlayerStorage, StorageChest, StorageUI

## Faza 9 - veze

- ResourceType: `Trophy = 16`, `DragonScale = 17` (+ imena "Trofej", "Zmajeva krljušt"), itemi i otkup kod trgovca.
- PlayerExtraInput: akcija `<Keyboard>/i` -> `UI.Runtime.InventoryUI.Toggle()`.
- ResourceNames (koristi ga InventoryUI):
```csharp
        /// <summary>Every resource the player can actually hold, in UI order (inventory, storage chest).</summary>
        public static readonly ResourceType[] Displayable =
        {
            ResourceType.Gros, ResourceType.Wood, ResourceType.Stone, ResourceType.Coal, ResourceType.Iron,
            ResourceType.Gold, ResourceType.Crystal, ResourceType.Hide, ResourceType.Feathers, ResourceType.RawMeat,
            ResourceType.CookedMeat, ResourceType.Herb, ResourceType.HealthPotion, ResourceType.Arrows,
            ResourceType.Sapling, ResourceType.Trophy, ResourceType.DragonScale
        };

        /// <summary>Placeholder icon colour per resource (until real item icons exist).</summary>
        public static UnityEngine.Color GetColor(ResourceType type) => type switch
        {
            ResourceType.Wood => new UnityEngine.Color(0.55f, 0.36f, 0.18f),
            ResourceType.Stone => new UnityEngine.Color(0.6f, 0.6f, 0.6f),
            ResourceType.Hide => new UnityEngine.Color(0.7f, 0.5f, 0.3f),
            ResourceType.Coal => new UnityEngine.Color(0.15f, 0.15f, 0.15f),
            ResourceType.Iron => new UnityEngine.Color(0.65f, 0.55f, 0.5f),
            ResourceType.Gold => new UnityEngine.Color(1f, 0.82f, 0.2f),
            ResourceType.Crystal => new UnityEngine.Color(0.5f, 0.9f, 1f),
            ResourceType.RawMeat => new UnityEngine.Color(0.85f, 0.3f, 0.3f),
            ResourceType.Feathers => new UnityEngine.Color(0.95f, 0.95f, 0.9f),
            ResourceType.Arrows => new UnityEngine.Color(0.8f, 0.7f, 0.5f),
            ResourceType.Sapling => new UnityEngine.Color(0.35f, 0.75f, 0.3f),
            ResourceType.Gros => new UnityEngine.Color(0.85f, 0.7f, 0.35f),
            ResourceType.CookedMeat => new UnityEngine.Color(0.65f, 0.35f, 0.15f),
            ResourceType.HealthPotion => new UnityEngine.Color(0.9f, 0.15f, 0.3f),
            ResourceType.Herb => new UnityEngine.Color(0.3f, 0.85f, 0.45f),
            ResourceType.Trophy => new UnityEngine.Color(0.85f, 0.6f, 0.95f),
            ResourceType.DragonScale => new UnityEngine.Color(0.2f, 0.75f, 0.5f),
            _ => UnityEngine.Color.white
        };
```
- ResourceSO loot:
```csharp
        // --- RANDOM LOOT (Phase 4) ---

        [Header("Random loot (Phase 4)")]
        [Tooltip("Rolled on death on top of the fixed drops: ores, crystals, rare trophies...")]
        public List<LootEntry> LootTable = new List<LootEntry>();

        /// <summary>Rolls the loot table. Each entry is rolled independently.</summary>
        public List<ResourceData> RollLoot()
        {
            var result = new List<ResourceData>();
            if (LootTable == null) return result;

            foreach (var entry in LootTable)
            {
                if (entry == null || Random.value > entry.Chance) continue;
                int amount = Random.Range(Mathf.Max(1, entry.Min), Mathf.Max(entry.Min, entry.Max) + 1);
                if (amount > 0) result.Add(new ResourceData { ResourceType = entry.ResourceType, DropAmount = amount });
            }

            return result;
        }


    /// <summary>A chance-based drop (Phase 4 loot).</summary>
    [System.Serializable]
    public class LootEntry
    {
        public ResourceType ResourceType;
        [Range(0f, 1f)] public float Chance = 0.25f;
        [Min(1)] public int Min = 1;
        [Min(1)] public int Max = 1;
    }

```
- EntityBase.GiveRewardsToPlayer, pre XP-a:
```csharp
            // Phase 4: random loot (ores, crystals, rare trophies) - shown on screen.
            var loot = ResourceData.RollLoot();
            if (loot.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var drop in loot)
                {
                    player.AddResource(drop.DropAmount, drop.ResourceType);
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append($"+{drop.DropAmount} {ResourceNames.GetDisplayName(drop.ResourceType)}");
                }
                UI.Runtime.ScreenMessageUI.Show(sb.ToString(), 1.5f);
            }

```
- Predlog loot tabela (mob: resurs šansa min-max): Drekavac ugalj .25 1-2, kamen .3; Rusalka gvožđe .25; Milosnica zlato .2, perje .5;
  Nežit gvožđe .3, ugalj .3; Talason gvožđe .35, zlato .15; Psoglav zlato .25, koža .4; Vampir kristal .15, zlato .3;
  Todorac kristal .2, gvožđe .4; Leši kristal .25, zlato .35; Ala kristal .3, perje .6; trofej 3-15% kod svih.
  Patuljak sigurno: zlato 4-6, gvožđe 5-8, kristal 1-2, trofej 1. Zmaj sigurno: krljušt 2-3, kristal 3-5, zlato 8-12, trofej 1-2.

## Backlog - kovčeg

- PlayerController.EnsurePhase1Components: `EnsureComponent<Gameplay.Storage.PlayerStorage>();`, load iz `saveData.Storage`, save u `saveData.Storage` (čuvati podatke iz save-a dok PlayerStorage.IsLoaded nije true).
- PlayerProfileSaveData: `public List<ResourceSaveData> Storage = new();` (nova verzija šeme).
- StorageUI koristi ResourceNames.Displayable / GetColor iz Faze 9 iznad.
