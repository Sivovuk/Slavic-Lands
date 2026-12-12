using System.Collections.Generic;
using System.IO;
using Core.Interfaces;
using Data.Items;
using Data.Shop;
using Entities;
using Environment.Herbs;
using GameAudio;
using Gameplay.Dungeon;
using Gameplay.Resources;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlavicLands.EditorTools
{
    /// <summary>
    /// One-click, idempotent setup for Phase 6 (run with the Village scene open):
    ///  - Resources/Audio/SoundLibrary asset with an (empty) slot for every sound, cry, music track and ambience
    ///    - leave a slot empty and the game synthesises a placeholder,
    ///  - a VillageZone trigger around the village NPCs (village music inside, forest music outside),
    ///  - medicinal herbs next to every third forest tree + the Herb item that the trader buys.
    /// Day / night and weather need no scene setup (created at runtime).
    /// </summary>
    public static class Phase6Setup
    {
        private const string LibraryPath = "Assets/Resources/Audio/SoundLibrary.asset";
        private const string HerbItemPath = "Assets/Data/Items/Item_Herb.asset";
        private const string ItemDatabasePath = "Assets/Data/Items/ItemDatabase.asset";
        private const string ShopMarketPath = "Assets/Data/Shop/Shop_Market.asset";
        private const string ParentName = "Phase 6";

        private static readonly string[] CreatureKinds =
        {
            "Wolf", "Bear", "Eagle", "Stag", "Rabbit",
            "Drekavac", "Rusalka", "Milosnica", "Nezit", "Talason", "Psoglav", "Vampir", "Todorac", "Lesi", "Ala",
            "Patuljak", "Zmaj"
        };

        [MenuItem("Slavic Lands/Setup Phase 6", priority = 5)]
        public static void RunSetup()
        {
            SetupSoundLibrary();
            SetupHerbItem();
            AssetDatabase.SaveAssets();

            SetupScene();
            Debug.Log("[Slavic Lands] Phase 6 setup complete. Save the scene (Ctrl+S). Drop real audio clips into Assets/Resources/Audio/SoundLibrary.");
        }

        // --- AUDIO ---

        private static void SetupSoundLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrarySO>(LibraryPath);
            if (library == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath) ?? "Assets");
                library = ScriptableObject.CreateInstance<SoundLibrarySO>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            // Only add missing slots - assigned clips are never touched.
            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
                if (library.Get(id) == null)
                    library.Sfx.Add(new SoundLibrarySO.SfxEntry { Id = id });

            foreach (var kind in CreatureKinds)
                if (library.GetCry(kind) == null)
                    library.Cries.Add(new SoundLibrarySO.CryEntry { Kind = kind });

            foreach (MusicTrack track in System.Enum.GetValues(typeof(MusicTrack)))
                if (track != MusicTrack.None && library.Get(track) == null)
                    library.Music.Add(new SoundLibrarySO.MusicEntry { Track = track });

            foreach (AmbienceId id in System.Enum.GetValues(typeof(AmbienceId)))
                if (library.Get(id) == null)
                    library.Ambience.Add(new SoundLibrarySO.AmbienceEntry { Id = id });

            EditorUtility.SetDirty(library);
        }

        // --- HERB ITEM ---

        private static void SetupHerbItem()
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemSO>(HerbItemPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemSO>();
                AssetDatabase.CreateAsset(item, HerbItemPath);
                var so = new SerializedObject(item);
                so.FindProperty("_itemId").stringValue = "Item_Herb";
                so.FindProperty("_itemName").stringValue = "Lekovita biljka";
                so.FindProperty("_description").stringValue = "Raste u šumi. Kuvarica od 3 biljke pravi napitak zdravlja.";
                so.FindProperty("_category").enumValueIndex = (int)ItemCategory.RawResource;
                so.FindProperty("_buyPrice").intValue = 6;
                so.FindProperty("_sellPrice").intValue = 2;
                so.FindProperty("_isRawResource").boolValue = true;
                so.FindProperty("_resourceType").intValue = (int)ResourceType.Herb;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db != null)
            {
                db.RegisterItem(item);
                EditorUtility.SetDirty(db);
            }

            var market = AssetDatabase.LoadAssetAtPath<ShopSO>(ShopMarketPath);
            if (market == null) return;

            var shop = new SerializedObject(market);
            var list = shop.FindProperty("_items");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Item").objectReferenceValue == item)
                    return;

            list.arraySize++;
            var e = list.GetArrayElementAtIndex(list.arraySize - 1);
            e.FindPropertyRelative("Item").objectReferenceValue = item;
            e.FindPropertyRelative("OverridePrices").boolValue = false;
            e.FindPropertyRelative("BuyPrice").intValue = item.BuyPrice;
            e.FindPropertyRelative("SellPrice").intValue = item.SellPrice;
            e.FindPropertyRelative("CanBuy").boolValue = false;
            e.FindPropertyRelative("CanSell").boolValue = true;
            e.FindPropertyRelative("IsUnlimited").boolValue = true;
            e.FindPropertyRelative("Stock").intValue = 99;
            shop.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(market);
        }

        // --- SCENE ---

        private static void SetupScene()
        {
            var npcs = Object.FindObjectsByType<NPCDialogueTrigger>(FindObjectsInactive.Include);
            var manager = Object.FindAnyObjectByType<DungeonManager>();
            if (npcs.Length == 0 && manager == null)
            {
                Debug.LogWarning("[Slavic Lands] Open the Village scene and run Setup Phase 6 again for the scene part.");
                return;
            }

            var parent = GameObject.Find(ParentName);
            if (parent == null)
            {
                parent = new GameObject(ParentName);
                Undo.RegisterCreatedObjectUndo(parent, ParentName);
            }

            // Village zone: box around every NPC that talks, padded.
            if (Object.FindAnyObjectByType<VillageZone>(FindObjectsInactive.Include) == null && npcs.Length > 0)
            {
                var bounds = new Bounds(npcs[0].transform.position, Vector3.zero);
                foreach (var npc in npcs) bounds.Encapsulate(npc.transform.position);

                var zone = new GameObject("Zona sela (muzika)");
                zone.transform.SetParent(parent.transform, true);
                zone.transform.position = bounds.center;
                var box = zone.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(bounds.size.x + 16f, Mathf.Max(14f, bounds.size.y + 10f));
                zone.AddComponent<VillageZone>();
                Undo.RegisterCreatedObjectUndo(zone, "Village zone");
            }

            // Herbs next to every third surface tree.
            if (Object.FindAnyObjectByType<HerbPlant>(FindObjectsInactive.Include) == null)
            {
                var trees = new List<Resource>();
                foreach (var resource in Object.FindObjectsByType<Resource>(FindObjectsSortMode.None))
                {
                    if (resource.ResourceSO == null || !resource.ResourceSO.ToolType.Contains(ToolType.Axe)) continue;
                    if (manager != null && resource.transform.IsChildOf(manager.transform)) continue;
                    trees.Add(resource);
                }
                trees.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

                int created = 0;
                for (int i = 1; i < trees.Count && created < 10; i += 3)
                {
                    CreateHerb(parent.transform, trees[i].transform.position + new Vector3(1.6f, 0f, 0f));
                    created++;
                }

                if (created == 0)
                    Debug.LogWarning("[Slavic Lands] No forest trees found for herbs - use Slavic Lands/Create Herb to place them by hand.");
            }

            EditorSceneManager.MarkSceneDirty(parent.scene);
        }

        private static GameObject CreateHerb(Transform parent, Vector3 position)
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
            return go;
        }

        [MenuItem("Slavic Lands/Create Herb", priority = 20)]
        public static void CreateHerbAtView()
        {
            var view = SceneView.lastActiveSceneView;
            Vector3 position = view != null ? view.pivot : Vector3.zero;
            position.z = 0f;
            var parent = GameObject.Find(ParentName);
            Selection.activeGameObject = CreateHerb(parent != null ? parent.transform : null, position);
        }
    }
}
