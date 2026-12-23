using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.Narrative;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Temporary immediate-mode HUD that makes every system observable before the production UI exists:
    /// status, a clickable card hand, tower selection, synergy legend and a hover inspector.
    /// </summary>
    public sealed class MVPDebugHUD : MonoBehaviour
    {
        private const float CardWidth = 168f;
        private const float CardHeight = 156f;
        private const float CardGap = 10f;

        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private DeckController deck;
        [SerializeField] private BuildController build;
        [SerializeField] private RoadBuilder roads;
        [SerializeField] private CitadelHealth citadel;
        [SerializeField] private WaveDirector waves;
        [SerializeField] private NarrativeManager narrative;
        [SerializeField] private GridSystem grid;
        [SerializeField] private SynergySystem synergy;
        [SerializeField] private GridPointerInput pointer;
        [SerializeField] private EntropyDirector entropy;
        [SerializeField] private CitadelManager modules;
        private bool citadelOpen;
        private LoopPhase lastPhase = LoopPhase.Idle;
        private string citadelMessage;

        private string narrativeTitle;
        private string narrativeText;
        private string feedback;
        private float feedbackUntil;
        private GUIStyle label, small, rich, panel, cardTitle, cardBody, button;
        private static readonly SynergyType[] Legend =
        {
            SynergyType.AncientGrove, SynergyType.CrystalResonance, SynergyType.PlagueMarsh,
            SynergyType.ForgottenRuins, SynergyType.MountainFortress
        };

        private void Awake()
        {
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
            if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
            if (deck == null) deck = FindFirstObjectByType<DeckController>();
            if (build == null) build = FindFirstObjectByType<BuildController>();
            if (roads == null) roads = FindFirstObjectByType<RoadBuilder>();
            if (citadel == null) citadel = FindFirstObjectByType<CitadelHealth>();
            if (waves == null) waves = FindFirstObjectByType<WaveDirector>();
            if (narrative == null) narrative = FindFirstObjectByType<NarrativeManager>();
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (synergy == null) synergy = FindFirstObjectByType<SynergySystem>();
            if (pointer == null) pointer = FindFirstObjectByType<GridPointerInput>();
            if (entropy == null) entropy = FindFirstObjectByType<EntropyDirector>();
            if (modules == null) modules = FindFirstObjectByType<CitadelManager>();
        }

        private void Update()
        {
            if (timeLoop == null) return;

            // The Citadel opens by itself when a loop ends (that is when upgrades are possible) and closes when the next begins.
            if (timeLoop.Phase != lastPhase)
            {
                bool ended = timeLoop.Phase == LoopPhase.Completed || timeLoop.Phase == LoopPhase.Failed;
                if (ended) { citadelOpen = true; citadelMessage = null; }
                if (timeLoop.Phase == LoopPhase.Active) citadelOpen = false;
                lastPhase = timeLoop.Phase;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.cKey.wasPressedThisFrame) citadelOpen = !citadelOpen;
            if (keyboard.escapeKey.wasPressedThisFrame) citadelOpen = false;

            // Debug helpers (F1 enables the debug tools): F7 ends the loop through a collapse, F8 grants shards.
            if (build != null && build.DebugTools)
            {
                if (keyboard.f7Key.wasPressedThisFrame && timeLoop.Phase == LoopPhase.Active) timeLoop.AddEntropy(TimeLoopManager.MaxEntropy);
                if (keyboard.f8Key.wasPressedThisFrame) timeLoop.AddChronoshards(10);
            }
        }

        private void OnEnable()
        {
            if (narrative != null) narrative.EventTriggered += OnNarrativeEvent;
            if (build != null) build.Feedback += OnBuildFeedback;
        }

        private void OnDisable()
        {
            if (narrative != null) narrative.EventTriggered -= OnNarrativeEvent;
            if (build != null) build.Feedback -= OnBuildFeedback;
            UiPointerBlocker.Clear();
        }

        private void OnBuildFeedback(string message)
        {
            feedback = message;
            feedbackUntil = Time.unscaledTime + 4f;
        }

        private void OnNarrativeEvent(NarrativeEventDefinition definition)
        {
            if (definition == null) return;
            narrativeTitle = definition.title;
            narrativeText = definition.summary;
        }

        private string WaveStatus()
        {
            if (waves == null) return "-";
            if (waves.WaitingForRoute) return "build the route to start";
            string progress = waves.CurrentWave + "/" + waves.TotalWaves;
            return waves.SecondsUntilNextWave > 0.05f
                ? progress + "  next in " + Mathf.CeilToInt(waves.SecondsUntilNextWave) + "s"
                : progress;
        }

        private static Color TypeColor(TileType type)
        {
            switch (type)
            {
                case TileType.Road: return new Color(0.55f, 0.55f, 0.58f);
                case TileType.Forest: return new Color(0.25f, 0.62f, 0.30f);
                case TileType.Mountain: return new Color(0.50f, 0.54f, 0.62f);
                case TileType.Swamp: return new Color(0.55f, 0.38f, 0.75f);
                case TileType.Crystal: return new Color(0.25f, 0.72f, 0.82f);
                case TileType.Ruins: return new Color(0.80f, 0.58f, 0.22f);
                case TileType.Anomaly: return new Color(0.78f, 0.28f, 0.92f);
                default: return new Color(0.92f, 0.78f, 0.25f);
            }
        }

        private void BuildStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            small = new GUIStyle(label) { fontSize = 13, wordWrap = true };
            rich = new GUIStyle(small) { richText = true };
            panel = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
            cardTitle = new GUIStyle(label) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            cardBody = new GUIStyle(label) { fontSize = 12, wordWrap = true, alignment = TextAnchor.UpperLeft };
            button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void Frame(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void OnGUI()
        {
            BuildStyles();

            // Scale the whole HUD with the screen so it stays readable at 1440p and above.
            float uiScale = Mathf.Max(1f, Screen.height / 800f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            float uiWidth = Screen.width / uiScale;
            float uiHeight = Screen.height / uiScale;
            UiPointerBlocker.Clear();

            DrawStatus(uiScale);
            DrawTowerPanel(uiScale);
            DrawInspector(uiWidth, uiScale);
            DrawHand(uiWidth, uiHeight, uiScale);
            DrawNarrative(uiWidth, uiHeight);
            if (citadelOpen) DrawCitadel(uiWidth, uiHeight, uiScale);
        }

        // ---- Citadel: permanent upgrades ---------------------------------------------------------

        private void DrawCitadel(float uiWidth, float uiHeight, float uiScale)
        {
            if (modules == null) return;

            var rect = new Rect((uiWidth - 720f) * 0.5f, Mathf.Max(12f, (uiHeight - 520f) * 0.5f), 720f, 520f);
            UiPointerBlocker.Add(rect, uiScale);
            Fill(rect, new Color(0.04f, 0.05f, 0.08f, 0.97f));
            Frame(rect, new Color(1f, 0.85f, 0.3f, 0.8f), 2f);

            GUI.Label(new Rect(rect.x + 14, rect.y + 8, 520, 26),
                "CITADEL  -  stage " + modules.Stage + "/" + CitadelManager.StageCount +
                "   (levels " + modules.TotalLevels + "/" + modules.MaxTotalLevels + ")", cardTitle);
            GUI.Label(new Rect(rect.xMax - 190, rect.y + 8, 176, 26), "Shards: " + modules.Shards, cardTitle);
            string hint = modules.CanUpgradeNow
                ? "Spend chronoshards. Upgrades are permanent and apply from the next loop."
                : "Upgrades are made between loops. Lose, finish or collapse a loop first (F1, then F7 ends it, F8 gives 10 shards).";
            GUI.Label(new Rect(rect.x + 14, rect.y + 36, rect.width - 28, 36), hint, small);

            float y = rect.y + 76f;
            foreach (CitadelBuildingDefinition definition in modules.Buildings)
            {
                if (definition == null) continue;
                DrawModuleRow(new Rect(rect.x + 10, y, rect.width - 20, 62f), definition);
                y += 66f;
            }

            if (!string.IsNullOrEmpty(citadelMessage))
                GUI.Label(new Rect(rect.x + 14, rect.yMax - 58, rect.width - 28, 22), citadelMessage, small);
            if (GUI.Button(new Rect(rect.xMax - 130, rect.yMax - 34, 116, 26), "Close (C)", button)) citadelOpen = false;
        }

        private void DrawModuleRow(Rect row, CitadelBuildingDefinition definition)
        {
            int level = modules.GetLevel(definition.buildingId);
            bool maxed = level >= definition.maximumLevel;
            int cost = modules.NextCost(definition.buildingId);
            Fill(row, new Color(1f, 1f, 1f, 0.05f));
            Fill(new Rect(row.x, row.y, 8f, row.height), definition.color);

            string pips = string.Empty;
            for (int i = 1; i <= definition.maximumLevel; i++) pips += i <= level ? "■" : "□";
            GUI.Label(new Rect(row.x + 14, row.y + 2, 330, 22), definition.displayName + "   " + pips, cardTitle);
            GUI.Label(new Rect(row.x + 14, row.y + 22, row.width - 160, 18), definition.description, cardBody);
            string now = "Now: " + definition.Describe(level);
            string next = maxed ? "Maximum level" : "Next: " + definition.Describe(level + 1);
            GUI.Label(new Rect(row.x + 14, row.y + 40, row.width - 160, 18), now + "   |   " + next, cardBody);

            bool canPay = !maxed && modules.Shards >= cost;
            GUI.enabled = !maxed && modules.CanUpgradeNow && canPay;
            string label = maxed ? "MAX" : "Upgrade (" + cost + ")";
            if (GUI.Button(new Rect(row.xMax - 138, row.y + 14, 128, 32), label, button))
                citadelMessage = Describe(modules.TryUpgrade(definition.buildingId), definition);
            GUI.enabled = true;
        }

        private static string Describe(UpgradeResult result, CitadelBuildingDefinition definition)
        {
            switch (result)
            {
                case UpgradeResult.Ok: return definition.displayName + " upgraded";
                case UpgradeResult.NotEnoughShards: return "Not enough chronoshards";
                case UpgradeResult.LoopActive: return "Upgrades are made between loops";
                case UpgradeResult.MaxLevel: return definition.displayName + " is at its maximum level";
                default: return "Unknown module";
            }
        }

        // ---- top-left: run status --------------------------------------------------------------

        private static Color EntropyColor(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.MinorAnomalies: return new Color(0.55f, 0.80f, 0.35f);
                case EntropyState.CellMutation: return new Color(0.95f, 0.80f, 0.25f);
                case EntropyState.SevereDistortions: return new Color(0.95f, 0.50f, 0.20f);
                case EntropyState.CycleEnding: return new Color(0.90f, 0.20f, 0.25f);
                default: return new Color(0.35f, 0.70f, 0.95f);
            }
        }

        private void DrawEntropyBar()
        {
            if (timeLoop == null) return;
            EntropyConfigSO config = timeLoop.EntropyConfig;
            Rect bar = GUILayoutUtility.GetRect(400f, 16f);
            Fill(bar, new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * timeLoop.CurrentEntropy / TimeLoopManager.MaxEntropy, bar.height),
                EntropyColor(timeLoop.EntropyState));
            if (config != null)
            {
                int[] marks = { config.minorAnomaliesFrom, config.cellMutationFrom, config.severeDistortionsFrom, config.cycleEndingFrom };
                foreach (int mark in marks)
                    Fill(new Rect(bar.x + bar.width * mark / TimeLoopManager.MaxEntropy - 1f, bar.y, 2f, bar.height), new Color(0f, 0f, 0f, 0.7f));
            }
            Frame(bar, new Color(1f, 1f, 1f, 0.35f), 1f);
        }

        private void DrawStatus(float uiScale)
        {
            var rect = new Rect(12, 12, 440, 330);
            UiPointerBlocker.Add(rect, uiScale);
            GUILayout.BeginArea(rect, GUIContent.none, panel);
            GUILayout.Label("Loop " + (timeLoop != null ? timeLoop.CurrentLoopNumber.ToString() : "-") +
                "  " + (timeLoop != null ? timeLoop.Phase.ToString() : "missing") +
                (timeLoop != null && timeLoop.Phase != LoopPhase.Active && timeLoop.Phase != LoopPhase.Idle ? "  (press R)" : "") +
                "  |  Shards " + (timeLoop != null && timeLoop.SaveData != null ? timeLoop.SaveData.citadel.chronoshards.ToString() : "-"), label);
            if (timeLoop != null)
            {
                GUILayout.Label("Entropy " + timeLoop.CurrentEntropy + "/100  " +
                    EntropyConfigSO.Label(timeLoop.EntropyState) +
                    (entropy != null && entropy.ActiveRiftCount > 0 ? "  | rifts " + entropy.ActiveRiftCount : ""), label);
                DrawEntropyBar();
            }
            string mana = resources != null && resources.Wallet != null ? resources.Wallet.Mana.ToString() : "-";
            string manaRate = resources != null ? resources.TotalManaPerSecond.ToString("0.#") : "-";
            GUILayout.Label("Mana " + mana + " (+" + manaRate + "/s)   Gold " +
                (resources != null && resources.Wallet != null ? resources.Wallet.Gold.ToString() : "-"), label);
            GUILayout.Label("Citadel " + (citadel != null ? citadel.HP + "/" + citadel.MaxHP : "-") +
                "   Wave " + WaveStatus(), label);
            GUILayout.Label("Route: " + (roads != null ? roads.Path.Count + " cells, " +
                (roads.IsComplete ? "complete" : "BUILD IT (Road cards, Backspace = undo)") : "missing") +
                "   Enemies " + EnemyRegistry.AliveCount, label);
            GUILayout.Label("Seed " + (grid != null ? grid.WorldSeed.ToString() : "-") +
                "   Mode: " + (build != null ? (build.CardMode ? "CARDS" : build.Mode.ToString().ToUpperInvariant()) : "-") +
                (build != null && build.DebugTools ? "  [DEBUG]" : string.Empty), label);
            if (!string.IsNullOrEmpty(feedback) && Time.unscaledTime < feedbackUntil)
                GUILayout.Label(">> " + feedback, small);
            if (entropy != null)
                for (int i = Mathf.Max(0, entropy.Log.Count - 3); i < entropy.Log.Count; i++)
                    GUILayout.Label("~ " + entropy.Log[i], small);
            GUILayout.Label("1-5 card | X discard | T towers | Tab type | C citadel | F1 debug | R next loop", small);
            GUILayout.EndArea();
        }

        // ---- left: tower selection -------------------------------------------------------------

        private void DrawTowerPanel(float uiScale)
        {
            if (build == null || build.TowerOptions == null || build.TowerOptions.Count == 0) return;

            bool towerMode = build.Mode == BuildMode.Tower;
            float height = 34f + build.TowerOptions.Count * 30f;
            var rect = new Rect(12, 350, 250, height);
            UiPointerBlocker.Add(rect, uiScale);
            GUILayout.BeginArea(rect, GUIContent.none, panel);
            GUILayout.Label(towerMode ? "TOWERS  (click = build / upgrade)" : "Towers  (press T)", small);
            for (int i = 0; i < build.TowerOptions.Count; i++)
            {
                TowerDataSO tower = build.TowerOptions[i];
                if (tower == null) continue;
                bool selected = towerMode && i == build.SelectedTowerIndex;
                bool affordable = resources == null || resources.Wallet == null || resources.Wallet.Gold >= tower.buildCost;
                GUI.color = selected ? Color.yellow : (affordable ? Color.white : new Color(1f, 1f, 1f, 0.5f));
                if (GUILayout.Button((selected ? "> " : "") + tower.displayName + "  " + tower.buildCost + "g", button))
                    build.SelectTower(i);
                GUI.color = Color.white;
            }
            GUILayout.EndArea();
        }

        // ---- right: hover inspector and synergy legend -----------------------------------------

        private void DrawInspector(float uiWidth, float uiScale)
        {
            var rect = new Rect(uiWidth - 372, 12, 360, 400);
            UiPointerBlocker.Add(rect, uiScale);
            GUILayout.BeginArea(rect, GUIContent.none, panel);

            GUILayout.Label("INSPECTOR", small);
            GridCell hovered = pointer != null ? pointer.Hovered : null;
            GUILayout.Label(hovered != null && synergy != null ? synergy.DescribeCell(hovered) : "Move the mouse over a cell.", rich);

            GUILayout.Space(6f);
            GUILayout.Label("SYNERGIES (marks on the board)", small);
            if (synergy != null)
            {
                foreach (SynergyType type in Legend)
                {
                    int count = synergy.ActiveSources.TryGetValue(type, out int value) ? value : 0;
                    string name = SynergySystem.NameOf(type);
                    string color = ColorUtility.ToHtmlStringRGB(SynergySystem.ColorOf(type));
                    GUILayout.Label("<color=#" + color + ">\u25A0 " + name + "</color>  x" + count +
                        (count > 0 ? "  active" : "") + "\n   " + synergy.RuleText(type), rich);
                }
                GUILayout.Label("Towers with synergy: " + synergy.TowersWithSynergy +
                    "   Mana wells: +" + synergy.StructureManaPerSecond.ToString("0.#") + "/s", small);
            }
            GUILayout.EndArea();
        }

        // ---- bottom: card hand -----------------------------------------------------------------

        private void DrawHand(float uiWidth, float uiHeight, float uiScale)
        {
            if (deck == null) return;

            int count = deck.Hand.Count;
            float totalWidth = Mathf.Max(count, 1) * (CardWidth + CardGap) - CardGap;
            float left = Mathf.Max(12f, (uiWidth - totalWidth) * 0.5f);
            float top = uiHeight - CardHeight - 40f;

            var band = new Rect(left - 8, top - 8, totalWidth + 16, CardHeight + 44f);
            UiPointerBlocker.Add(band, uiScale);
            Fill(band, new Color(0f, 0f, 0f, 0.45f));

            for (int i = 0; i < count; i++)
            {
                TileDataSO card = deck.Hand[i];
                var rect = new Rect(left + i * (CardWidth + CardGap), top, CardWidth, CardHeight);
                DrawCard(rect, card, i);
            }

            string info = "Draw " + deck.DrawPileCount + "  Discard " + deck.DiscardCount +
                          (deck.Hand.Count < deck.HandLimit ? "  next card in " + deck.SecondsToNextDraw.ToString("0.0") + "s" : "  hand full");
            GUI.Label(new Rect(left, top + CardHeight + 6, totalWidth - 190, 24), info, small);
            if (build != null && GUI.Button(new Rect(left + totalWidth - 186, top + CardHeight + 4, 186, 26), "Discard selected (X)  +1 mana", button))
                build.BurnSelectedCard();
        }

        private void DrawCard(Rect rect, TileDataSO card, int index)
        {
            bool selected = build != null && build.CardMode && build.SelectedCardIndex == index;
            bool affordable = card != null && resources != null && resources.CanPlay(card);

            Fill(rect, new Color(0.10f, 0.11f, 0.14f, 0.96f));
            if (card != null)
            {
                Color accent = TypeColor(card.type);
                Fill(new Rect(rect.x, rect.y, rect.width, 30), accent);
                GUI.Label(new Rect(rect.x + 6, rect.y, rect.width - 40, 30), card.displayName, cardTitle);
                GUI.Label(new Rect(rect.xMax - 34, rect.y, 30, 30), card.manaCost.ToString(), cardTitle);
                GUI.Label(new Rect(rect.x + 6, rect.y + 32, rect.width - 12, 18), card.type.ToString().ToUpperInvariant() + (card.entropyCost > 0 ? "   +" + card.entropyCost + " entropy" : ""), cardBody);
                GUI.Label(new Rect(rect.x + 6, rect.y + 50, rect.width - 12, rect.height - 54), card.synergyRules, cardBody);
                if (!affordable) Fill(rect, new Color(0f, 0f, 0f, 0.5f));
            }
            else
            {
                GUI.Label(rect, "empty", cardBody);
            }

            GUI.Label(new Rect(rect.x + 4, rect.yMax - 20, 40, 18), "[" + (index + 1) + "]", cardBody);
            Frame(rect, selected ? new Color(1f, 0.9f, 0.2f) : new Color(1f, 1f, 1f, 0.25f), selected ? 3f : 1f);

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                build?.SelectCard(index);
                current.Use();
            }
        }

        // ---- narrative ---------------------------------------------------------------------------

        private void DrawNarrative(float uiWidth, float uiHeight)
        {
            if (string.IsNullOrEmpty(narrativeText)) return;
            var rect = new Rect(12, uiHeight - 340, Mathf.Min(620, uiWidth - 24), 138);
            UiPointerBlocker.Add(rect, Mathf.Max(1f, Screen.height / 800f));
            GUILayout.BeginArea(rect, GUIContent.none, panel);
            GUILayout.Label(narrativeTitle, label);
            GUILayout.Label(narrativeText, small);
            if (GUILayout.Button("Continue", button)) { narrativeTitle = null; narrativeText = null; }
            GUILayout.EndArea();
        }
    }
}
