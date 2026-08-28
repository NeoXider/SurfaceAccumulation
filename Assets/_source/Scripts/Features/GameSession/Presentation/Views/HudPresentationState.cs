namespace SurfaceTool.GameSession.Presentation.Views
{
    /// <summary>Contains cached text rendered by the passive HUD view.</summary>
    public readonly struct HudPresentationState
    {
        public HudPresentationState(string progressText, string roundText, string persistenceText, bool isReady)
        {
            ProgressText = progressText ?? string.Empty;
            RoundText = roundText ?? string.Empty;
            PersistenceText = persistenceText ?? string.Empty;
            IsReady = isReady;
        }

        public string ProgressText { get; }
        public string RoundText { get; }
        public string PersistenceText { get; }
        public bool IsReady { get; }
    }
}
