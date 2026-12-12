using System.Collections.Generic;
using System.IO;
using Core.Interfaces;
using Data;
using Entities;
using Gameplay.Dungeon;
using Gameplay.Resources;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// One-click, idempotent setup for Phase 4 (run with the Village scene open, after Phase 2 and 3):
    ///  - dungeon levels 4-12: copies of level 3's geometry placed further down, wired into DungeonManager and the
    ///    resource / mob controllers, with an exit at the far end of each level,
    ///  - rock data for levels 4-12 (crystals from level 8 on - they unlock tier 3 gear at the smith),
    ///  - 7 new mobs + 2 bosses (Patuljak level 6, Zmaj level 12) made from the Drekavac prefab.
    /// Mobs give XP only (loot comes in Phase 9). Existing data assets are not overwritten.
    /// </summary>
    public static class Phase4Setup
    {
        private const string MobPrefabFolder = "Assets/Prefabs/Mob";
        private const string EntityFolder = "Assets/Data/Entity/Mobs";
        private const string ResourceFolder = "Assets/Data/Resource/Mobs";
        private const string RockFolder = "Assets/Data/Resource/Enviroment/Rocks";
        private const float LevelSpacing = 15f;

        private class MobSetup
        {
            public string Name;
            public DungeonLevels Level;
            public int MaxAmount = 3;
            public DungeonMobAI.AttackStyle Style;
            public bool Hover;
            public float HoverHeight = 4f;
            public float Walk, Run, Damage, Cooldown, Detection, Range, Health, WindUp = 0.35f;
            public float PreferredDistance = 5f, ProjectileSpeed = 7f, ProjectileSize = 0.3f, SpreadAngle = 15f;
            public int ProjectileCount = 1;
            public float SlowMultiplier = 1f, SlowDuration;
            public float LungeSpeed = 9f, Knockback = 5f, ChargeSpeed, LifeSteal, BlinkChance;
            public float SlamRadius, EnrageBelow;
            public int SlamEvery = 3;
            public int Xp, XpMax;
            public ToolType[] Tools = { ToolType.BattleAxe, ToolType.Bow };
            public Color Tint = Color.white, ProjectileColor = new Color(0.3f, 0.7f, 1f);
            public float Scale = 1f;
            public bool IsBoss;
            public string BossName;
        }

        private static readonly MobSetup[] Mobs =
        {
            // Level 4: slow, tanky undead - heavy hits with a long wind-up (block or dash).
            new MobSetup
            {
                Name = "Nezit", Level = DungeonLevels.Level4, Style = DungeonMobAI.AttackStyle.Melee,
                Walk = 1.4f, Run = 3.2f, Damage = 6f, Cooldown = 1.5f, Detection = 7f, Range = 1.4f, Health = 90f,
                WindUp = 0.55f, Knockback = 6f, Xp = 20, XpMax = 24, Tint = new Color(0.6f, 0.7f, 0.6f)
            },
            // Level 5: water spirit - fan of three bolts.
            new MobSetup
            {
                Name = "Talason", Level = DungeonLevels.Level5, Style = DungeonMobAI.AttackStyle.Ranged,
                Walk = 1.8f, Run = 3f, Damage = 4f, Cooldown = 2.4f, Detection = 10f, Range = 9f, Health = 50f,
                WindUp = 0.5f, PreferredDistance = 6f, ProjectileCount = 3, SpreadAngle = 20f, Xp = 24, XpMax = 28,
                Tint = new Color(0.4f, 0.85f, 0.85f), ProjectileColor = new Color(0.2f, 0.9f, 0.9f)
            },
            // Level 6 BOSS: Patuljak - ground slam you must dash out of, throws rocks from afar, enrages.
            new MobSetup
            {
                Name = "Patuljak", Level = DungeonLevels.Level6, MaxAmount = 1, Style = DungeonMobAI.AttackStyle.Hybrid,
                Walk = 1.6f, Run = 3.5f, Damage = 10f, Cooldown = 1.6f, Detection = 12f, Range = 1.8f, Health = 600f,
                WindUp = 0.5f, Knockback = 7f, SlamRadius = 3.2f, SlamEvery = 3, EnrageBelow = 0.4f,
                ProjectileSpeed = 8f, ProjectileSize = 0.45f, Xp = 150, XpMax = 180, Scale = 1.4f,
                Tint = new Color(0.85f, 0.65f, 0.45f), ProjectileColor = new Color(0.55f, 0.45f, 0.35f),
                IsBoss = true, BossName = "Patuljak - Gospodar rudnika"
            },
            // Level 7: dog-headed - very fast, short telegraph.
            new MobSetup
            {
                Name = "Psoglav", Level = DungeonLevels.Level7, Style = DungeonMobAI.AttackStyle.Melee,
                Walk = 2.5f, Run = 7f, Damage = 7f, Cooldown = 0.9f, Detection = 9f, Range = 1.3f, Health = 70f,
                WindUp = 0.25f, LungeSpeed = 12f, Xp = 30, XpMax = 35, Tint = new Color(0.55f, 0.4f, 0.3f)
            },
            // Level 8: heals on hit and blinks behind the player.
            new MobSetup
            {
                Name = "Vampir", Level = DungeonLevels.Level8, Style = DungeonMobAI.AttackStyle.Melee,
                Walk = 2f, Run = 5.5f, Damage = 8f, Cooldown = 1.2f, Detection = 9f, Range = 1.3f, Health = 80f,
                WindUp = 0.35f, LifeSteal = 0.5f, BlinkChance = 0.35f, Xp = 36, XpMax = 42, Tint = new Color(0.9f, 0.6f, 0.65f)
            },
            // Level 9: charges from mid range with huge knockback.
            new MobSetup
            {
                Name = "Todorac", Level = DungeonLevels.Level9, Style = DungeonMobAI.AttackStyle.Melee,
                Walk = 2f, Run = 4.5f, Damage = 11f, Cooldown = 2.2f, Detection = 10f, Range = 1.5f, Health = 110f,
                WindUp = 0.6f, ChargeSpeed = 14f, Knockback = 8f, Xp = 42, XpMax = 48, Tint = new Color(0.35f, 0.3f, 0.35f)
            },
            // Level 10: forest lord - slowing double bolts.
            new MobSetup
            {
                Name = "Lesi", Level = DungeonLevels.Level10, Style = DungeonMobAI.AttackStyle.Ranged,
                Walk = 1.8f, Run = 3f, Damage = 7f, Cooldown = 2.2f, Detection = 10f, Range = 9f, Health = 95f,
                WindUp = 0.5f, PreferredDistance = 6f, ProjectileCount = 2, SpreadAngle = 12f,
                SlowMultiplier = 0.4f, SlowDuration = 2.5f, Xp = 48, XpMax = 55,
                Tint = new Color(0.45f, 0.65f, 0.3f), ProjectileColor = new Color(0.4f, 0.8f, 0.2f)
            },
            // Level 11: storm demon - flies, only arrows reach her, fan of bolts.
            new MobSetup
            {
                Name = "Ala", Level = DungeonLevels.Level11, Style = DungeonMobAI.AttackStyle.Ranged, Hover = true, HoverHeight = 4.5f,
                Walk = 2.2f, Run = 3.8f, Damage = 9f, Cooldown = 2f, Detection = 11f, Range = 11f, Health = 85f,
                WindUp = 0.5f, PreferredDistance = 3f, ProjectileCount = 3, SpreadAngle = 25f, Xp = 55, XpMax = 62,
                Tools = new[] { ToolType.Bow }, Tint = new Color(0.55f, 0.4f, 0.75f), ProjectileColor = new Color(0.8f, 0.6f, 1f)
            },
            // Level 12 BOSS: Zmaj - fire fan from afar, charges, slams, enrages. Ground boss: bow + axe both work.
            new MobSetup
            {
                Name = "Zmaj", Level = DungeonLevels.Level12, MaxAmount = 1, Style = DungeonMobAI.AttackStyle.Hybrid,
                Walk = 1.8f, Run = 4f, Damage = 16f, Cooldown = 1.8f, Detection = 14f, Range = 2.4f, Health = 1500f,
                WindUp = 0.55f, Knockback = 9f, ChargeSpeed = 11f, ProjectileCount = 5, SpreadAngle = 40f,
                ProjectileSpeed = 8f, ProjectileSize = 0.5f, EnrageBelow = 0.5f, SlamRadius = 3.5f, SlamEvery = 4,
                Xp = 500, XpMax = 600, Scale = 2.2f, Tint = new Color(0.9f, 0.35f, 0.25f), ProjectileColor = new Color(1f, 0.55f, 0.1f),
                IsBoss = true, BossName = "Zmaj od Ognjene Gore"
            },
        };

        // Max nodes per dungeon level (index 0 = level 1). Levels 1-3 keep what Phase 2 set; 0 = none.
        private static readonly (string file, int[] perLevel)[] RockData =
        {
            //                       L4 L5 L6 L7 L8 L9 L10 L11 L12
            ("Rock",    new[] { 0, 0, 0, 2, 2, 1, 2, 2, 2, 2, 2, 1 }),
            ("Coal",    new[] { 0, 0, 0, 2, 2, 1, 2, 1, 2, 1, 1, 1 }),
            ("Iron",    new[] { 0, 0, 0, 3, 3, 2, 3, 2, 2, 2, 2, 1 }),
            ("Gold",    new[] { 0, 0, 0, 2, 2, 2, 3, 2, 3, 3, 3, 2 }),
            ("Crystal", new[] { 0, 0, 0, 0, 0, 0, 0, 2, 2, 3, 3, 3 }),
        };

        [MenuItem("Slavic Lands/Setup Phase 4", priority = 3)]
        public static void RunSetup()
        {
            string sourcePath = $"{MobPrefabFolder}/Drekavac.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath) == null)
            {
                Debug.LogError($"[Slavic Lands] {sourcePath} not found - run Setup Phase 2 first.");
                return;
            }

            var prefabs = new List<NPC>();
            foreach (var mob in Mobs)
            {
                var prefab = SetupMob(mob, sourcePath);
                if (prefab != null) prefabs.Add(prefab);
            }

            var rocks = SetupRocks();
            AssetDatabase.SaveAssets();

            SetupDungeon(prefabs, rocks);
            Debug.Log("[Slavic Lands] Phase 4 setup complete. Save the scene (Ctrl+S). New levels are copies of level 3 - reshape them as you like.");
        }

        // --- MOBS ---

        private static NPC SetupMob(MobSetup mob, string sourcePath)
        {
            string path = $"{MobPrefabFolder}/{mob.Name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                AssetDatabase.CopyAsset(sourcePath, path);

            var entityData = GetOrCreate<EntitySO>($"{EntityFolder}/{mob.Name}.asset", out bool newEntity);
            if (newEntity)
            {
                entityData.WalkSpeed = mob.Walk;
                entityData.RunSpeed = mob.Run;
                entityData.AttackDamage = mob.Damage;
                entityData.AttackCooldown = mob.Cooldown;
                entityData.DetectionRadius = mob.Detection;
                entityData.AttackRange = mob.Range;
                entityData.BaseHealth = mob.Health;
                entityData.MinWalkRange = -3f;
                entityData.MaxWalkRange = 3f;
                EditorUtility.SetDirty(entityData);
            }

            var resourceData = GetOrCreate<ResourceSO>($"{ResourceFolder}/{mob.Name}.asset", out bool newResource);
            if (newResource)
            {
                resourceData.ToolType = new List<ToolType>(mob.Tools);
                resourceData.Health = mob.Health;
                resourceData.XPReward = mob.Xp;
                resourceData.XPRewardMax = mob.XpMax;
                EditorUtility.SetDirty(resourceData);
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = mob.Name;

                foreach (var attack in root.GetComponents<EntityAttack>()) Object.DestroyImmediate(attack, true);
                foreach (var movement in root.GetComponents<EntityMovement>()) Object.DestroyImmediate(movement, true);

                if (!root.TryGetComponent(out NPC entity)) entity = root.AddComponent<NPC>();
                var so = new SerializedObject(entity);
                so.FindProperty("<EntityData>k__BackingField").objectReferenceValue = entityData;
                so.FindProperty("<ResourceData>k__BackingField").objectReferenceValue = resourceData;
                so.ApplyModifiedPropertiesWithoutUndo();
                entity.DungeonData = new List<DungeonData>
                {
                    new DungeonData { DungeonLevels = mob.Level, MaxNodeAmount = mob.MaxAmount }
                };

                if (!root.TryGetComponent(out Rigidbody2D rb)) rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.gravityScale = mob.Hover ? 0f : 1f;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                if (mob.IsBoss) rb.mass = 10f;

                if (!root.TryGetComponent(out DungeonMobAI ai)) ai = root.AddComponent<DungeonMobAI>();
                ai.Style = mob.Style;
                ai.WindUp = mob.WindUp;
                ai.Hover = mob.Hover;
                ai.HoverHeight = mob.HoverHeight;
                ai.PreferredDistance = mob.PreferredDistance;
                ai.ProjectileSpeed = mob.ProjectileSpeed;
                ai.ProjectileColor = mob.ProjectileColor;
                ai.ProjectileCount = mob.ProjectileCount;
                ai.SpreadAngle = mob.SpreadAngle;
                ai.ProjectileSize = mob.ProjectileSize;
                ai.SlowMultiplier = mob.SlowMultiplier;
                ai.SlowDuration = mob.SlowDuration;
                ai.LungeSpeed = mob.LungeSpeed;
                ai.Knockback = mob.Knockback;
                ai.ChargeSpeed = mob.ChargeSpeed;
                ai.LifeSteal = mob.LifeSteal;
                ai.BlinkChance = mob.BlinkChance;
                ai.SlamRadius = mob.SlamRadius;
                ai.SlamEvery = mob.SlamEvery;
                ai.EnrageBelow = mob.EnrageBelow;

                if (mob.IsBoss)
                {
                    if (!root.TryGetComponent(out DungeonBoss boss)) boss = root.AddComponent<DungeonBoss>();
                    boss.DisplayName = mob.BossName;
                    boss.LevelNumber = (int)mob.Level + 1;
                }

                root.transform.localScale = new Vector3(mob.Scale, mob.Scale, 1f);

                string label = mob.IsBoss ? mob.BossName : DisplayName(mob.Name);
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                    text.text = label;

                // Placeholder look: tinted Drekavac until real sprites exist.
                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr.gameObject.name != "AttackIndicator")
                        sr.color = mob.Tint;

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<NPC>() : null;
        }

        // File names are ASCII, labels keep the Serbian letters.
        private static string DisplayName(string name) => name switch
        {
            "Nezit" => "Nežit",
            "Lesi" => "Leši",
            _ => name
        };

        // --- ROCKS ---

        private static List<ResourceSO> SetupRocks()
        {
            var result = new List<ResourceSO>();
            foreach (var (file, perLevel) in RockData)
            {
                var rock = AssetDatabase.LoadAssetAtPath<ResourceSO>($"{RockFolder}/{file}.asset");
                if (rock == null)
                {
                    Debug.LogWarning($"[Slavic Lands] {RockFolder}/{file}.asset not found - skipped.");
                    continue;
                }

                result.Add(rock);
                var so = new SerializedObject(rock);
                var list = so.FindProperty("_dungeonData");
                for (int level = 3; level < perLevel.Length; level++)
                {
                    if (perLevel[level] <= 0 || HasLevel(list, level)) continue;
                    list.arraySize++;
                    var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                    e.FindPropertyRelative("DungeonLevels").enumValueIndex = level;
                    e.FindPropertyRelative("MaxNodeAmount").intValue = perLevel[level];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return result;
        }

        private static bool HasLevel(SerializedProperty list, int level)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("DungeonLevels").enumValueIndex == level)
                    return true;
            return false;
        }

        // --- DUNGEON (scene) ---

        private static void SetupDungeon(List<NPC> mobPrefabs, List<ResourceSO> rocks)
        {
            var manager = Object.FindAnyObjectByType<DungeonManager>();
            if (manager == null)
            {
                Debug.LogWarning("[Slavic Lands] Open the Village scene (DungeonManager not found) and run Setup Phase 4 again for the scene part.");
                return;
            }

            var resourceController = manager.GetComponent<DungeonResourcesController>();
            var mobController = manager.GetComponent<DungeonMobController>();
            if (resourceController == null || mobController == null)
            {
                Debug.LogWarning("[Slavic Lands] DungeonManager has no DungeonResourcesController / DungeonMobController.");
                return;
            }

            int existingLevels = manager.Levels.Count - 1;
            if (existingLevels < 1)
            {
                Debug.LogWarning("[Slavic Lands] DungeonManager has no level 1 - nothing to copy.");
                return;
            }

            var template = LevelRoot(manager, manager.Levels[existingLevels]);
            var managerSo = new SerializedObject(manager);
            var levelsProp = managerSo.FindProperty("<Levels>k__BackingField") ?? managerSo.FindProperty("Levels");
            var resSo = new SerializedObject(resourceController);
            var resLevels = resSo.FindProperty("_dungeonLevel");
            var mobSo = new SerializedObject(mobController);
            var mobLevels = mobSo.FindProperty("_dungeonLevel");

            Vector3 lastPosition = template.position;
            for (int levelNumber = existingLevels + 1; levelNumber <= 12; levelNumber++)
            {
                var clone = Object.Instantiate(template.gameObject, template.parent);
                clone.name = $"DungeonLevel_{levelNumber}";
                lastPosition += new Vector3(0f, -LevelSpacing, 0f);
                clone.transform.position = lastPosition;
                Undo.RegisterCreatedObjectUndo(clone, "Create dungeon level");

                // A copied level must not carry the template's exit or runtime leftovers.
                foreach (var exit in clone.GetComponentsInChildren<DungeonLevelExit>(true))
                    Object.DestroyImmediate(exit.gameObject);

                var entrance = clone.GetComponentInChildren<DungeonEntranceController>(true);
                var spawnRoot = FindDeep(clone.transform, "SpawnLocations");
                var resourceParent = FindDeep(clone.transform, "ResourceParent");
                var mobParent = FindDeep(clone.transform, "MobParent");
                if (entrance == null || spawnRoot == null || resourceParent == null || mobParent == null)
                {
                    Debug.LogError($"[Slavic Lands] {clone.name}: copied level is missing DungeonEntrance / SpawnLocations / ResourceParent / MobParent.");
                    continue;
                }

                ClearChildren(resourceParent);
                ClearChildren(mobParent);

                levelsProp.arraySize++;
                levelsProp.GetArrayElementAtIndex(levelsProp.arraySize - 1).objectReferenceValue = entrance;

                var level = (DungeonLevels)(levelNumber - 1);
                AddSpawnLevel(resLevels, level, spawnRoot, resourceParent);
                AddSpawnLevel(mobLevels, level, spawnRoot, mobParent);
            }

            managerSo.ApplyModifiedPropertiesWithoutUndo();

            // Register rock prefabs (crystal was not used before) and the new mobs.
            var resourcesList = resSo.FindProperty("_resources");
            foreach (var rock in rocks)
            {
                var prefab = FindResourcePrefab(rock);
                if (prefab == null)
                {
                    Debug.LogWarning($"[Slavic Lands] No prefab with Resource + {rock.name} found - add it to DungeonResourcesController by hand.");
                    continue;
                }
                AddUnique(resourcesList, prefab);
            }
            resSo.ApplyModifiedPropertiesWithoutUndo();

            var mobsList = mobSo.FindProperty("_mobs");
            foreach (var prefab in mobPrefabs) AddUnique(mobsList, prefab);
            mobSo.ApplyModifiedPropertiesWithoutUndo();

            CreateMissingExits(manager, mobController);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        }

        private static Transform LevelRoot(DungeonManager manager, DungeonEntranceController entrance)
        {
            var t = entrance.transform;
            while (t.parent != null && t.parent != manager.transform) t = t.parent;
            return t;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private static void AddSpawnLevel(SerializedProperty list, DungeonLevels level, Transform spawnRoot, Transform parent)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("DungeonLevel").enumValueIndex == (int)level)
                    return;

            list.arraySize++;
            var e = list.GetArrayElementAtIndex(list.arraySize - 1);
            e.FindPropertyRelative("DungeonLevel").enumValueIndex = (int)level;
            e.FindPropertyRelative("Parent").objectReferenceValue = parent;
            var points = e.FindPropertyRelative("SpawnLocations");
            points.ClearArray();
            foreach (Transform point in spawnRoot)
            {
                points.arraySize++;
                points.GetArrayElementAtIndex(points.arraySize - 1).objectReferenceValue = point;
            }
        }

        private static void AddUnique(SerializedProperty list, Object value)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == value) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = value;
        }

        private static Resource FindResourcePrefab(ResourceSO data)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.TryGetComponent(out Resource resource) && resource.ResourceSO == data)
                    return resource;
            }
            return null;
        }

        /// <summary>Same rule as Phase 2: an exit at the spawn point farthest from the level start.</summary>
        private static void CreateMissingExits(DungeonManager manager, DungeonMobController mobController)
        {
            var existing = new HashSet<int>();
            foreach (var exit in Object.FindObjectsByType<DungeonLevelExit>(FindObjectsInactive.Include))
                existing.Add(exit.LevelNumber);

            foreach (var level in mobController.Levels)
            {
                int levelNumber = (int)level.DungeonLevel + 1;
                if (existing.Contains(levelNumber) || levelNumber >= manager.Levels.Count) continue;

                var start = manager.Levels[levelNumber];
                if (start == null) continue;

                Transform farthest = null;
                float best = -1f;
                foreach (var point in level.SpawnLocations)
                {
                    if (point == null) continue;
                    float d = Vector2.Distance(point.position, start.transform.position);
                    if (d > best) { best = d; farthest = point; }
                }
                if (farthest == null) continue;

                var go = new GameObject($"DungeonExit_Level{levelNumber}");
                go.transform.SetParent(manager.transform, true);
                go.transform.position = farthest.position;
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(2f, 3f);
                box.offset = new Vector2(0f, 1.5f);
                go.AddComponent<DungeonLevelExit>().LevelNumber = levelNumber;
                Undo.RegisterCreatedObjectUndo(go, "Create dungeon exit");
            }
        }

        // --- HELPERS ---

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
