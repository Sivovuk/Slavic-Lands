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
    /// One-click, idempotent setup for Phase 2 (run with the Village scene open):
    ///  - creates EntitySO + ResourceSO (XP only, no drops) for Drekavac, Rusalka and Milosnica,
    ///  - turns Drekavac into a DungeonMobAI melee mob and creates the Rusalka / Milosnica prefabs from it,
    ///  - registers the mobs in the scene's DungeonMobController,
    ///  - places a DungeonLevelExit for every level at the spawn point farthest from the level start (move as needed).
    /// Existing data assets are not overwritten, so tuning done in the inspector survives a re-run.
    /// </summary>
    public static class Phase2Setup
    {
        private const string MobPrefabFolder = "Assets/Prefabs/Mob";
        private const string EntityFolder = "Assets/Data/Entity/Mobs";
        private const string ResourceFolder = "Assets/Data/Resource/Mobs";

        private struct MobSetup
        {
            public string Name;
            public string Label;
            public DungeonLevels Level;
            public int MaxAmount;
            public DungeonMobAI.AttackStyle Style;
            public bool Hover;
            public float Walk, Run, Damage, Cooldown, Detection, Range, Health, WindUp;
            public float SlowMultiplier, SlowDuration, PreferredDistance;
            public int Xp, XpMax;
            public ToolType[] Tools;
            public Color Tint, ProjectileColor;
        }

        private static readonly MobSetup[] Mobs =
        {
            // Level 1: fast melee - teaches Block / Dash timing (short red flash before every lunge).
            new MobSetup
            {
                Name = "Drekavac", Label = "Drekavac", Level = DungeonLevels.Level1, MaxAmount = 3,
                Style = DungeonMobAI.AttackStyle.Melee, Walk = 2f, Run = 5.5f, Damage = 3f, Cooldown = 1.1f,
                Detection = 7f, Range = 1.3f, Health = 30f, WindUp = 0.35f, Xp = 8, XpMax = 10,
                Tools = new[] { ToolType.BattleAxe, ToolType.Bow }, Tint = Color.white
            },
            // Level 2: ranged, keeps distance, bolts slow the player.
            new MobSetup
            {
                Name = "Rusalka", Label = "Rusalka", Level = DungeonLevels.Level2, MaxAmount = 3,
                Style = DungeonMobAI.AttackStyle.Ranged, Walk = 1.8f, Run = 3f, Damage = 2f, Cooldown = 2.2f,
                Detection = 9f, Range = 9f, Health = 25f, WindUp = 0.5f, Xp = 12, XpMax = 14,
                SlowMultiplier = 0.5f, SlowDuration = 2f, PreferredDistance = 5f,
                Tools = new[] { ToolType.BattleAxe, ToolType.Bow },
                Tint = new Color(0.55f, 0.8f, 1f), ProjectileColor = new Color(0.3f, 0.7f, 1f)
            },
            // Level 3: hovers, never lands, shoots - only arrows reach her.
            new MobSetup
            {
                Name = "Milosnica", Label = "Milosnica", Level = DungeonLevels.Level3, MaxAmount = 2,
                Style = DungeonMobAI.AttackStyle.Ranged, Hover = true, Walk = 2f, Run = 3.5f, Damage = 3f,
                Cooldown = 2.5f, Detection = 10f, Range = 10f, Health = 20f, WindUp = 0.5f, Xp = 15, XpMax = 18,
                PreferredDistance = 3f, SlowMultiplier = 1f,
                Tools = new[] { ToolType.Bow },
                Tint = new Color(0.85f, 0.6f, 1f), ProjectileColor = new Color(1f, 0.5f, 0.9f)
            },
        };

        [MenuItem("Slavic Lands/Setup Phase 2", priority = 1)]
        public static void RunSetup()
        {
            string sourcePath = $"{MobPrefabFolder}/Drekavac.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath) == null)
            {
                Debug.LogError($"[Slavic Lands] {sourcePath} not found - Phase 2 setup needs it as the mob template.");
                return;
            }

            var prefabs = new List<NPC>();
            foreach (var mob in Mobs)
            {
                var prefab = SetupMob(mob, sourcePath);
                if (prefab != null) prefabs.Add(prefab);
            }

            AssetDatabase.SaveAssets();
            SetupScene(prefabs);
            Debug.Log("[Slavic Lands] Phase 2 setup complete. Save the scene (Ctrl+S).");
        }

        // --- MOBS ---

        private static NPC SetupMob(MobSetup mob, string sourcePath)
        {
            string path = $"{MobPrefabFolder}/{mob.Name}.prefab";
            bool isCopy = path != sourcePath;
            if (isCopy && AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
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
                // Phase 2: mobs give XP only (no drops). Tools = what can damage them.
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

                // Old villager-style AI is replaced by DungeonMobAI.
                foreach (var attack in root.GetComponents<EntityAttack>()) Object.DestroyImmediate(attack, true);
                foreach (var movement in root.GetComponents<EntityMovement>()) Object.DestroyImmediate(movement, true);

                var entity = root.GetComponent<NPC>();
                if (entity == null) entity = root.AddComponent<NPC>();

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

                if (!root.TryGetComponent(out DungeonMobAI ai)) ai = root.AddComponent<DungeonMobAI>();
                ai.Style = mob.Style;
                ai.WindUp = mob.WindUp;
                ai.Hover = mob.Hover;
                ai.HoverHeight = 4f;
                ai.PreferredDistance = mob.PreferredDistance > 0f ? mob.PreferredDistance : 5f;
                ai.SlowMultiplier = mob.SlowMultiplier > 0f ? mob.SlowMultiplier : 1f;
                ai.SlowDuration = mob.SlowDuration;
                if (mob.Style == DungeonMobAI.AttackStyle.Ranged) ai.ProjectileColor = mob.ProjectileColor;

                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                    label.text = mob.Label;

                if (isCopy)
                {
                    // Placeholder look: tinted Drekavac until real sprites exist.
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr.gameObject.name != "AttackIndicator")
                            sr.color = mob.Tint;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<NPC>() : null;
        }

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

        // --- SCENE ---

        private static void SetupScene(List<NPC> prefabs)
        {
            var mobController = Object.FindAnyObjectByType<DungeonMobController>();
            var manager = Object.FindAnyObjectByType<DungeonManager>();
            if (mobController == null || manager == null)
            {
                Debug.LogWarning("[Slavic Lands] Open the Village scene (DungeonManager / DungeonMobController not found) and run Setup Phase 2 again for the scene part.");
                return;
            }

            // Register mobs
            var so = new SerializedObject(mobController);
            var mobs = so.FindProperty("_mobs");
            foreach (var prefab in prefabs)
            {
                bool present = false;
                for (int i = 0; i < mobs.arraySize; i++)
                    if (mobs.GetArrayElementAtIndex(i).objectReferenceValue == prefab) present = true;
                if (present) continue;

                mobs.arraySize++;
                mobs.GetArrayElementAtIndex(mobs.arraySize - 1).objectReferenceValue = prefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Level exits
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
                var exitComponent = go.AddComponent<DungeonLevelExit>();
                exitComponent.LevelNumber = levelNumber;
                Undo.RegisterCreatedObjectUndo(go, "Create dungeon exit");
            }

            EditorSceneManager.MarkSceneDirty(mobController.gameObject.scene);
        }
    }
}
