using System.Collections.Generic;
using System.Linq;
using YourMoveStranger.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Match
{
    /// <summary>
    /// Writes on the slates, the price plates and the paper tag. The panel draws into a texture, and every
    /// model shows its own part of it. The parts are set in TableTexts.uss and BlenderModels/table_things.py.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TableTexts : MonoBehaviour
    {
        /// <summary>More kinds of enemies than this need smaller numbers.</summary>
        private const int RoomyRows = 4;
        private const int LongName = 14;
        private const int LongestName = 18;
        /// <summary>How many frames the sheet is drawn after a change. New letters may take a moment to arrive.</summary>
        private const int DrawnFrames = 5;

        private VisualElement root;
        private Label wave;
        private Label waveCount;
        private Label health;
        private VisualElement army;
        private Label material;
        private VisualElement paper;
        private Label tagName;
        private Label tagText;
        private Label tagFoot;
        private PanelSettings sheet;
        private int framesToDraw;

        private void OnEnable()
        {
            UIDocument document = GetComponent<UIDocument>();
            // To Unity the sheet lies over the whole screen, and it would take the clicks meant for the buttons of the match.
            sheet = document.panelSettings;
            sheet.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
            root = document.rootVisualElement;
            wave = root.Q<Label>("wave");
            waveCount = root.Q<Label>("waveCount");
            health = root.Q<Label>("health");
            army = root.Q("army");
            material = root.Q<Label>("material");
            paper = root.Q("tag");
            tagName = root.Q<Label>("tagName");
            tagText = root.Q<Label>("tagText");
            tagFoot = root.Q<Label>("tagFoot");
            Redraw();
        }

        // The settings are a file of the project, which has to stay as it is.
        private void OnDisable() => SetDrawn(true);

        private void LateUpdate()
        {
            if (framesToDraw > 0 && --framesToDraw == 0)
            {
                SetDrawn(false);
            }
        }

        /// <summary>
        /// The sheet is larger than the screen and rarely changes, but Unity would draw it in every frame.
        /// So it is only drawn after a change. In between, the panel is empty and leaves the texture alone.
        /// </summary>
        private void Redraw()
        {
            framesToDraw = DrawnFrames;
            SetDrawn(true);
        }

        private void SetDrawn(bool isDrawn)
        {
            root.style.display = isDrawn ? DisplayStyle.Flex : DisplayStyle.None;
            sheet.clearColor = isDrawn;
            sheet.clearDepthStencil = isDrawn;
        }

        public void ShowPrices(IReadOnlyList<TowerData> shop)
        {
            List<Label> prices = root.Query<Label>(className: "price").ToList();

            for (int i = 0; i < prices.Count; i++)
            {
                prices[i].text = i < shop.Count ? shop[i].cost.ToString() : string.Empty;
            }

            Redraw();
        }

        public void ShowMaterial(int amount)
        {
            material.text = amount.ToString();
            Redraw();
        }

        /// <summary>Draws the enemies of the next or current wave, one line for each kind.</summary>
        public void ShowWave(MatchSimulation match)
        {
            wave.text = $"Wave {match.WaveIndex + 1}";
            waveCount.text = $"of {match.Table.waves.Count}";
            health.text = match.ExtraHealth > 0 ? $"Health +{match.ExtraHealth}%" : string.Empty;
            army.Clear();

            foreach (IGrouping<EnemyData, PlannedSpawn> group in match.Spawns.GroupBy(spawn => spawn.Enemy))
            {
                army.Add(CreateRow(group.Key, group.Count()));
            }

            army.EnableInClassList("crowded", army.childCount > RoomyRows);
            Redraw();
        }

        public void ShowTag(string title, string text, string foot, bool isEnemy)
        {
            tagName.text = title;
            tagText.text = text;
            tagFoot.text = foot;
            tagName.EnableInClassList("long", title.Length > LongName);
            tagName.EnableInClassList("longest", title.Length > LongestName);
            paper.EnableInClassList("enemy", isEnemy);
            Redraw();
        }

        private static VisualElement CreateRow(EnemyData enemy, int count)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("army-row");
            row.EnableInClassList("boss", enemy.isBoss);
            VisualElement pieces = new VisualElement();
            pieces.AddToClassList("pieces");
            row.Add(pieces);

            for (int i = 0; i < count; i++)
            {
                // The places move closer together when there are many, the pictures keep their size.
                VisualElement place = new VisualElement();
                place.AddToClassList("piece-place");
                VisualElement picture = new VisualElement();
                picture.AddToClassList("piece");
                picture.AddToClassList($"chalk-{enemy.type.ToString().ToLowerInvariant()}");
                place.Add(picture);
                pieces.Add(place);
            }

            Label text = new Label(enemy.isBoss ? enemy.displayName : count.ToString());
            text.AddToClassList("army-count");
            row.Add(text);
            return row;
        }
    }
}
