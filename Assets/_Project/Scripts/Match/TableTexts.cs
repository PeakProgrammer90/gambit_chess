using System.Collections.Generic;
using System.Linq;
using GambitDefense.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Match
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
        private const int LongText = 75;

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

        private void OnEnable()
        {
            UIDocument document = GetComponent<UIDocument>();
            // To Unity the sheet lies over the whole screen, and it would take the clicks meant for the buttons of the match.
            document.panelSettings.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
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
        }

        public void ShowPrices(IReadOnlyList<TowerData> shop)
        {
            List<Label> prices = root.Query<Label>(className: "price").ToList();

            for (int i = 0; i < prices.Count; i++)
            {
                prices[i].text = i < shop.Count ? shop[i].cost.ToString() : string.Empty;
            }
        }

        public void ShowMaterial(int amount) => material.text = amount.ToString();

        /// <summary>Draws the enemies of the next or current wave, one line for each kind.</summary>
        public void ShowWave(MatchSimulation match)
        {
            float toughness = match.Table.waves[match.WaveIndex].toughness;
            wave.text = $"Wave {match.WaveIndex + 1}";
            waveCount.text = $"of {match.Table.waves.Count}";
            health.text = toughness < 1.01f ? string.Empty : $"Health +{Mathf.RoundToInt((toughness - 1f) * 100f)}%";
            army.Clear();

            foreach (IGrouping<EnemyData, PlannedSpawn> group in match.Spawns.GroupBy(spawn => spawn.Enemy))
            {
                army.Add(CreateRow(group.Key, group.Count()));
            }

            army.EnableInClassList("crowded", army.childCount > RoomyRows);
        }

        public void ShowTag(string title, string text, string foot, bool isEnemy)
        {
            tagName.text = title;
            tagText.text = text;
            tagFoot.text = foot;
            tagName.EnableInClassList("long", title.Length > LongName);
            tagName.EnableInClassList("longest", title.Length > LongestName);
            tagText.EnableInClassList("long", text.Length > LongText);
            paper.EnableInClassList("enemy", isEnemy);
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
