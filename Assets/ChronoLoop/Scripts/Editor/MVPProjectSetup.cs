using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ChronoLoop;
using ChronoLoop.Campaign;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.Narrative;

namespace ChronoLoop.Editor
{
    /// <summary>Creates a deterministic, wired MVP test scene and its small set of data assets.</summary>
    public static class MVPProjectSetup
    {
        private const string Root = "Assets/ChronoLoop";
        private const string Models = Root + "/Art/Models";
        private const string Data = Root + "/Data";
        private const string ScenePath = Root + "/Scenes/ChronoLoop_MVP.unity";
        private const float BoardCellSize = 1f;
        /// <summary>Share of the generated route that is laid at the start; the player completes the rest with Road cards.</summary>
        private const float RoutePrebuiltFraction = 0.7f;

        [MenuItem("Chrono-Loop/Build MVP Test Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Chrono-Loop MVP", "Stop Play Mode before rebuilding the scene.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!URPMaterialRepair.EnsureMaterialAssets())
                return;

            // Open the new scene before any data asset is created. Switching scenes later makes Unity
            // unload the freshly created ScriptableObjects, and every reference assigned to them
            // below would silently become "None" (empty deck, no waves, no tower data).
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject grass = FindModel("01_Grass_Tile");
            GameObject dirt = FindModel("02_Dirt_Tile");
            GameObject road = FindModel("03_Cobblestone_Road_Tile");
            GameObject tree = FindModel("04_Pine_Tree");
            GameObject rock = FindModel("05_Rock");
            GameObject towerVisual = FindModel("06_Archer_Tower");
            GameObject citadelVisual = FindModel("07_Citadel");
            GameObject goblinVisual = FindModel("09_Goblin_Enemy");

            if (grass == null || dirt == null || road == null || tree == null ||
                rock == null || towerVisual == null || citadelVisual == null || goblinVisual == null)
            {
                EditorUtility.DisplayDialog("Chrono-Loop MVP",
                    "Import the nine GLB models into Assets/ChronoLoop/Art/Models using glTFast or another compatible importer, then run this command again.",
                    "OK");
                return;
            }

            // Detect how the imported models must be rotated so tiles lie flat and objects stand upright.
            ModelFit.Calibrate(grass);

            EnsureFolder(Root + "/Data");
            EnsureFolder(Data + "/Cards");
            EnsureFolder(Data + "/Towers");
            EnsureFolder(Data + "/Enemies");
            EnsureFolder(Data + "/Waves");
            EnsureFolder(Data + "/Narrative");
            EnsureFolder(Data + "/Campaign");
            EnsureFolder(Data + "/Citadel");
            EnsureFolder(Data + "/_LegacyBackups");
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/Scenes");

            SynergyConfigSO synergyConfig = GetOrCreateAsset<SynergyConfigSO>(Data + "/SynergyConfig.asset");
            EditorUtility.SetDirty(synergyConfig);

            TileDataSO roadCard = CreateTile("Card_Road", "Road Fragment", TileType.Road, 1, road,
                "Lay one road piece at the end of the route. Complete the route to start the waves.");
            TileDataSO forestCard = CreateTile("Card_Forest", "Age of Bloom", TileType.Forest, 2, tree,
                "Ancient Grove: link 3+ forests and nearby towers gain +20% range.");
            TileDataSO mountainCard = CreateTile("Card_Mountain", "Ancient Ridge", TileType.Mountain, 2, rock,
                "Mountain Fortress: towers beside a mountain deal +15% damage (max 2 mountains).");
            TileDataSO swampCard = CreateTile("Card_Swamp", "Rotfen", TileType.Swamp, 2, dirt,
                "Plague Marsh: link 2+ swamps and enemies walking beside them burn and slow.");
            TileDataSO crystalCard = CreateTile("Card_Crystal", "Time Crystal", TileType.Crystal, 3, rock,
                "Crystal Resonance: link 2+ crystals and magic towers within 2 cells deal +20% damage.");
            TileDataSO ruinsCard = CreateTile("Card_Ruins", "Forgotten Ruin", TileType.Ruins, 2, rock,
                "Forgotten Ruins: towers within 2 cells attack 12% faster per ruin (max 3).", 2, 0f, 0, 2);
            TileDataSO riftCard = CreateTile("Card_Anomaly", "Chrono Rift", TileType.Anomaly, 3, rock,
                "Enemies within 2 cells of the rift move 35% slower. Bends time: +4 entropy.", 2, 0.35f, 4, 3);
            TileDataSO wellCard = CreateTile("Card_Structure", "Mana Well", TileType.Structure, 3, rock,
                "Adds +0.5 mana per second while it stands (all wells together: max +2).", 0, 0.5f, 0, 4);

            List<TowerDataSO> towerOptions = CreateTowerSet(towerVisual);
            TowerDataSO towerData = towerOptions[0];

            EnemyDataSO[] enemies = CreateEnemySet();
            List<WaveConfigSO> waveList = CreateWaves(enemies);
            List<TileDataSO> deckCards = new List<TileDataSO>();
            // Road cards only make sense while part of the route is left for the player to build.
            if (RoutePrebuiltFraction < 0.999f)
                for (int i = 0; i < 8; i++) deckCards.Add(roadCard);
            AddCopies(deckCards, forestCard, 3);
            AddCopies(deckCards, mountainCard, 2);
            AddCopies(deckCards, swampCard, 2);
            AddCopies(deckCards, crystalCard, 2);
            AddCopies(deckCards, ruinsCard, 2);
            AddCopies(deckCards, riftCard, 1);
            AddCopies(deckCards, wellCard, 1);

            GameObject scenePrefab = CreateEnemyPrefab(goblinVisual);
            foreach (EnemyDataSO enemy in enemies)
            {
                enemy.prefab = scenePrefab;
                EditorUtility.SetDirty(enemy);
            }
            AssetDatabase.SaveAssets();

            GameObject root = new GameObject("ChronoLoop_MVP_Runtime");

            GameObject gridObject = Child(root, "GridSystem");
            GridSystem grid = gridObject.AddComponent<GridSystem>();
            grid.Configure(12, 8, BoardCellSize, grass, dirt, road, tree, rock, towerVisual, citadelVisual);
            grid.ConfigureTowerDefinition(towerData);

            GameObject roadObject = Child(root, "RoadBuilder");
            RoadBuilder roads = roadObject.AddComponent<RoadBuilder>();
            roads.Initialize(grid);
            roads.ConfigureRoute(RoutePrebuiltFraction);

            GameObject synergyObject = Child(root, "SynergySystem");
            SynergySystem synergy = synergyObject.AddComponent<SynergySystem>();
            SetObject(synergy, "config", synergyConfig);
            synergy.Initialize(grid);

            GameObject resourceObject = Child(root, "ResourceManager");
            ResourceManager resources = resourceObject.AddComponent<ResourceManager>();

            GameObject deckObject = Child(root, "DeckController");
            DeckController deck = deckObject.AddComponent<DeckController>();
            SetObject(deck, "startingDeck", deckCards);

            GameObject buildObject = Child(root, "BuildController");
            BuildController build = buildObject.AddComponent<BuildController>();
            build.Initialize(grid, roads, synergy);
            build.ConfigureCards(deck, resources);
            build.ConfigureTowers(towerOptions);

            GridPointerInput pointer = Child(root, "GridPointerInput").AddComponent<GridPointerInput>();
            pointer.Initialize(grid, build);

            GameObject citadelObject = Child(root, "Citadel_Runtime");
            citadelObject.transform.position = grid.CellToWorld(grid.CitadelCell);
            CitadelHealth citadel = citadelObject.AddComponent<CitadelHealth>();

            GameObject timeObject = Child(root, "TimeLoopManager");
            TimeLoopManager timeLoop = timeObject.AddComponent<TimeLoopManager>();
            EntropyConfigSO entropyConfig = GetOrCreateAsset<EntropyConfigSO>(Data + "/EntropyConfig.asset");
            EditorUtility.SetDirty(entropyConfig);
            SetObject(timeLoop, "entropyConfig", entropyConfig);

            GameObject waveObject = Child(root, "WaveDirector");
            WaveDirector waves = waveObject.AddComponent<WaveDirector>();
            SetObject(waves, "waves", waveList);
            SetObject(waves, "grid", grid);
            SetObject(waves, "roadBuilder", roads);
            SetObject(waves, "citadel", citadel);
            
            // Entropy sources and effects (rifts, cell mutation, echoes). Finds its dependencies at runtime.
            Child(root, "EntropyDirector").AddComponent<EntropyDirector>();

            GameObject sessionObject = Child(root, "RunSessionController");
            RunSessionController session = sessionObject.AddComponent<RunSessionController>();
            SetObject(session, "timeLoop", timeLoop);
            SetObject(session, "waveDirector", waves);
            SetObject(session, "citadelHealth", citadel);
            SetObject(session, "roads", roads);
            SetObject(session, "grid", grid);
            SetObject(session, "synergy", synergy);
            SetObject(session, "resources", resources);
            SetObject(session, "deck", deck);
            SetObject(session, "build", build);

            GameObject narrativeObject = Child(root, "NarrativeManager");
            NarrativeManager narrative = narrativeObject.AddComponent<NarrativeManager>();
            NarrativeEventDefinition elianaEvent = CreateElianaEvent();
            SetObject(narrative, "events", new List<NarrativeEventDefinition> { elianaEvent });

            GameObject campaignObject = Child(root, "CampaignManager");
            CampaignManager campaign = campaignObject.AddComponent<CampaignManager>();
            ChapterDefinition[] chapters = CreateChapters();
            EndingDefinition[] endings = CreateEndings();
            SetObject(campaign, "chapters", new List<ChapterDefinition>(chapters));
            SetObject(campaign, "endings", new List<EndingDefinition>(endings));

            GameObject citadelManagerObject = Child(root, "CitadelManager");
            CitadelManager citadelManager = citadelManagerObject.AddComponent<CitadelManager>();
            citadelManagerObject.AddComponent<CitadelCannon>();
            citadelManagerObject.AddComponent<CitadelVisuals>();
            SetObject(citadelManager, "buildings", new List<CitadelBuildingDefinition>(CreateCitadelBuildings()));

            GameObject hudObject = Child(root, "GameHud");
            hudObject.AddComponent<GameHud>();

            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
            }

            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 140f;
            camera.gameObject.tag = "MainCamera";
            IsometricCameraRig cameraRig = camera.GetComponent<IsometricCameraRig>();
            if (cameraRig == null) cameraRig = camera.gameObject.AddComponent<IsometricCameraRig>();
            cameraRig.Initialize(camera, grid);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.065f, 0.09f);

            if (camera.GetComponent<AudioListener>() == null)
                camera.gameObject.AddComponent<AudioListener>();

            Light light = Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
                light.intensity = 1.2f;
                DayNightCycle dayNight = light.gameObject.AddComponent<DayNightCycle>();
                SetObject(dayNight, "directionalLight", light);
            }
            Child(root, "GameSpeed").AddComponent<GameSpeed>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Could not save generated scene to " + ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;

            EditorUtility.DisplayDialog("Chrono-Loop MVP ready",
                "Created " + ScenePath + "\n\nControls:\n1-5 or click a card: select it, then click a highlighted cell to play it\nX: discard the selected card (+1 mana)\nT: tower mode (gold). Tab: next tower type. Click a tower to upgrade it\nBackspace: take back the last road piece you laid\nF1: debug tools (free road/forest/rock/erase, F6 auto-route)\nMouse wheel: zoom, right-drag: pan, Home: reset view\n\nPart of the road is laid for you. Finish it with Road cards to start the waves, then shape the land with terrain cards and build towers next to the synergies. Press R after a run ends to begin the next time loop.",
                "OK");
        }

        private static GameObject FindModel(string name)
        {
            string[] ids = AssetDatabase.FindAssets(name + " t:Model", new[] { Models });
            if (ids.Length == 0) ids = AssetDatabase.FindAssets(name, new[] { Models });
            foreach (string id in ids)
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset != null) return asset;
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string name = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static GameObject Child(GameObject parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static void SetObject(Object target, string property, Object value)
        {
            if (target == null)
                throw new System.ArgumentNullException(nameof(target));

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null || field.propertyType != SerializedPropertyType.ObjectReference)
                throw new System.InvalidOperationException(
                    "Serialized object reference field '" + property + "' was not found on " + target.GetType().Name);

            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetObject<T>(Object target, string property, List<T> values) where T : Object
        {
            if (target == null)
                throw new System.ArgumentNullException(nameof(target));
            if (values == null)
                throw new System.ArgumentNullException(nameof(values));

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(property);
            if (array == null || !array.isArray)
                throw new System.InvalidOperationException(
                    "Serialized list field '" + property + "' was not found on " + target.GetType().Name);

            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                asset.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                return asset;
            }

            if (System.IO.File.Exists(path))
            {
                string backupFolder = Data + "/_LegacyBackups";
                EnsureFolder(backupFolder);
                // Keep the backup outside Unity's native .asset importer so obsolete
                // MonoScript GUIDs inside the backup cannot produce new missing-script warnings.
                string backupPath = AssetDatabase.GenerateUniqueAssetPath(
                    backupFolder + "/" + System.IO.Path.GetFileNameWithoutExtension(path) + "_legacy.asset.disabled");
                string error = AssetDatabase.MoveAsset(path, backupPath);
                if (!string.IsNullOrEmpty(error))
                    throw new System.InvalidOperationException(
                        "Could not preserve legacy generated asset '" + path + "': " + error);
                Debug.LogWarning("Moved incompatible generated asset to " + backupPath);
            }

            string folder = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(folder);
            asset = ScriptableObject.CreateInstance<T>();
            asset.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void AddCopies(List<TileDataSO> list, TileDataSO card, int count)
        {
            for (int i = 0; i < count; i++) list.Add(card);
        }

        private static TileDataSO CreateTile(string file, string title, TileType type, int cost, GameObject visual,
            string description, int radius = 2, float magnitude = 0f, int entropy = 0, int cartographerLevel = 1)
        {
            string path = Data + "/Cards/" + file + ".asset";
            TileDataSO asset = GetOrCreateAsset<TileDataSO>(path);
            asset.id = file;
            asset.displayName = title;
            asset.type = type;
            asset.manaCost = cost;
            asset.visualPrefab = visual;
            asset.synergyRules = description;
            asset.effectRadius = radius;
            asset.effectMagnitude = magnitude;
            asset.entropyCost = entropy;
            asset.requiredCartographerLevel = cartographerLevel;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Four tower families, three tiers each. Returns the tier-1 asset of every family.</summary>
        private static List<TowerDataSO> CreateTowerSet(GameObject model)
        {
            var set = new List<TowerDataSO>();

            // Archer: fast, cheap, single target, hits air.
            set.Add(CreateTowerChain("ArcherTower", "tower_archer", "Archer Tower", AttackType.Physical, model,
                40, new[] { 50, 80 }, new[] { 8f, 12f, 18f }, new[] { 1.2f, 1.4f, 1.7f }, new[] { 3.6f, 3.9f, 4.2f },
                TargetPriority.First, true, 10f, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f },
                StatusEffectType.None, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f },
                Color.clear, new Color(0.95f, 0.85f, 0.55f)));

            // Mage: magic splash, slow fire rate.
            set.Add(CreateTowerChain("MageTower", "tower_mage", "Mage Tower", AttackType.Magic, model,
                60, new[] { 70, 110 }, new[] { 14f, 22f, 34f }, new[] { 0.7f, 0.75f, 0.8f }, new[] { 3.2f, 3.4f, 3.6f },
                TargetPriority.First, true, 6.5f, new[] { 0.9f, 1.1f, 1.3f }, new[] { 0f, 0f, 0f },
                StatusEffectType.None, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f },
                new Color(0.58f, 0.32f, 0.88f), new Color(0.75f, 0.45f, 1f)));

            // Ballista: ground only, huge single hit, ignores part of the armor, prefers the toughest enemy.
            set.Add(CreateTowerChain("Ballista", "tower_ballista", "Ballista", AttackType.Siege, model,
                70, new[] { 90, 140 }, new[] { 40f, 65f, 100f }, new[] { 0.35f, 0.4f, 0.45f }, new[] { 5f, 5.4f, 5.8f },
                TargetPriority.Strongest, false, 16f, new[] { 0f, 0f, 0f }, new[] { 0.5f, 0.6f, 0.7f },
                StatusEffectType.None, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f },
                new Color(0.55f, 0.56f, 0.62f), new Color(0.85f, 0.85f, 0.9f)));

            // Frost: low damage, slows whatever it hits.
            set.Add(CreateTowerChain("FrostTower", "tower_frost", "Frost Tower", AttackType.Magic, model,
                50, new[] { 60, 100 }, new[] { 4f, 6f, 9f }, new[] { 1f, 1.1f, 1.2f }, new[] { 3.4f, 3.6f, 3.8f },
                TargetPriority.First, true, 8f, new[] { 0f, 0f, 0f }, new[] { 0f, 0f, 0f },
                StatusEffectType.Slow, new[] { 0.4f, 0.5f, 0.6f }, new[] { 2f, 2.5f, 3f },
                new Color(0.35f, 0.68f, 1f), new Color(0.6f, 0.85f, 1f)));

            return set;
        }

        private static TowerDataSO CreateTowerChain(string file, string id, string title, AttackType type, GameObject model,
            int buildCost, int[] upgradeCost, float[] damage, float[] rate, float[] range,
            TargetPriority targeting, bool canTargetAir, float projectileSpeed, float[] splash, float[] penetration,
            StatusEffectType effect, float[] effectMagnitude, float[] effectDuration, Color tint, Color projectileColor)
        {
            TowerDataSO next = null;
            for (int tier = 2; tier >= 0; tier--)
            {
                string path = Data + "/Towers/" + file + (tier == 0 ? "" : "_L" + (tier + 1)) + ".asset";
                TowerDataSO asset = GetOrCreateAsset<TowerDataSO>(path);
                asset.id = tier == 0 ? id : id + "_l" + (tier + 1);
                asset.displayName = tier == 0 ? title : title + " L" + (tier + 1);
                asset.attackType = type;
                asset.prefab = model;
                asset.buildCost = buildCost;
                asset.upgradeCost = tier < 2 ? upgradeCost[tier] : 0;
                asset.damage = damage[tier];
                asset.attacksPerSecond = rate[tier];
                asset.range = range[tier];
                asset.targeting = targeting;
                asset.canTargetAir = canTargetAir;
                asset.projectileSpeed = projectileSpeed;
                asset.splashRadius = splash[tier];
                asset.armorPenetration = penetration[tier];
                asset.statusEffect = effect;
                asset.statusMagnitude = effectMagnitude[tier];
                asset.statusDuration = effectDuration[tier];
                asset.tint = tint;
                asset.projectileColor = projectileColor;
                asset.nextTier = next;
                EditorUtility.SetDirty(asset);
                next = asset;
            }
            return next;
        }

        private static EnemyDataSO CreateEnemy(string file, string id, string title, float hp, float speed,
            float physicalArmor, float magicalArmor, int gold, int leak, MovementType movement, float scale, Color tint)
        {
            EnemyDataSO asset = GetOrCreateAsset<EnemyDataSO>(Data + "/Enemies/" + file + ".asset");
            asset.id = id;
            asset.displayName = title;
            asset.hp = hp;
            asset.speed = speed;
            asset.physicalArmor = physicalArmor;
            asset.magicalArmor = magicalArmor;
            asset.goldReward = gold;
            asset.leakDamage = leak;
            asset.movement = movement;
            asset.visualScale = scale;
            asset.tint = tint;
            asset.regenPerSecond = 0f;
            asset.controlResistance = 0f;
            asset.enrageHealthFraction = 0f;
            asset.enrageSpeedMultiplier = 1f;
            asset.isBoss = false;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Order: Raider, Skitterling, Brute, Hexwing, Mireling, Warden.</summary>
        private static EnemyDataSO[] CreateEnemySet()
        {
            EnemyDataSO raider = CreateEnemy("AshenRaider", "enemy_ashen_raider", "Ashen Raider",
                28f, 1.25f, 1f, 0f, 8, 1, MovementType.Ground, 1f, Color.clear);

            EnemyDataSO skitterling = CreateEnemy("Skitterling", "enemy_skitterling", "Skitterling",
                12f, 2.3f, 0f, 0f, 4, 1, MovementType.Ground, 0.6f, new Color(0.85f, 0.75f, 0.3f));

            EnemyDataSO brute = CreateEnemy("IronBrute", "enemy_iron_brute", "Iron Brute",
                90f, 0.8f, 6f, 1f, 16, 2, MovementType.Ground, 1.4f, new Color(0.45f, 0.5f, 0.58f));

            EnemyDataSO hexwing = CreateEnemy("Hexwing", "enemy_hexwing", "Hexwing",
                22f, 1.6f, 0f, 3f, 10, 1, MovementType.Air, 0.8f, new Color(0.7f, 0.3f, 0.75f));

            EnemyDataSO mireling = CreateEnemy("Mireling", "enemy_mireling", "Mireling",
                40f, 1.1f, 0f, 4f, 12, 1, MovementType.Ground, 1f, new Color(0.3f, 0.55f, 0.3f));
            mireling.regenPerSecond = 3f;
            mireling.controlResistance = 0.25f;

            EnemyDataSO warden = CreateEnemy("LoopWarden", "enemy_loop_warden", "Warden of the Loop",
                600f, 0.7f, 4f, 4f, 120, 10, MovementType.Ground, 2.2f, new Color(0.85f, 0.2f, 0.25f));
            warden.isBoss = true;
            warden.controlResistance = 0.6f;
            warden.enrageHealthFraction = 0.5f;
            warden.enrageSpeedMultiplier = 1.4f;

            EditorUtility.SetDirty(mireling);
            EditorUtility.SetDirty(warden);
            return new[] { raider, skitterling, brute, hexwing, mireling, warden };
        }

        private static GameObject CreateEnemyPrefab(GameObject visual)
        {
            const string path = Root + "/Prefabs/EnemyBase.prefab";

            GameObject prefabRoot = new GameObject("EnemyBase");
            prefabRoot.AddComponent<EnemyController>();

            GameObject model = PrefabUtility.InstantiatePrefab(visual) as GameObject;
            if (model == null)
                model = Object.Instantiate(visual);

            model.name = visual.name;
            model.transform.SetParent(prefabRoot.transform, false);
            ModelFit.Apply(model.transform, BoardCellSize);
            model.transform.localPosition = Vector3.zero;
            ModelMaterialBinder.Apply(model, "Enemy");

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
            Object.DestroyImmediate(prefabRoot);

            if (saved == null)
                throw new System.InvalidOperationException("Could not create enemy prefab at " + path);

            return saved;
        }

        private static WaveConfigSO.Spawn Spawn(EnemyDataSO enemy, int count, float delay, float interval, float hpMultiplier = 1f) =>
            new WaveConfigSO.Spawn { enemy = enemy, count = count, delay = delay, interval = interval, hpMultiplier = hpMultiplier };

        private static WaveConfigSO CreateWave(int number, bool boss, params WaveConfigSO.Spawn[] spawns)
        {
            WaveConfigSO asset = GetOrCreateAsset<WaveConfigSO>(Data + "/Waves/Wave_" + number.ToString("00") + ".asset");
            asset.wave = number;
            asset.bossWave = boss;
            asset.spawns = new List<WaveConfigSO.Spawn>(spawns);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <param name="e">Enemy set in CreateEnemySet order.</param>
        private static List<WaveConfigSO> CreateWaves(EnemyDataSO[] e)
        {
            EnemyDataSO raider = e[0], skitterling = e[1], brute = e[2], hexwing = e[3], mireling = e[4], warden = e[5];
            return new List<WaveConfigSO>
            {
                CreateWave(1, false, Spawn(raider, 5, 0.5f, 1.2f)),
                CreateWave(2, false, Spawn(raider, 6, 0.5f, 1.1f), Spawn(skitterling, 8, 2f, 0.5f)),
                CreateWave(3, false, Spawn(raider, 4, 0.5f, 1.0f), Spawn(brute, 2, 2f, 2.5f), Spawn(skitterling, 6, 2f, 0.45f)),
                CreateWave(4, false, Spawn(hexwing, 5, 0.5f, 1.2f), Spawn(mireling, 4, 3f, 1.6f), Spawn(brute, 2, 3f, 2.5f)),
                CreateWave(5, true, Spawn(brute, 3, 0.5f, 2f), Spawn(hexwing, 4, 2f, 1f), Spawn(warden, 1, 4f, 1f))
            };
        }

        private static NarrativeEventDefinition CreateElianaEvent()
        {
            string path = Data + "/Narrative/Eliana_Remembers.asset";
            NarrativeEventDefinition asset = GetOrCreateAsset<NarrativeEventDefinition>(path);
            asset.eventId = "eliana_remembers_loop_2";
            asset.title = "Элиана помнит";
            asset.summary = "«Ты снова вернулся. На этот раз я помню больше, чем должна. Библиотека Цитадели хранит следы предыдущих итераций».";
            asset.triggerOnce = true;
            asset.conditions = new List<NarrativeCondition>
            {
                new NarrativeCondition { type = NarrativeConditionType.MinimumLoopCount, value = 2 }
            };
            asset.unlockLoreIds = new List<string> { "lore_the_citadel_remembers" };
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ChapterDefinition[] CreateChapters()
        {
            string[] ids = { "chapter_last_bastion", "chapter_frozen_past", "chapter_machine_remembers", "chapter_beyond_time", "chapter_last_iteration" };
            string[] names = { "Последний бастион", "Замёрзшее прошлое", "Механизм, который помнит", "За пределами времени", "Последняя итерация" };
            ChapterDefinition[] result = new ChapterDefinition[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                string path = Data + "/Campaign/" + ids[i] + ".asset";
                ChapterDefinition asset = GetOrCreateAsset<ChapterDefinition>(path);
                asset.chapterId = ids[i];
                asset.displayName = names[i];
                asset.unlockedByDefault = i == 0;
                asset.minimumLoops = i == 0 ? 0 : i + 1;
                asset.minimumBossVictories = i == 0 ? 0 : i - 1;
                asset.requiredLoreIds = i >= 2 ? new List<string> { "lore_the_citadel_remembers" } : new List<string>();
                asset.requiredChapterIds = i >= 2 ? new List<string> { ids[i - 1] } : new List<string>();
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            return result;
        }

        private static EndingDefinition[] CreateEndings()
        {
            string[] ids = { "ending_new_dawn", "ending_eternal_cycle", "ending_end_of_time" };
            string[] names = { "Новый рассвет", "Вечный цикл", "Конец времени" };
            EndingDefinition[] result = new EndingDefinition[3];
            for (int i = 0; i < result.Length; i++)
            {
                string path = Data + "/Campaign/" + ids[i] + ".asset";
                EndingDefinition asset = GetOrCreateAsset<EndingDefinition>(path);
                asset.endingId = ids[i];
                asset.displayName = names[i];
                asset.minimumLoops = 5;
                asset.minimumBossVictories = i;
                asset.requiredLoreIds = new List<string> { "lore_the_citadel_remembers" };
                asset.requiredCompletedChapterIds = new List<string> { "chapter_last_iteration" };
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            return result;
        }

        /// <summary>The six Citadel modules. Each effect grows linearly with the level above 1; costs are in chronoshards.</summary>
        private static CitadelBuildingDefinition[] CreateCitadelBuildings()
        {
            var result = new List<CitadelBuildingDefinition>
            {
                CreateModule("central_tower", "Central Tower", "The Citadel's own keep: more hit points and, from level 2, a cannon that fires at enemies close to it.",
                    new Color(0.95f, 0.45f, 0.30f), Effect(CitadelEffectType.CitadelMaxHp, 5f), Effect(CitadelEffectType.CitadelCannonDamage, 6f)),
                CreateModule("magic_core", "Magic Core", "Feeds the card economy: faster mana and more of it at the start of a loop.",
                    new Color(0.35f, 0.65f, 1.00f), Effect(CitadelEffectType.ManaPerSecond, 0.25f), Effect(CitadelEffectType.StartingMana, 1f)),
                CreateModule("arsenal", "Arsenal", "Better weapons for every tower, and cheaper upgrades.",
                    new Color(0.85f, 0.85f, 0.90f), Effect(CitadelEffectType.TowerDamagePercent, 6f), Effect(CitadelEffectType.TowerUpgradeDiscountPercent, 8f)),
                CreateModule("time_altar", "Altar of Time", "Tames entropy: less of it is carried into the next loop and more towers become heirlooms.",
                    new Color(0.75f, 0.35f, 1.00f), Effect(CitadelEffectType.HeirloomTowers, 0.5f), Effect(CitadelEffectType.EntropyCarryReductionPercent, 15f), Effect(CitadelEffectType.StartingEntropyReduction, 1f)),
                CreateModule("treasury", "Treasury", "More gold to start with and from every kill, and extra chronoshards for finishing a loop.",
                    new Color(1.00f, 0.82f, 0.25f), Effect(CitadelEffectType.StartingGold, 25f), Effect(CitadelEffectType.KillGoldPercent, 5f), Effect(CitadelEffectType.CompletionShards, 0.5f)),
                CreateModule("cartographer_hall", "Cartographer's Hall", "Cards arrive faster, more of the road is laid for you, and stronger cards (Ruins, Chrono Rift, Mana Well) join the deck.",
                    new Color(0.40f, 0.90f, 0.55f), Effect(CitadelEffectType.DrawIntervalReduction, 0.25f), Effect(CitadelEffectType.RoutePrebuiltPercent, 5f))
            };
            return result.ToArray();
        }

        private static CitadelEffect Effect(CitadelEffectType type, float perLevel) => new CitadelEffect { type = type, perLevel = perLevel };

        private static CitadelBuildingDefinition CreateModule(string id, string title, string description, Color color, params CitadelEffect[] effects)
        {
            CitadelBuildingDefinition asset = GetOrCreateAsset<CitadelBuildingDefinition>(Data + "/Citadel/" + id + ".asset");
            asset.buildingId = id;
            asset.displayName = title;
            asset.description = description;
            asset.color = color;
            asset.maximumLevel = 5;
            asset.upgradeCosts = new List<int> { 2, 3, 5, 8 };
            asset.effects = new List<CitadelEffect>(effects);
            asset.unlockCardIdsAtMaximumLevel = new List<string>();
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
