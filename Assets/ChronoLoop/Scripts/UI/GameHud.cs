using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.Narrative;

namespace ChronoLoop
{
    /// <summary>
    /// The in-game interface: top bar (loop, wave, Citadel HP, entropy, resources, speed), tower and event panels, hover inspector,
    /// synergy legend, the card hand, and the modal screens (end of loop, Citadel upgrades, help).
    /// Drawing only: all rules live in the game systems and all geometry in <see cref="HudLayout"/>.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        private enum Modal { None, LoopEnd, Citadel, Help }

        private static readonly SynergyType[] LegendOrder =
        {
            SynergyType.AncientGrove, SynergyType.CrystalResonance, SynergyType.PlagueMarsh,
            SynergyType.ForgottenRuins, SynergyType.MountainFortress
        };

        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private DeckController deck;
        [SerializeField] private BuildController build;
        [SerializeField] private RoadBuilder roads;
        [SerializeField] private CitadelHealth citadelHealth;
        [SerializeField] private WaveDirector waves;
        [SerializeField] private NarrativeManager narrative;
        [SerializeField] private GridSystem grid;
        [SerializeField] private SynergySystem synergy;
        [SerializeField] private GridPointerInput pointer;
        [SerializeField] private EntropyDirector entropy;
        [SerializeField] private CitadelManager modules;
        [SerializeField] private RunSessionController session;
        [SerializeField] private GameSpeed speed;

        private Modal modal;
        private bool returnToLoopEnd;
        private bool legendOpen;
        private LoopPhase lastPhase = LoopPhase.Idle;
        private LoopSummary summary;
        private string citadelMessage;
        private string narrativeTitle, narrativeText;
        private string feedback;
        private float feedbackUntil;

        private void Awake()
        {
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
            if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
            if (deck == null) deck = FindFirstObjectByType<DeckController>();
            if (build == null) build = FindFirstObjectByType<BuildController>();
            if (roads == null) roads = FindFirstObjectByType<RoadBuilder>();
            if (citadelHealth == null) citadelHealth = FindFirstObjectByType<CitadelHealth>();
            if (waves == null) waves = FindFirstObjectByType<WaveDirector>();
            if (narrative == null) narrative = FindFirstObjectByType<NarrativeManager>();
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (synergy == null) synergy = FindFirstObjectByType<SynergySystem>();
            if (pointer == null) pointer = FindFirstObjectByType<GridPointerInput>();
            if (entropy == null) entropy = FindFirstObjectByType<EntropyDirector>();
            if (modules == null) modules = FindFirstObjectByType<CitadelManager>();
            if (session == null) session = FindFirstObjectByType<RunSessionController>();
            if (speed == null) speed = FindFirstObjectByType<GameSpeed>();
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

        // ---- input and state ----------------------------------------------------------------------

        private void Update()
        {
            if (timeLoop == null) return;

            if (timeLoop.Phase != lastPhase)
            {
                bool ended = timeLoop.Phase == LoopPhase.Completed || timeLoop.Phase == LoopPhase.Failed;
                if (ended) ShowLoopEnd();
                else if (timeLoop.Phase == LoopPhase.Active) modal = Modal.None;
                lastPhase = timeLoop.Phase;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.cKey.wasPressedThisFrame) ToggleCitadel();
            if (keyboard.hKey.wasPressedThisFrame) modal = modal == Modal.Help ? Modal.None : Modal.Help;
            if (keyboard.escapeKey.wasPressedThisFrame) CloseModal();

            // Debug helpers (F1 enables the debug tools): F7 ends the loop through a collapse, F8 grants shards.
            if (build != null && build.DebugTools)
            {
                if (keyboard.f7Key.wasPressedThisFrame && timeLoop.Phase == LoopPhase.Active) timeLoop.AddEntropy(TimeLoopManager.MaxEntropy);
                if (keyboard.f8Key.wasPressedThisFrame) timeLoop.AddChronoshards(10);
            }
        }

        private void ShowLoopEnd()
        {
            var result = timeLoop.Memory != null && timeLoop.Memory.recentLoops.Count > 0 ? timeLoop.Memory.recentLoops.Last() : null;
            System.Func<string, string> nameOf = id =>
            {
                TowerDataSO data = LoopInheritance.Resolve(id, build != null ? build.TowerOptions : null);
                return data != null ? data.displayName : id;
            };
            summary = LoopSummary.Create(result, timeLoop.EntropyConfig, waves != null ? waves.TotalWaves : 0, timeLoop.Memory,
                modules != null ? modules.Shards : 0, CitadelBonuses.ExtraCompletionShards, nameOf);
            modal = summary != null ? Modal.LoopEnd : Modal.None;
            returnToLoopEnd = false;
        }

        private void ToggleCitadel()
        {
            if (modal == Modal.Citadel) { CloseModal(); return; }
            returnToLoopEnd = modal == Modal.LoopEnd;
            citadelMessage = null;
            modal = Modal.Citadel;
        }

        private void CloseModal()
        {
            bool back = modal == Modal.Citadel && returnToLoopEnd && summary != null &&
                        timeLoop != null && timeLoop.Phase != LoopPhase.Active;
            modal = back ? Modal.LoopEnd : Modal.None;
            returnToLoopEnd = false;
        }

        // ---- frame ----------------------------------------------------------------------------------

        private void OnGUI()
        {
            HudTheme.Ensure();
            float scale = HudLayout.ScaleFor(Screen.width, Screen.height);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            UiPointerBlocker.Clear();

            int towers = build != null && build.TowerOptions != null ? build.TowerOptions.Count : 0;
            int hand = deck != null ? deck.Hand.Count : 0;
            HudRects layout = HudLayout.Compute(width, height, towers, hand, legendOpen);

            // While a modal screen is open everything behind it is inert.
            GUI.enabled = modal == Modal.None;
            DrawTopBar(layout.topBar, scale);
            DrawTowerPanel(layout.towerPanel, scale);
            DrawEventsPanel(layout.eventsPanel, scale);
            DrawInspector(layout.inspector, scale);
            DrawLegend(layout.legend, scale);
            DrawNarrative(layout.narrative, scale);
            DrawHand(layout, scale);
            DrawToast(layout.toast);
            GUI.enabled = true;

            if (modal != Modal.None)
            {
                UiPointerBlocker.Add(new Rect(0f, 0f, width, height), scale);
                HudTheme.Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.62f));
                switch (modal)
                {
                    case Modal.LoopEnd: DrawLoopEnd(layout.modal); break;
                    case Modal.Citadel: DrawCitadel(layout.modal); break;
                    case Modal.Help: DrawHelp(layout.modal); break;
                }
            }
        }

        // ---- top bar --------------------------------------------------------------------------------

        private string WaveText()
        {
            if (waves == null) return "-";
            if (waves.WaitingForRoute) return "build the route to start";
            string progress = "Wave " + waves.CurrentWave + "/" + waves.TotalWaves;
            return waves.SecondsUntilNextWave > 0.05f ? progress + "  next in " + Mathf.CeilToInt(waves.SecondsUntilNextWave) + "s" : progress;
        }

        private void DrawTopBar(Rect bar, float scale)
        {
            HudTheme.Panel(bar);
            UiPointerBlocker.Add(bar, scale);
            if (timeLoop == null) return;

            float x = bar.x + 12f;

            // loop and wave
            string phase = timeLoop.Phase == LoopPhase.Active ? "" : "  (" + timeLoop.Phase + ")";
            GUI.Label(new Rect(x, 3f, 210f, 24f), "LOOP " + timeLoop.CurrentLoopNumber + phase, HudTheme.Title);
            GUI.Label(new Rect(x, 26f, 210f, 22f), WaveText(), HudTheme.Body);
            x += 222f;

            // Citadel health
            if (citadelHealth != null)
            {
                GUI.Label(new Rect(x, 3f, 160f, 20f), "CITADEL  " + citadelHealth.HP + "/" + citadelHealth.MaxHP, HudTheme.Body);
                float fraction = citadelHealth.MaxHP > 0 ? citadelHealth.HP / (float)citadelHealth.MaxHP : 0f;
                HudTheme.Bar(new Rect(x, 28f, 150f, 14f), fraction, Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.85f, 0.4f), fraction));
            }
            x += 166f;

            // entropy
            EntropyConfigSO config = timeLoop.EntropyConfig;
            string rifts = entropy != null && entropy.ActiveRiftCount > 0 ? "  rifts " + entropy.ActiveRiftCount : string.Empty;
            GUI.Label(new Rect(x, 3f, 250f, 20f), "ENTROPY " + timeLoop.CurrentEntropy + "  " + EntropyConfigSO.Label(timeLoop.EntropyState) + rifts, HudTheme.Body);
            float[] ticks = config == null ? null : new[]
            {
                config.minorAnomaliesFrom / 100f, config.cellMutationFrom / 100f,
                config.severeDistortionsFrom / 100f, config.cycleEndingFrom / 100f
            };
            HudTheme.Bar(new Rect(x, 28f, 236f, 14f), timeLoop.CurrentEntropy / (float)TimeLoopManager.MaxEntropy, HudTheme.EntropyColor(timeLoop.EntropyState), ticks);
            x += 252f;

            // resources
            string mana = resources != null && resources.Wallet != null ? resources.Wallet.Mana.ToString() : "-";
            string manaRate = resources != null ? "  +" + resources.TotalManaPerSecond.ToString("0.#") + "/s" : string.Empty;
            string gold = resources != null && resources.Wallet != null ? resources.Wallet.Gold.ToString() : "-";
            DrawChip(ref x, "MANA", mana + manaRate, new Color(0.45f, 0.7f, 1f), 120f);
            DrawChip(ref x, "GOLD", gold, HudTheme.Gold, 80f);
            DrawChip(ref x, "SHARDS", modules != null ? modules.Shards.ToString() : "-", new Color(0.75f, 0.45f, 1f), 80f);

            // right side: speed, Citadel, help
            float right = bar.xMax - 12f;
            right -= 30f;
            if (GUI.Button(new Rect(right, 10f, 30f, 32f), "?", HudTheme.Button)) modal = modal == Modal.Help ? Modal.None : Modal.Help;
            right -= 86f;
            if (GUI.Button(new Rect(right, 10f, 80f, 32f), "Citadel", HudTheme.Button)) ToggleCitadel();
            right -= 8f;
            DrawSpeedButtons(right);
        }

        private void DrawChip(ref float x, string caption, string value, Color color, float width)
        {
            GUI.Label(new Rect(x, 3f, width, 18f), caption, HudTheme.Body);
            HudTheme.Fill(new Rect(x, 25f, 4f, 20f), color);
            GUI.Label(new Rect(x + 8f, 22f, width - 8f, 26f), value, HudTheme.Title);
            x += width + 8f;
        }

        private void DrawSpeedButtons(float right)
        {
            if (speed == null) return;
            const float size = 34f;
            string[] labels = { "II", "1x", "2x", "3x" };
            float x = right - labels.Length * (size + 3f);
            for (int i = 0; i < labels.Length; i++)
            {
                bool selected = i == 0 ? speed.Paused : (!speed.Paused && speed.StepIndex == i - 1);
                Color previous = GUI.backgroundColor;
                GUI.backgroundColor = selected ? HudTheme.Gold : Color.white;
                if (GUI.Button(new Rect(x + i * (size + 3f), 10f, size, 32f), labels[i], HudTheme.Button))
                {
                    if (i == 0) speed.TogglePause();
                    else speed.SetSpeed(i - 1);
                }
                GUI.backgroundColor = previous;
            }
        }

        // ---- left column ----------------------------------------------------------------------------

        private void DrawTowerPanel(Rect rect, float scale)
        {
            if (build == null || build.TowerOptions == null || build.TowerOptions.Count == 0) return;
            HudTheme.Panel(rect);
            UiPointerBlocker.Add(rect, scale);

            bool towerMode = build.Mode == BuildMode.Tower;
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 22f),
                towerMode ? "TOWERS  (click = build / upgrade)" : "TOWERS  (press T)", HudTheme.Body);
            for (int i = 0; i < build.TowerOptions.Count; i++)
            {
                TowerDataSO tower = build.TowerOptions[i];
                if (tower == null) continue;
                bool selected = towerMode && i == build.SelectedTowerIndex;
                bool affordable = resources == null || resources.Wallet == null || resources.Wallet.Gold >= tower.buildCost;
                Color previous = GUI.color;
                GUI.color = selected ? HudTheme.Gold : (affordable ? Color.white : new Color(1f, 1f, 1f, 0.5f));
                if (GUI.Button(new Rect(rect.x + 8f, rect.y + 30f + i * 30f, rect.width - 16f, 27f),
                        (selected ? "> " : "") + tower.displayName + "   " + tower.buildCost + "g", HudTheme.Button))
                    build.SelectTower(i);
                GUI.color = previous;
            }
        }

        private void DrawEventsPanel(Rect rect, float scale)
        {
            HudTheme.Panel(rect);
            UiPointerBlocker.Add(rect, scale);
            float y = rect.y + 4f;
            string route = roads == null ? "-" : roads.IsComplete
                ? "Route complete (" + roads.Path.Count + " cells)"
                : "BUILD THE ROUTE (" + roads.Path.Count + " cells). Road cards extend it, Backspace takes a piece back";
            GUI.Label(new Rect(rect.x + 8f, y, rect.width - 16f, 36f), route, HudTheme.Small);
            y += roads != null && !roads.IsComplete ? 38f : 20f;
            GUI.Label(new Rect(rect.x + 8f, y, rect.width - 16f, 20f),
                "Seed " + (grid != null ? grid.WorldSeed.ToString() : "-") + "   Enemies " + EnemyRegistry.AliveCount +
                "   Mode " + (build != null ? (build.CardMode ? "CARDS" : build.Mode.ToString().ToUpperInvariant()) : "-") +
                (build != null && build.DebugTools ? " [DEBUG]" : string.Empty), HudTheme.Body);
            y += 22f;
            if (entropy != null)
                for (int i = Mathf.Max(0, entropy.Log.Count - 3); i < entropy.Log.Count && y < rect.yMax - 18f; i++, y += 18f)
                    GUI.Label(new Rect(rect.x + 8f, y, rect.width - 16f, 18f), "~ " + entropy.Log[i], HudTheme.Body);
        }

        // ---- right column ---------------------------------------------------------------------------

        private void DrawInspector(Rect rect, float scale)
        {
            HudTheme.Panel(rect);
            UiPointerBlocker.Add(rect, scale);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 20f), "INSPECTOR", HudTheme.Body);
            GridCell hovered = pointer != null ? pointer.Hovered : null;
            string text = hovered != null && synergy != null ? synergy.DescribeCell(hovered) : "Move the mouse over a cell.";
            GUI.Label(new Rect(rect.x + 8f, rect.y + 26f, rect.width - 16f, rect.height - 30f), text, HudTheme.Rich);
        }

        private void DrawLegend(Rect rect, float scale)
        {
            HudTheme.Panel(rect);
            UiPointerBlocker.Add(rect, scale);
            string arrow = legendOpen ? "v" : ">";
            if (GUI.Button(new Rect(rect.x + 4f, rect.y + 3f, rect.width - 8f, 24f), arrow + " SYNERGIES (marks on the board)", HudTheme.Button))
                legendOpen = !legendOpen;
            if (rect.height <= HudLayout.LegendHeaderHeight + 1f || synergy == null) return;

            float y = rect.y + 32f;
            foreach (SynergyType type in LegendOrder)
            {
                if (y > rect.yMax - 36f) break;
                int count = synergy.ActiveSources.TryGetValue(type, out int value) ? value : 0;
                string color = ColorUtility.ToHtmlStringRGB(SynergySystem.ColorOf(type));
                GUI.Label(new Rect(rect.x + 8f, y, rect.width - 16f, 36f),
                    "<color=#" + color + ">\u25A0 " + SynergySystem.NameOf(type) + "</color>  x" + count + (count > 0 ? "  active" : "") +
                    "\n" + synergy.RuleText(type), HudTheme.Rich);
                y += 34f;
            }
        }

        // ---- bottom: cards, toast, story --------------------------------------------------------------

        private void DrawHand(HudRects layout, float scale)
        {
            if (deck == null) return;
            UiPointerBlocker.Add(layout.handBand, scale);
            HudTheme.Fill(layout.handBand, new Color(0f, 0f, 0f, 0.45f));

            int count = deck.Hand.Count;
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(layout.handLeft + i * (layout.cardWidth + layout.cardGap), layout.handTop, layout.cardWidth, layout.cardHeight);
                DrawCard(rect, deck.Hand[i], i);
            }

            float infoY = layout.handTop + layout.cardHeight + 6f;
            string info = "Draw " + deck.DrawPileCount + "  Discard " + deck.DiscardCount +
                          (count < deck.HandLimit ? "  next card in " + deck.SecondsToNextDraw.ToString("0.0") + "s" : "  hand full");
            GUI.Label(new Rect(layout.handLeft, infoY, layout.handBand.width - 210f, 24f), info, HudTheme.Small);
            if (build != null && GUI.Button(new Rect(layout.handBand.xMax - 206f, infoY - 2f, 190f, 26f), "Discard selected (X)  +1 mana", HudTheme.Button))
                build.BurnSelectedCard();
        }

        private void DrawCard(Rect rect, TileDataSO card, int index)
        {
            bool selected = build != null && build.CardMode && build.SelectedCardIndex == index;
            bool affordable = card != null && resources != null && resources.CanPlay(card);

            HudTheme.Fill(rect, new Color(0.10f, 0.11f, 0.14f, 0.96f));
            if (card != null)
            {
                HudTheme.Fill(new Rect(rect.x, rect.y, rect.width, 30f), HudTheme.TypeColor(card.type));
                GUI.Label(new Rect(rect.x + 6f, rect.y, rect.width - 40f, 30f), card.displayName, HudTheme.Title);
                GUI.Label(new Rect(rect.xMax - 34f, rect.y, 30f, 30f), card.manaCost.ToString(), HudTheme.Title);
                GUI.Label(new Rect(rect.x + 6f, rect.y + 32f, rect.width - 12f, 18f),
                    card.type.ToString().ToUpperInvariant() + (card.entropyCost > 0 ? "   +" + card.entropyCost + " entropy" : ""), HudTheme.Body);
                GUI.Label(new Rect(rect.x + 6f, rect.y + 50f, rect.width - 12f, rect.height - 54f), card.synergyRules, HudTheme.Body);
                if (!affordable) HudTheme.Fill(rect, new Color(0f, 0f, 0f, 0.5f));
            }
            else
            {
                GUI.Label(rect, "empty", HudTheme.Body);
            }

            GUI.Label(new Rect(rect.x + 4f, rect.yMax - 20f, 40f, 18f), "[" + (index + 1) + "]", HudTheme.Body);
            HudTheme.Frame(rect, selected ? HudTheme.Gold : new Color(1f, 1f, 1f, 0.25f), selected ? 3f : 1f);

            Event current = Event.current;
            if (GUI.enabled && current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                build?.SelectCard(index);
                current.Use();
            }
        }

        private void DrawToast(Rect rect)
        {
            if (string.IsNullOrEmpty(feedback) || Time.unscaledTime >= feedbackUntil) return;
            float alpha = Mathf.Clamp01((feedbackUntil - Time.unscaledTime) / 0.8f);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudTheme.Fill(rect, new Color(0f, 0f, 0f, 0.7f));
            GUI.Label(rect, "  " + feedback, HudTheme.Small);
            GUI.color = previous;
        }

        private void DrawNarrative(Rect rect, float scale)
        {
            if (string.IsNullOrEmpty(narrativeText)) return;
            HudTheme.Panel(rect);
            UiPointerBlocker.Add(rect, scale);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 24f), narrativeTitle, HudTheme.Title);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 30f, rect.width - 16f, rect.height - 66f), narrativeText, HudTheme.Small);
            if (GUI.Button(new Rect(rect.xMax - 110f, rect.yMax - 32f, 100f, 26f), "Continue", HudTheme.Button))
            {
                narrativeTitle = null;
                narrativeText = null;
            }
        }

        // ---- modal: end of loop -----------------------------------------------------------------------

        private void DrawLoopEnd(Rect rect)
        {
            if (summary == null) return;
            HudTheme.Fill(rect, new Color(0.04f, 0.05f, 0.08f, 0.98f));
            Color accent = HudTheme.OutcomeColor(summary.outcome);
            HudTheme.Frame(rect, accent, 3f);

            Color previous = GUI.contentColor;
            GUI.contentColor = accent;
            GUI.Label(new Rect(rect.x, rect.y + 14f, rect.width, 44f), summary.headline, HudTheme.Big);
            GUI.contentColor = previous;
            GUI.Label(new Rect(rect.x + 20f, rect.y + 62f, rect.width - 40f, 24f), summary.subtitle, HudTheme.Small);

            float colWidth = (rect.width - 60f) * 0.5f;
            float y = rect.y + 96f;
            GUI.Label(new Rect(rect.x + 20f, y, colWidth, 20f), "THIS LOOP", HudTheme.Body);
            GUI.Label(new Rect(rect.x + 20f, y + 22f, colWidth, 130f),
                "Loop " + summary.loopNumber +
                "\nWaves cleared  " + summary.wavesCleared + (summary.totalWaves > 0 ? " / " + summary.totalWaves : "") +
                "\nBoss  " + (summary.bossDefeated ? "defeated" : "not defeated") +
                "\nFinal entropy  " + summary.finalEntropy + "  (" + EntropyConfigSO.Label(summary.entropyState) + ")" +
                "\nBosses defeated, all loops  " + summary.bossVictoriesTotal, HudTheme.Small);

            float rightX = rect.x + 40f + colWidth;
            GUI.Label(new Rect(rightX, y, colWidth, 20f), "CHRONOSHARDS", HudTheme.Body);
            float ry = y + 22f;
            foreach (RewardLine line in summary.rewards)
            {
                GUI.Label(new Rect(rightX, ry, colWidth, 20f), "+" + line.amount + "   " + line.label, HudTheme.Small);
                ry += 20f;
            }
            if (summary.rewards.Count == 0)
            {
                GUI.Label(new Rect(rightX, ry, colWidth, 20f), "none this time", HudTheme.Small);
                ry += 20f;
            }
            GUI.contentColor = new Color(0.75f, 0.45f, 1f);
            GUI.Label(new Rect(rightX, ry + 4f, colWidth, 26f), "+" + summary.shardsEarned + "   (total " + summary.shardsTotal + ")", HudTheme.Title);
            GUI.contentColor = previous;

            float by = rect.y + 262f;
            GUI.Label(new Rect(rect.x + 20f, by, rect.width - 40f, 20f), "INTO THE NEXT LOOP", HudTheme.Body);
            string heirlooms = summary.heirlooms.Count > 0
                ? "Heirloom towers kept: " + string.Join(", ", summary.heirlooms)
                : "No heirloom tower: build and upgrade towers to carry one over.";
            GUI.Label(new Rect(rect.x + 20f, by + 22f, rect.width - 40f, 40f), heirlooms, HudTheme.Small);
            GUI.Label(new Rect(rect.x + 20f, by + 62f, rect.width - 40f, 40f),
                "Entropy carried over: " + summary.carriedEntropy + ".  A new world is generated for the next loop.", HudTheme.Small);

            float buttonY = rect.yMax - 56f;
            if (GUI.Button(new Rect(rect.x + 20f, buttonY, 200f, 38f), "Citadel upgrades (C)", HudTheme.Button)) ToggleCitadel();
            if (GUI.Button(new Rect(rect.xMax - 240f, buttonY, 220f, 38f), "Start next loop (R)", HudTheme.Button) && session != null)
                session.StartNextLoop();
        }

        // ---- modal: Citadel ---------------------------------------------------------------------------

        private void DrawCitadel(Rect rect)
        {
            if (modules == null) { CloseModal(); return; }
            HudTheme.Fill(rect, new Color(0.04f, 0.05f, 0.08f, 0.98f));
            HudTheme.Frame(rect, HudTheme.Gold, 2f);

            GUI.Label(new Rect(rect.x + 14f, rect.y + 8f, 520f, 26f),
                "CITADEL  -  stage " + modules.Stage + "/" + CitadelManager.StageCount +
                "   (levels " + modules.TotalLevels + "/" + modules.MaxTotalLevels + ")", HudTheme.Title);
            GUI.Label(new Rect(rect.xMax - 190f, rect.y + 8f, 176f, 26f), "Shards: " + modules.Shards, HudTheme.Title);
            string hint = modules.CanUpgradeNow
                ? "Spend chronoshards. Upgrades are permanent and apply from the next loop."
                : "Upgrades are made between loops. Lose, finish or collapse a loop first (F1, then F7 ends it, F8 gives 10 shards).";
            GUI.Label(new Rect(rect.x + 14f, rect.y + 36f, rect.width - 28f, 36f), hint, HudTheme.Small);

            float y = rect.y + 76f;
            foreach (CitadelBuildingDefinition definition in modules.Buildings)
            {
                if (definition == null) continue;
                DrawModuleRow(new Rect(rect.x + 10f, y, rect.width - 20f, 62f), definition);
                y += 66f;
            }

            if (!string.IsNullOrEmpty(citadelMessage))
                GUI.Label(new Rect(rect.x + 14f, rect.yMax - 58f, rect.width - 28f, 22f), citadelMessage, HudTheme.Small);
            if (GUI.Button(new Rect(rect.xMax - 130f, rect.yMax - 34f, 116f, 26f), "Close (Esc)", HudTheme.Button)) CloseModal();
        }

        private void DrawModuleRow(Rect row, CitadelBuildingDefinition definition)
        {
            int level = modules.GetLevel(definition.buildingId);
            bool maxed = level >= definition.maximumLevel;
            int cost = modules.NextCost(definition.buildingId);
            HudTheme.Fill(row, new Color(1f, 1f, 1f, 0.05f));
            HudTheme.Fill(new Rect(row.x, row.y, 8f, row.height), definition.color);

            string pips = string.Empty;
            for (int i = 1; i <= definition.maximumLevel; i++) pips += i <= level ? "\u25A0" : "\u25A1";
            GUI.Label(new Rect(row.x + 14f, row.y + 2f, 330f, 22f), definition.displayName + "   " + pips, HudTheme.Title);
            GUI.Label(new Rect(row.x + 14f, row.y + 22f, row.width - 160f, 18f), definition.description, HudTheme.Body);
            string next = maxed ? "Maximum level" : "Next: " + definition.Describe(level + 1);
            GUI.Label(new Rect(row.x + 14f, row.y + 40f, row.width - 160f, 18f), "Now: " + definition.Describe(level) + "   |   " + next, HudTheme.Body);

            bool canPay = !maxed && modules.Shards >= cost;
            bool previous = GUI.enabled;
            GUI.enabled = previous && !maxed && modules.CanUpgradeNow && canPay;
            string label = maxed ? "MAX" : "Upgrade (" + cost + ")";
            if (GUI.Button(new Rect(row.xMax - 138f, row.y + 14f, 128f, 32f), label, HudTheme.Button))
                citadelMessage = Describe(modules.TryUpgrade(definition.buildingId), definition);
            GUI.enabled = previous;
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

        // ---- modal: help ------------------------------------------------------------------------------

        private void DrawHelp(Rect rect)
        {
            HudTheme.Fill(rect, new Color(0.04f, 0.05f, 0.08f, 0.98f));
            HudTheme.Frame(rect, HudTheme.Gold, 2f);
            GUI.Label(new Rect(rect.x + 14f, rect.y + 8f, rect.width - 28f, 28f), "HOW TO PLAY", HudTheme.Title);
            const string text =
                "<b>The loop</b>  Shape the land with cards, finish the route, place towers, survive the waves. Entropy rises with every change " +
                "and with leaks; at 100 the cycle collapses. Chronoshards buy permanent Citadel upgrades.\n\n" +
                "<b>Cards</b>  1-5 or click a card to select it, then click a green-marked cell. X discards the selected card (+1 mana).\n" +
                "<b>Towers</b>  T toggles tower mode (gold), Tab changes the tower type, click a tower to upgrade it.\n" +
                "<b>Route</b>  Road cards extend the road; Backspace takes back the last piece you laid.\n" +
                "<b>Time</b>  Space pauses, F cycles 1x / 2x / 3x, or use the buttons at the top right.\n" +
                "<b>Camera</b>  Mouse wheel zooms, right-drag pans, Home resets the view.\n" +
                "<b>Screens</b>  C Citadel, H this help, Esc closes, R starts the next loop once a loop has ended.\n" +
                "<b>Debug</b>  F1 toggles debug tools: F2 road, F3 forest, F4 rock, F5 erase, F6 auto-route, F7 end the loop, F8 +10 shards.";
            GUI.Label(new Rect(rect.x + 14f, rect.y + 44f, rect.width - 28f, rect.height - 90f), text, HudTheme.Rich);
            if (GUI.Button(new Rect(rect.xMax - 130f, rect.yMax - 36f, 116f, 28f), "Close (Esc)", HudTheme.Button)) CloseModal();
        }
    }
}
