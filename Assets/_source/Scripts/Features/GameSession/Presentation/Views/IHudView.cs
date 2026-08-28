namespace SurfaceTool.GameSession.Presentation.Views
{
    /// <summary>Receives already formatted HUD state without observing Domain directly.</summary>
    public interface IHudView
    {
        void Render(HudPresentationState state);
    }
}
