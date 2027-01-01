using YourMoveStranger.Core;

namespace YourMoveStranger.Match
{
    /// <summary>What the paper tag says about everything on the table that is not a piece.</summary>
    public static class HintTexts
    {
        public static (string Title, string Text) Describe(HintSubject subject, MatchSimulation match)
        {
            bool isWave = match.Phase == MatchPhase.Wave;

            switch (subject)
            {
                case HintSubject.Wave:
                    int extra = match.ExtraHealth;
                    string health = extra > 0 ? $" Health +{extra}% means it takes that much more to kill them." : string.Empty;
                    return (isWave ? "This wave" : "Next wave", "Everything that comes at you." + health);
                case HintSubject.Material:
                    return ("Material", "What you can spend. You get some for every piece you beat, and more after each wave.");
                case HintSubject.Strikes:
                    return ("Strikes", "Every piece that reaches your king costs a crown. With none left, it's checkmate. A boss ends it at once.");
                case HintSubject.Clock when isWave:
                    return ("Your move", $"Every {match.Table.ownMoveCooldown:0.#} seconds you can move one of your own pieces. The left face is full when you can.");
                case HintSubject.Clock:
                    return ("Your clock", "Press it when you're ready. Space works too.");
                case HintSubject.Beaten:
                    return ("Taken", "What you took from them.");
                default:
                    return ("Lost", "What they took from you.");
            }
        }
    }
}
