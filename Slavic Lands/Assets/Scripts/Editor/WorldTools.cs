using System.Collections.Generic;
using System.IO;
using Data.Shrines;
using Entities;
using Environment.Herbs;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Shrines;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using World.Persistence;
using World.Spawning;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// Lasting editor helpers (menu "Slavic Lands"): place dens, herbs and shrines at the Scene view centre,
    /// and Play Mode debug actions. Safe to use any time.
    /// </summary>
    public static class WorldTools
    {
        private const string AnimalPrefabFolder = "Assets/Prefabs/Animals";
        public const string ShrineFolder = "Assets/Resources/Shrines";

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

            go.transform.position = SceneViewCentre();
            Undo.RegisterCreatedObjectUndo(go, "Create Animal Den");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        // --- HERBS ---

        [MenuItem("Slavic Lands/World/Create Herb")]
        private static void CreateHerbAtView()
        {
            Selection.activeGameObject = CreateHerb(null, SceneViewCentre());
        }

        public static GameObject CreateHerb(Transform parent, Vector3 position)
        {
            var go = new GameObject("Lekovita biljka");
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.6f, 1.6f);
            box.offset = new Vector2(0f, 0.6f);
            go.AddComponent<HerbPlant>();
            Undo.RegisterCreatedObjectUndo(go, "Create herb");
            EditorSceneManager.MarkSceneDirty(go.scene);
            return go;
        }

        // --- SHRINES ---

        [MenuItem("Slavic Lands/World/Create Shrine - Wolf (Dažbog)")] private static void ShrineWolf() => CreateShrineAtView("wolf");
        [MenuItem("Slavic Lands/World/Create Shrine - Bear (Veles)")] private static void ShrineBear() => CreateShrineAtView("bear");
        [MenuItem("Slavic Lands/World/Create Shrine - Eagle (Perun)")] private static void ShrineEagle() => CreateShrineAtView("eagle");
        [MenuItem("Slavic Lands/World/Create Shrine - Deer (Živa)")] private static void ShrineDeer() => CreateShrineAtView("deer");

        private static void CreateShrineAtView(string id)
        {
            var data = AssetDatabase.LoadAssetAtPath<ShrineSO>($"{ShrineFolder}/Shrine_{id}.asset");
            if (data == null)
            {
                Debug.LogError($"[Slavic Lands] {ShrineFolder}/Shrine_{id}.asset not found - run Slavic Lands/Setup Phase 7 first.");
                return;
            }

            Selection.activeGameObject = CreateShrine(null, data, SceneViewCentre());
        }

        public static GameObject CreateShrine(Transform parent, ShrineSO data, Vector3 position)
        {
            var go = new GameObject(data.ShrineName);
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.4f, 2.6f);
            box.offset = new Vector2(0f, 1.1f);
            go.AddComponent<Shrine>().Data = data;
            Undo.RegisterCreatedObjectUndo(go, "Create shrine");
            EditorSceneManager.MarkSceneDirty(go.scene);
            return go;
        }

        private static Vector3 SceneViewCentre()
        {
            var view = SceneView.lastActiveSceneView;
            return view != null ? new Vector3(view.pivot.x, view.pivot.y, 0f) : Vector3.zero;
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
                { ResourceType.RawMeat, 3 }, { ResourceType.Sapling, 2 }, { ResourceType.Arrows, 10 },
                { ResourceType.WolfPelt, 2 }, { ResourceType.BearPelt, 1 }, { ResourceType.DeerHide, 2 }, { ResourceType.Herb, 5 }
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
