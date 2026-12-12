using System.Collections.Generic;
using System.IO;
using Core.Interfaces;
using Data.Bestiary;
using Data.Shrines;
using Gameplay.Dungeon;
using Gameplay.Resources;
using Gameplay.Shrines;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using World.Spawning;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// One-click, idempotent setup for Phase 7 (run with the Village scene open), deleted once it has been run:
    ///  - the four shrine assets in Resources/Shrines and the Bestiary asset in Resources/Bestiary,
    ///  - one shrine next to the den of its animal (wolf, bear, eagle, stag), or spread over the forest if a den is missing.
    /// Existing assets and shrines are never overwritten.
    /// </summary>
    public static class Phase7Setup
    {
        private const string BestiaryPath = "Assets/Resources/" + BestiarySO.ResourcePath + ".asset";
        private const string ParentName = "Svetilišta";

        [MenuItem("Slavic Lands/Setup Phase 7", priority = 6)]
        public static void RunSetup()
        {
            var shrines = new List<(ShrineSO Data, string Animal)>
            {
                (EnsureShrine("wolf", "Svetilište Vuka", "Dažbog", "+25% štete ratnom sekirom, Zamahom i štitom, Zamah se puni 30% brže.",
                    new Color(1f, 0.72f, 0.25f), s => { s.MeleeDamageMultiplier = 1.25f; s.SlashCooldownMultiplier = 0.7f; },
                    Option((ResourceType.WolfPelt, 2)), Option((ResourceType.RawMeat, 6))), "Wolf"),
                (EnsureShrine("bear", "Svetilište Medveda", "Veles", "+30% maksimalnog zdravlja, blok troši 40% manje izdržljivosti.",
                    new Color(0.45f, 0.75f, 0.35f), s => { s.MaxHealthMultiplier = 1.3f; s.BlockStaminaMultiplier = 0.6f; },
                    Option((ResourceType.BearPelt, 1)), Option((ResourceType.RawMeat, 10))), "Bear"),
                (EnsureShrine("eagle", "Svetilište Orla", "Perun", "+25% štete lukom, 25% brže strele, munja na Probojnoj streli (+50%).",
                    new Color(0.55f, 0.75f, 1f), s => { s.BowDamageMultiplier = 1.25f; s.BowCooldownMultiplier = 0.75f; s.PiercingArrowMultiplier = 1.5f; },
                    Option((ResourceType.Feathers, 6))), "Eagle"),
                (EnsureShrine("deer", "Svetilište Jelena", "Živa", "Izdržljivost se puni 50% brže, zdravlje 2x brže, dash troši 40% manje.",
                    new Color(0.95f, 0.6f, 0.85f), s => { s.StaminaRegenMultiplier = 1.5f; s.HealthRegenMultiplier = 2f; s.DashCostMultiplier = 0.6f; },
                    Option((ResourceType.DeerHide, 2)), Option((ResourceType.Herb, 5))), "Stag"),
            };

            EnsureBestiary();
            AssetDatabase.SaveAssets();

            PlaceShrines(shrines);
            Debug.Log("[Slavic Lands] Phase 7 setup complete. Save the scene (Ctrl+S). Move the shrines if you want them elsewhere.");
        }

        // --- ASSETS ---

        private static ShrineSO.SacrificeOption Option(params (ResourceType Type, int Amount)[] costs)
        {
            var option = new ShrineSO.SacrificeOption();
            foreach (var cost in costs)
                option.Costs.Add(new ShrineSO.SacrificeCost { ResourceType = cost.Type, Amount = cost.Amount });
            return option;
        }

        private static ShrineSO EnsureShrine(string id, string shrineName, string deity, string description, Color color,
            System.Action<ShrineSO> setStats, params ShrineSO.SacrificeOption[] sacrifices)
        {
            string path = $"{WorldTools.ShrineFolder}/Shrine_{id}.asset";
            var shrine = AssetDatabase.LoadAssetAtPath<ShrineSO>(path);
            if (shrine != null) return shrine;

            Directory.CreateDirectory(WorldTools.ShrineFolder);
            shrine = ScriptableObject.CreateInstance<ShrineSO>();
            shrine.Id = id;
            shrine.ShrineName = shrineName;
            shrine.DeityName = deity;
            shrine.BlessingDescription = description;
            shrine.Color = color;
            shrine.DurationSeconds = 360f;
            shrine.Sacrifices = new List<ShrineSO.SacrificeOption>(sacrifices);
            setStats(shrine);
            AssetDatabase.CreateAsset(shrine, path);
            return shrine;
        }

        private static void EnsureBestiary()
        {
            if (AssetDatabase.LoadAssetAtPath<BestiarySO>(BestiaryPath) != null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(BestiaryPath) ?? "Assets/Resources");
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BestiarySO>(), BestiaryPath);
        }

        // --- SCENE ---

        private static void PlaceShrines(List<(ShrineSO Data, string Animal)> shrines)
        {
            var manager = Object.FindAnyObjectByType<DungeonManager>();
            var dens = Object.FindObjectsByType<AnimalDen>(FindObjectsSortMode.None);
            var trees = new List<Transform>();
            foreach (var resource in Object.FindObjectsByType<Resource>(FindObjectsSortMode.None))
            {
                if (resource.ResourceSO == null || !resource.ResourceSO.ToolType.Contains(ToolType.Axe)) continue;
                if (manager != null && resource.transform.IsChildOf(manager.transform)) continue;
                trees.Add(resource.transform);
            }
            trees.Sort((a, b) => a.position.x.CompareTo(b.position.x));

            if (dens.Length == 0 && trees.Count == 0)
            {
                Debug.LogWarning("[Slavic Lands] Open the Village scene and run Setup Phase 7 again for the shrines.");
                return;
            }

            var existing = new HashSet<ShrineSO>();
            foreach (var shrine in Object.FindObjectsByType<Shrine>(FindObjectsInactive.Include))
                if (shrine.Data != null) existing.Add(shrine.Data);

            var parent = GameObject.Find(ParentName);
            if (parent == null)
            {
                parent = new GameObject(ParentName);
                Undo.RegisterCreatedObjectUndo(parent, ParentName);
            }

            for (int i = 0; i < shrines.Count; i++)
            {
                var (data, animal) = shrines[i];
                if (existing.Contains(data)) continue;

                Vector3 position;
                var den = FindDen(dens, animal);
                if (den != null)
                {
                    // Beside the den, on the ground (y of the nearest tree - nests sit up in the air).
                    float x = den.transform.position.x + 5f;
                    position = new Vector3(x, GroundY(trees, x, den.transform.position.y), 0f);
                }
                else if (trees.Count > 0)
                {
                    var tree = trees[Mathf.Clamp((i + 1) * trees.Count / (shrines.Count + 1), 0, trees.Count - 1)];
                    position = tree.position + new Vector3(3f, 0f, 0f);
                    position.z = 0f;
                }
                else continue;

                WorldTools.CreateShrine(parent.transform, data, position);
            }

            EditorSceneManager.MarkSceneDirty(parent.scene);
        }

        private static AnimalDen FindDen(AnimalDen[] dens, string animal)
        {
            foreach (var den in dens)
                if (den.AnimalPrefab != null && den.AnimalPrefab.name == animal) return den;
            return null;
        }

        private static float GroundY(List<Transform> trees, float x, float fallback)
        {
            Transform nearest = null;
            float best = float.MaxValue;
            foreach (var tree in trees)
            {
                float distance = Mathf.Abs(tree.position.x - x);
                if (distance < best)
                {
                    best = distance;
                    nearest = tree;
                }
            }

            return nearest != null ? nearest.position.y : fallback;
        }
    }
}
