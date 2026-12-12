using System.Collections.Generic;
using System.IO;
using Data;
using Data.Crafting;
using Entities;
using Gameplay.Consumables;
using Gameplay.Crafting;
using Gameplay.Death;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Saplings;
using UI.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using World.Persistence;
using World.Spawning;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// One-click, idempotent setup for Phase 1 (safe to run again any time):
    ///  - creates ArrowRecipe and SaplingConfig assets,
    ///  - adds the Phase 1 components to the Player prefab and assigns their data,
    ///  - gives every animal an EntitySO and the right behaviour (aggressive / flees / flies),
    ///  - adds a RespawnPoint to the open scene if it has none.
    /// Everything also works without running it (defaults), this just makes the data visible and tunable.
    /// </summary>
    public static class Phase1Setup
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
        private const string AnimalPrefabFolder = "Assets/Prefabs/Animals";
        private const string TreePrefabFolder = "Assets/Prefabs/Enviroment/Trees";
        private const string ArrowRecipePath = "Assets/Data/Crafting/ArrowRecipe.asset";
        private const string SaplingConfigPath = "Assets/Data/World/SaplingConfig.asset";
        private const string EntityDataFolder = "Assets/Data/Entity/Animals";

        private struct AnimalSetup
        {
            public string Name;
            public bool Afraid;
            public bool Flying;
            public float Walk, Run, Damage, Cooldown, Detection, Range, Health;
        }

        // Phase 1 design: Wolf & Bear aggressive, Rabbit & Deer flee, Eagle flies (and flees).
        private static readonly AnimalSetup[] Animals =
        {
            new AnimalSetup { Name = "Wolf",   Afraid = false, Walk = 1.5f, Run = 4f,   Damage = 2f, Cooldown = 1.2f, Detection = 6f, Range = 1.2f, Health = 20f },
            new AnimalSetup { Name = "Bear",   Afraid = false, Walk = 1f,   Run = 3f,   Damage = 5f, Cooldown = 1.8f, Detection = 5f, Range = 1.5f, Health = 60f },
            new AnimalSetup { Name = "Rabbit", Afraid = true,  Walk = 1f,   Run = 5f,   Damage = 0f, Cooldown = 1f,   Detection = 4f, Range = 0.5f, Health = 5f },
            new AnimalSetup { Name = "Stag",   Afraid = true,  Walk = 1.2f, Run = 5f,   Damage = 0f, Cooldown = 1f,   Detection = 6f, Range = 0.5f, Health = 25f },
            new AnimalSetup { Name = "Eagle",  Afraid = true,  Flying = true, Walk = 2f, Run = 4f, Damage = 0f, Cooldown = 1f, Detection = 5f, Range = 0.5f, Health = 10f },
        };

        [MenuItem("Slavic Lands/Setup Phase 1", priority = 0)]
        public static void RunSetup()
        {
            var recipe = GetOrCreateAsset<ArrowRecipeSO>(ArrowRecipePath);
            var saplingConfig = GetOrCreateSaplingConfig();

            SetupPlayerPrefab(recipe, saplingConfig);
            foreach (var animal in Animals)
                SetupAnimal(animal);
            EnsureRespawnPoint();

            AssetDatabase.SaveAssets();
            Debug.Log("[Slavic Lands] Phase 1 setup complete.");
        }

        // --- ASSETS ---

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets");
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[Slavic Lands] Created {path}");
            return asset;
        }

        private static SaplingConfigSO GetOrCreateSaplingConfig()
        {
            var config = GetOrCreateAsset<SaplingConfigSO>(SaplingConfigPath);
            if (config.TreePrefabs.Count > 0) return config;

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { TreePrefabFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.TryGetComponent(out Resource resource))
                    config.TreePrefabs.Add(resource);
            }

            EditorUtility.SetDirty(config);
            return config;
        }

        // --- PLAYER ---

        private static void SetupPlayerPrefab(ArrowRecipeSO recipe, SaplingConfigSO saplingConfig)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Ensure<PlayerStateController>(root);
                Ensure<PlayerExtraInput>(root);
                Ensure<PlayerBlock>(root);
                Ensure<ArrowCrafter>(root).Recipe = recipe;
                Ensure<PlayerFood>(root);
                Ensure<SaplingPlanter>(root).Config = saplingConfig;
                Ensure<PlayerDeathController>(root);
                Ensure<RadialWheelController>(root);

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        // --- ANIMALS ---

        private static void SetupAnimal(AnimalSetup setup)
        {
            string prefabPath = $"{AnimalPrefabFolder}/{setup.Name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[Slavic Lands] Animal prefab not found: {prefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.TryGetComponent(out EntityBase entity))
                {
                    var so = new SerializedObject(entity);
                    var entityDataProp = so.FindProperty("<EntityData>k__BackingField");
                    var data = entityDataProp.objectReferenceValue as EntitySO;
                    if (data == null)
                    {
                        data = GetOrCreateAsset<EntitySO>($"{EntityDataFolder}/{setup.Name}.asset");
                        ApplyStats(data, setup, overwrite: true);
                        entityDataProp.objectReferenceValue = data;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        ApplyStats(data, setup, overwrite: false); // only fill in missing movement speeds
                    }
                }

                if (root.TryGetComponent(out EntityAttack attack))
                    attack.IsAfraid = setup.Afraid;

                if (root.TryGetComponent(out AnimalMovement movement))
                    movement.IsFlying = setup.Flying;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyStats(EntitySO data, AnimalSetup s, bool overwrite)
        {
            if (overwrite)
            {
                data.AttackDamage = s.Damage;
                data.AttackCooldown = s.Cooldown;
                data.DetectionRadius = s.Detection;
                data.AttackRange = s.Range;
                data.BaseHealth = s.Health;
            }

            if (overwrite || data.WalkSpeed <= 0f) data.WalkSpeed = s.Walk;
            if (overwrite || data.RunSpeed <= 0f) data.RunSpeed = s.Run;
            EditorUtility.SetDirty(data);
        }

        // --- SCENE ---

        private static void EnsureRespawnPoint()
        {
            if (Object.FindAnyObjectByType<RespawnPoint>() != null) return;

            var player = Object.FindAnyObjectByType<PlayerController>();
            var go = new GameObject("RespawnPoint");
            go.AddComponent<RespawnPoint>();
            go.transform.position = player != null ? player.transform.position : Vector3.zero;
            Undo.RegisterCreatedObjectUndo(go, "Create RespawnPoint");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[Slavic Lands] Added a RespawnPoint at the player's position - move it where you want.");
        }

        // --- DENS ---

        [MenuItem("Slavic Lands/World/Create Den - Wolf")] private static void DenWolf() => CreateDen("Wolf", AnimalDen.DenType.Den, 0f);
        [MenuItem("Slavic Lands/World/Create Den - Bear")] private static void DenBear() => CreateDen("Bear", AnimalDen.DenType.Den, 0f);
        [MenuItem("Slavic Lands/World/Create Burrow - Rabbit")] private static void DenRabbit() => CreateDen("Rabbit", AnimalDen.DenType.Burrow, 0f);
        [MenuItem("Slavic Lands/World/Create Den - Deer (Stag)")] private static void DenStag() => CreateDen("Stag", AnimalDen.DenType.Den, 0f);
        [MenuItem("Slavic Lands/World/Create Nest - Eagle")] private static void DenEagle() => CreateDen("Eagle", AnimalDen.DenType.Nest, 4f);

        private static void CreateDen(string animal, AnimalDen.DenType type, float heightOffset)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<EntityBase>($"{AnimalPrefabFolder}/{animal}.prefab");
            if (prefab == null)
            {
                Debug.LogError($"[Slavic Lands] Prefab {animal} not found in {AnimalPrefabFolder}");
                return;
            }

            var go = new GameObject($"{type} ({animal})");
            var den = go.AddComponent<AnimalDen>();
            den.AnimalPrefab = prefab;
            den.Type = type;

            var so = new SerializedObject(den);
            so.FindProperty("_spawnHeightOffset").floatValue = heightOffset;
            so.ApplyModifiedPropertiesWithoutUndo();

            var view = SceneView.lastActiveSceneView;
            go.transform.position = view != null ? new Vector3(view.pivot.x, view.pivot.y, 0f) : Vector3.zero;

            Undo.RegisterCreatedObjectUndo(go, "Create Animal Den");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        // --- PLAY MODE HELPERS ---

        [MenuItem("Slavic Lands/Debug/Give Test Resources (Play Mode)")]
        private static void GiveTestResources()
        {
            var player = PlayerController.Instance;
            if (!Application.isPlaying || player == null)
            {
                Debug.LogWarning("Enter Play Mode first.");
                return;
            }

            var gifts = new Dictionary<ResourceType, int>
            {
                { ResourceType.Wood, 10 }, { ResourceType.Feathers, 10 }, { ResourceType.Stone, 10 },
                { ResourceType.RawMeat, 3 }, { ResourceType.Sapling, 2 }, { ResourceType.Arrows, 10 }
            };
            foreach (var gift in gifts)
                player.PlayerResources.AddResource(gift.Value, gift.Key);
            player.SavePlayer();
        }

        [MenuItem("Slavic Lands/Debug/Kill Player (Play Mode)")]
        private static void KillPlayer()
        {
            var player = PlayerController.Instance;
            if (Application.isPlaying && player != null)
                player.PlayerHealth.TakeDamage(99999f, Core.Interfaces.ToolType.None);
        }

        [MenuItem("Slavic Lands/Debug/Reset World State (cut trees, rocks, saplings)")]
        private static void ResetWorld()
        {
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.ResetWorld();
            else
                File.Delete(Path.Combine(Application.persistentDataPath, SaveSystem.SaveManager.WorldSaveFileName));
            Debug.Log("[Slavic Lands] World state reset.");
        }
    }
}
