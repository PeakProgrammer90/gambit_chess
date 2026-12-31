using System;
using System.Collections.Generic;
using GambitDefense.Match;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Hub
{
    /// <summary>Name signs over the tables and the line the opponent next to the player is saying.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HubHud : MonoBehaviour
    {
        private readonly List<VisualElement> signs = new List<VisualElement>();
        private VisualElement root;
        private VisualElement signRoot;
        private VisualElement fade;
        private Label speaker;
        private Label hint;
        private TypedText speech;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            signRoot = root.Q("signs");
            fade = root.Q("fade");
            speaker = root.Q<Label>("speaker");
            hint = root.Q<Label>("hint");
            speech = new TypedText(root.Q("talk"), root.Q<Label>("line"));
            fade.schedule.Execute(() => fade.AddToClassList("clear")).ExecuteLater(80);
        }

        public void AddSigns(IReadOnlyList<HubTable> tables)
        {
            for (int i = 0; i < tables.Count; i++)
            {
                VisualElement sign = new VisualElement { pickingMode = PickingMode.Ignore };
                sign.AddToClassList("sign");
                sign.AddToClassList(tables[i].State.ToString().ToLowerInvariant());
                sign.Add(new Label($"{i + 1}  {tables[i].OpponentName}"));
                Label state = new Label(Describe(tables[i].State));
                state.AddToClassList("sign-state");
                sign.Add(state);
                signRoot.Add(sign);
                signs.Add(sign);
            }
        }

        public void PlaceSigns(IReadOnlyList<HubTable> tables, Camera view)
        {
            for (int i = 0; i < signs.Count; i++)
            {
                signs[i].PlaceAt(signRoot, view, tables[i].NamePosition);
            }

            speech.Tick(Time.deltaTime);
        }

        public void ShowTalk(HubTable table)
        {
            speaker.text = table.OpponentName;
            hint.text = table.CanPlay ? "[E]  Hinsetzen und spielen" : string.Empty;
            speech.Show(table.Line);
        }

        public void HideTalk()
        {
            speech.Hide();
        }

        public void HideSigns()
        {
            signRoot.AddToClassList("quiet");
        }

        public void FadeOut(Action finished)
        {
            fade.RemoveFromClassList("clear");
            fade.schedule.Execute(finished).ExecuteLater(450);
        }

        private static string Describe(TableState state)
        {
            switch (state)
            {
                case TableState.Open: return "offen";
                case TableState.Beaten: return "besiegt";
                case TableState.Unfinished: return "kommt bald";
                default: return "gesperrt";
            }
        }
    }
}
