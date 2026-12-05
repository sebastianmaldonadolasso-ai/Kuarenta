namespace Malandro.App
{
    /// <summary>
    /// Modos de input de partida (01-input-and-controls.md §2). MVP: subset.
    /// </summary>
    public enum MatchInputMode
    {
        Paused,
        Results,
        RoundEnd,
        Resolving,
        ChooseCapture,
        HumanTurn,
        Watching
    }
}
