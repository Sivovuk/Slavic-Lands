using System.Collections.Generic;
using System.IO;
using Data;
using Data.Economy;
using Data.Interaction;
using Data.Items;
using Data.Shop;
using Entities;
using Gameplay.Cooking;
using Gameplay.Quests;
using Gameplay.Resources;
using Gameplay.Upgrades;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// One-click, idempotent setup for Phase 3 (run with the Village scene open):
    ///  - items + prices: smith buys ores, the general store buys everything else and sells saplings, potions, arrows,
    ///  - food values (cooked meat 30%, potion 50%), upgrade + quest data assets on the Player prefab,
    ///  - smith / trader dialogues (trade, upgrade),
    ///  - village NPCs: elder (quests), cook + hearth, ambient villagers with small talk.
    /// NPCs that already exist (same name) are left alone, so it is safe to run again.
    /// </summary>
    public static class Phase3Setup
    {
        private const string ItemFolder = "Assets/Data/Items";
        private const string EconomyFolder = "Assets/Data/Economy";
        private const string DialogueFolder = "Assets/Data/Dialogue";
        private const string ShopMarketPath = "Assets/Data/Shop/Shop_Market.asset";
        private const string ShopSmithPath = "Assets/Data/Shop/Shop_Blacksmith.asset";
        private const string ItemDatabasePath = "Assets/Data/Items/ItemDatabase.asset";
        private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
        private const string PlayerSOPath = "Assets/Data/Resource/Player/Player.asset";
        private const string VillagerPrefabPath = "Assets/Prefabs/Village/Villager.prefab";

        [MenuItem("Slavic Lands/Setup Phase 3", priority = 2)]
        public static void RunSetup()
        {
            var items = SetupItems();
            SetupShops(items);
            SetupFoods();
            var upgrades = GetOrCreate<EquipmentUpgradeSO>($"{EconomyFolder}/EquipmentUpgrades.asset");
            var quests = GetOrCreate<QuestChainSO>($"{EconomyFolder}/ElderQuests.asset");
            SetupPlayerPrefab(upgrades, quests);
            var smithDialogue = CreateSmithDialogue();
            var traderDialogue = CreateTraderDialogue();

            AssetDatabase.SaveAssets();
            SetupScene(smithDialogue, traderDialogue, quests);
            Debug.Log("[Slavic Lands] Phase 3 setup complete. Save the scene (Ctrl+S) and move the new NPCs where you like.");
        }

        // --- ITEMS ---

        private static Dictionary<ResourceType, ItemSO> SetupItems()
        {
            var defs = new (ResourceType type, string file, string name, string desc, int buy, int sell)[]
            {
                (ResourceType.Wood, "Item_Wood", "Drvo", "Generičko drvo iz šume.", 3, 1),
                (ResourceType.Stone, "Item_Stone", "Kamen", "Kamen iz stena.", 3, 1),
                (ResourceType.Coal, "Item_Coal", "Ugalj", "Gorivo za kovačnicu.", 5, 2),
                (ResourceType.Iron, "Item_IronOre", "Gvožđe", "Gvozdena ruda iz tamnice.", 12, 5),
                (ResourceType.Gold, "Item_GoldOre", "Zlato", "Zlatna ruda sa trećeg nivoa.", 30, 12),
                (ResourceType.Crystal, "Item_Crystal", "Kristal", "Redak kristal iz dubina.", 60, 25),
                (ResourceType.Hide, "Item_Hide", "Koža", "Životinjska koža.", 8, 3),
                (ResourceType.RawMeat, "Item_RawMeat", "Sirovo meso", "Vraća ~10% HP. Skuvaj ga za više.", 4, 2),
                (ResourceType.CookedMeat, "Item_CookedMeat", "Kuvano meso", "Vraća ~30% HP.", 8, 3),
                (ResourceType.Feathers, "Item_Feathers", "Perje", "Perje za strele.", 3, 1),
                (ResourceType.Sapling, "Item_Sapling", "Mladica", "Posadi je (V) i izrašće drvo.", 6, 2),
                (ResourceType.Arrows, "Item_Arrows", "Strela", "Municija za luk.", 2, 0),
                (ResourceType.HealthPotion, "Item_HealthPotion", "Napitak zdravlja", "Vraća ~50% HP.", 15, 5),
            };

            var result = new Dictionary<ResourceType, ItemSO>();
            foreach (var d in defs)
            {
                string path = $"{ItemFolder}/{d.file}.asset";
                var item = GetOrCreate<ItemSO>(path);
                var so = new SerializedObject(item);
                so.FindProperty("_itemId").stringValue = d.file;
                so.FindProperty("_itemName").stringValue = d.name;
                so.FindProperty("_description").stringValue = d.desc;
                so.FindProperty("_category").enumValueIndex = (int)(d.type is ResourceType.RawMeat or ResourceType.CookedMeat or ResourceType.HealthPotion
                    ? ItemCategory.Consumable
                    : ItemCategory.RawResource);
                so.FindProperty("_buyPrice").intValue = d.buy;
                so.FindProperty("_sellPrice").intValue = d.sell;
                so.FindProperty("_isRawResource").boolValue = true;
                so.FindProperty("_resourceType").intValue = (int)d.type;
                so.ApplyModifiedPropertiesWithoutUndo();
                result[d.type] = item;
            }

            var db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db != null)
            {
                foreach (var item in result.Values) db.RegisterItem(item);
                EditorUtility.SetDirty(db);
            }

            return result;
        }

        // --- SHOPS ---

        private static void SetupShops(Dictionary<ResourceType, ItemSO> items)
        {
            // Smith: buys ores (and stone). Upgrades are in their own window.
            var smith = GetOrCreate<ShopSO>(ShopSmithPath);
            WriteShop(smith, "Kovačnica", ShopType.Blacksmith,
                "Otkupljujem rude. Za opremu pričaj sa mnom (Unapredi opremu).",
                new[]
                {
                    Sell(items[ResourceType.Stone]), Sell(items[ResourceType.Coal]), Sell(items[ResourceType.Iron]),
                    Sell(items[ResourceType.Gold]), Sell(items[ResourceType.Crystal])
                });

            // General store: sells saplings, potions, arrows; buys everything else.
            var market = GetOrCreate<ShopSO>(ShopMarketPath);
            WriteShop(market, "Trgovac", ShopType.General,
                "Mladice, napici, strele - sve što treba putniku. Otkupljujem meso, kožu, drvo i perje.",
                new[]
                {
                    Buy(items[ResourceType.Sapling]), Buy(items[ResourceType.HealthPotion]), Buy(items[ResourceType.Arrows]),
                    Sell(items[ResourceType.RawMeat]), Sell(items[ResourceType.CookedMeat]), Sell(items[ResourceType.Hide]),
                    Sell(items[ResourceType.Wood]), Sell(items[ResourceType.Feathers])
                });
        }

        private static (ItemSO item, bool buy, bool sell) Buy(ItemSO item) => (item, true, false);
        private static (ItemSO item, bool buy, bool sell) Sell(ItemSO item) => (item, false, true);

        private static void WriteShop(ShopSO shop, string title, ShopType type, string greeting, (ItemSO item, bool buy, bool sell)[] entries)
        {
            var so = new SerializedObject(shop);
            so.FindProperty("_shopTitle").stringValue = title;
            so.FindProperty("_shopType").enumValueIndex = (int)type;
            so.FindProperty("_greetingMessage").stringValue = greeting;
            so.FindProperty("_supportsCrafting").boolValue = false;
            so.FindProperty("_craftingRecipes").ClearArray();

            var list = so.FindProperty("_items");
            list.ClearArray();
            for (int i = 0; i < entries.Length; i++)
            {
                list.InsertArrayElementAtIndex(i);
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Item").objectReferenceValue = entries[i].item;
                e.FindPropertyRelative("OverridePrices").boolValue = false; // prices come from the ItemSO
                e.FindPropertyRelative("BuyPrice").intValue = entries[i].item.BuyPrice;
                e.FindPropertyRelative("SellPrice").intValue = entries[i].item.SellPrice;
                e.FindPropertyRelative("CanBuy").boolValue = entries[i].buy;
                e.FindPropertyRelative("CanSell").boolValue = entries[i].sell;
                e.FindPropertyRelative("IsUnlimited").boolValue = true;
                e.FindPropertyRelative("Stock").intValue = 99;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- PLAYER ---

        private static void SetupFoods()
        {
            var playerSO = AssetDatabase.LoadAssetAtPath<PlayerSO>(PlayerSOPath);
            if (playerSO == null) return;

            EnsureFood(playerSO, ResourceType.RawMeat, 0.10f);
            EnsureFood(playerSO, ResourceType.CookedMeat, 0.30f);
            EnsureFood(playerSO, ResourceType.HealthPotion, 0.50f);
            EditorUtility.SetDirty(playerSO);
        }

        private static void EnsureFood(PlayerSO playerSO, ResourceType type, float heal)
        {
            playerSO.Foods ??= new List<FoodEntry>();
            if (playerSO.Foods.Exists(f => f.ResourceType == type)) return;
            playerSO.Foods.Add(new FoodEntry { ResourceType = type, HealPercent = heal });
        }

        private static void SetupPlayerPrefab(EquipmentUpgradeSO upgrades, QuestChainSO quests)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null) return;

            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                // (no ?? here: GetComponent returns a fake-null object in the editor)
                if (!root.TryGetComponent(out EquipmentUpgrades up)) up = root.AddComponent<EquipmentUpgrades>();
                up.Config = upgrades;
                if (!root.TryGetComponent(out QuestManager qm)) qm = root.AddComponent<QuestManager>();
                qm.Chain = quests;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // --- DIALOGUES ---

        private static DialogueDataSO CreateSmithDialogue()
        {
            var d = GetOrCreate<DialogueDataSO>($"{DialogueFolder}/DialogueSmith.asset", out bool created);
            if (!created) return d;

            d.Sentences = new[]
            {
                "Vatra je vruća, gvožđe meko. Šta ti treba?",
                "Otkupljujem rude. Donesi mi materijal i ojačaću ti oružje, alat i oklop."
            };
            d.Responses = new List<DialogueResponse>
            {
                new DialogueResponse { Text = "Da trgujemo.", Action = DialogueResponseAction.OpenShop },
                new DialogueResponse { Text = "Unapredi mi opremu.", Action = DialogueResponseAction.OpenUpgrades },
                new DialogueResponse { Text = "Ništa, hvala.", Action = DialogueResponseAction.EndDialogue }
            };
            EditorUtility.SetDirty(d);
            return d;
        }

        private static DialogueDataSO CreateTraderDialogue()
        {
            var d = GetOrCreate<DialogueDataSO>($"{DialogueFolder}/DialogueTrader.asset", out bool created);
            if (!created) return d;

            d.Sentences = new[]
            {
                "Svrati, putniče! Mladice, napici, strele...",
                "A otkupljujem meso, kožu, drvo i perje - po poštenoj ceni."
            };
            d.Responses = new List<DialogueResponse>
            {
                new DialogueResponse { Text = "Da vidim robu.", Action = DialogueResponseAction.OpenShop },
                new DialogueResponse { Text = "Možda kasnije.", Action = DialogueResponseAction.EndDialogue }
            };
            EditorUtility.SetDirty(d);
            return d;
        }

        // --- SCENE ---

        private struct VillagerDef
        {
            public string Name;
            public AmbientVillager.Gender Gender;
            public AmbientVillager.Activity Activity;
            public float OffsetX;
            public string[] Lines;
        }

        private static readonly VillagerDef[] Villagers =
        {
            new VillagerDef { Name = "Drvoseča Mladen", Gender = AmbientVillager.Gender.Man, Activity = AmbientVillager.Activity.Cutting, OffsetX = -14f,
                Lines = new[] { "Bor daje najviše drva, ali raste duboko u šumi.", "Seci pažljivo - mladice posadi, šuma se sama ne vraća.", "Vukovi vrebaju kod velikih stabala." } },
            new VillagerDef { Name = "Rudar Stojan", Gender = AmbientVillager.Gender.Man, Activity = AmbientVillager.Activity.Mining, OffsetX = -10f,
                Lines = new[] { "Na prvom nivou tamnice ima kamena i uglja.", "Gvožđe je tek na drugom nivou. Tamo pevaju Rusalke...", "Kamen se polako vraća u stenu - strpljenja." } },
            new VillagerDef { Name = "Kalfa Dušan", Gender = AmbientVillager.Gender.Man, Activity = AmbientVillager.Activity.Smithing, OffsetX = 3f,
                Lines = new[] { "Majstor kaže: koža i drvo za prvi nivo, gvožđe i ugalj za drugi.", "Za najbolju opremu treba zlato i kristali iz dubina.", "Oklop ne štiti od gluposti, ali od Drekavca pomaže." } },
            new VillagerDef { Name = "Glasnik Bora", Gender = AmbientVillager.Gender.Man, Activity = AmbientVillager.Activity.Run, OffsetX = 0f,
                Lines = new[] { "Nemam vremena, starešina me čeka!", "Čuo sam da Milosnica nikad ne sleće na zemlju!", "Ako ti stamina padne na nulu, štit puca!" } },
            new VillagerDef { Name = "Vesna", Gender = AmbientVillager.Gender.Woman, Activity = AmbientVillager.Activity.Talking, OffsetX = 16f,
                Lines = new[] { "Kažu da Drekavac zasvetli pre nego što skoči.", "Rusalka te uspori - ne stoj na mestu!", "Starešina traži hrabre ljude." } },
            new VillagerDef { Name = "Jelena", Gender = AmbientVillager.Gender.Woman, Activity = AmbientVillager.Activity.Wander, OffsetX = 18.5f,
                Lines = new[] { "Trgovac prodaje napitke - nisu jeftini, ali spasavaju život.", "Ako pogineš, tvoje stvari ostaju tamo gde si pao." } },
            new VillagerDef { Name = "Stana", Gender = AmbientVillager.Gender.Woman, Activity = AmbientVillager.Activity.Cooking, OffsetX = 12.5f,
                Lines = new[] { "Kuvano meso te bolje okrepi nego sirovo.", "Ognjište je svima otvoreno, samo pričekaj da se meso ispeče." } },
        };

        private static void SetupScene(DialogueDataSO smithDialogue, DialogueDataSO traderDialogue, QuestChainSO quests)
        {
            var triggers = Object.FindObjectsByType<NPCDialogueTrigger>(FindObjectsInactive.Include);
            if (triggers.Length == 0)
            {
                Debug.LogWarning("[Slavic Lands] No NPCs found - open the Village scene and run Setup Phase 3 again for the scene part.");
                return;
            }

            // Smith / trader dialogues
            Vector3 anchor = triggers[0].transform.position;
            foreach (var t in triggers)
            {
                if (t.ShopData == null) continue;
                var so = new SerializedObject(t);
                if (t.ShopData.ShopType == ShopType.Blacksmith)
                    so.FindProperty("_dialogueData").objectReferenceValue = smithDialogue;
                else
                {
                    so.FindProperty("_dialogueData").objectReferenceValue = traderDialogue;
                    anchor = t.transform.position;
                }
                so.ApplyModifiedProperties();
            }

            var villagerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VillagerPrefabPath);
            if (villagerPrefab == null)
            {
                Debug.LogWarning($"[Slavic Lands] {VillagerPrefabPath} not found - NPCs not created.");
                return;
            }

            var existing = new HashSet<string>();
            foreach (var t in triggers) existing.Add(t.gameObject.name);

            var parent = GameObject.Find("Village NPCs (Phase 3)");
            if (parent == null)
            {
                parent = new GameObject("Village NPCs (Phase 3)");
                Undo.RegisterCreatedObjectUndo(parent, "Phase 3 NPCs");
            }

            // Elder (quests)
            string elderName = quests != null ? quests.ElderName : "Starešina Radomir";
            if (!existing.Contains(elderName))
            {
                var elder = SpawnNpc(villagerPrefab, parent.transform, elderName, anchor + new Vector3(6f, 0f, 0f));
                elder.AddComponent<QuestGiver>();
                AddNameLabel(elder, elderName, new Color(1f, 0.85f, 0.4f));
                TintSprites(elder, new Color(0.85f, 0.85f, 1f));
            }

            // Cook + hearth
            if (!existing.Contains("Kuvarica Mila"))
            {
                var cook = SpawnNpc(villagerPrefab, parent.transform, "Kuvarica Mila", anchor + new Vector3(9f, 0f, 0f));
                cook.AddComponent<CookNPC>();
                AddNameLabel(cook, "Kuvarica Mila", new Color(1f, 0.85f, 0.4f));
                TintSprites(cook, new Color(1f, 0.85f, 0.9f));
                if (cook.TryGetComponent(out NPCMovement wander)) wander.enabled = false;
            }

            if (Object.FindAnyObjectByType<CookingStation>() == null)
            {
                var hearth = new GameObject("Ognjište");
                hearth.transform.SetParent(parent.transform, true);
                hearth.transform.position = anchor + new Vector3(11f, -1f, 0f);
                var box = hearth.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(2.5f, 2f);
                box.offset = new Vector2(0f, 1f);
                hearth.AddComponent<CookingStation>();
                Undo.RegisterCreatedObjectUndo(hearth, "Hearth");
            }

            // Ambient villagers
            foreach (var def in Villagers)
            {
                if (existing.Contains(def.Name)) continue;

                var go = SpawnNpc(villagerPrefab, parent.transform, def.Name, anchor + new Vector3(def.OffsetX, 0f, 0f));
                var ambient = go.AddComponent<AmbientVillager>();
                ambient.DisplayName = def.Name;
                ambient.VillagerGender = def.Gender;
                ambient.CurrentActivity = def.Activity;
                ambient.SmallTalk = def.Lines;
                if (def.Gender == AmbientVillager.Gender.Woman)
                    TintSprites(go, new Color(1f, 0.85f, 0.9f));
            }

            EditorSceneManager.MarkSceneDirty(parent.scene);
        }

        private static GameObject SpawnNpc(GameObject prefab, Transform parent, string npcName, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.name = npcName;

            if (go.TryGetComponent(out NPCDialogueTrigger trigger))
            {
                var so = new SerializedObject(trigger);
                so.FindProperty("_npcName").stringValue = npcName;
                so.FindProperty("_dialogueData").objectReferenceValue = null;
                so.FindProperty("_shopData").objectReferenceValue = null;
                so.ApplyModifiedProperties();
            }

            Undo.RegisterCreatedObjectUndo(go, $"Create {npcName}");
            return go;
        }

        private static void AddNameLabel(GameObject npc, string text, Color color)
        {
            var sr = npc.GetComponentInChildren<SpriteRenderer>();
            float top = sr != null ? sr.bounds.max.y - npc.transform.position.y : 1f;

            var label = new GameObject("NameLabel").AddComponent<TextMeshPro>();
            label.transform.SetParent(npc.transform, false);
            label.transform.localPosition = new Vector3(0f, top + 0.35f, 0f);
            label.fontSize = 2.2f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(5f, 1f);
            label.color = color;
            label.text = text;
            label.GetComponent<MeshRenderer>().sortingOrder = 20;
        }

        private static void TintSprites(GameObject npc, Color color)
        {
            foreach (var sr in npc.GetComponentsInChildren<SpriteRenderer>(true))
                sr.color = color;
        }

        // --- HELPERS ---

        private static T GetOrCreate<T>(string path) where T : ScriptableObject => GetOrCreate<T>(path, out _);

        private static T GetOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (!created) return asset;

            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
