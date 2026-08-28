namespace SurfaceTool.GameSession.Presentation.Input
{
    /// <summary>Consumes one scheduler-produced fixed simulation step.</summary>
    public interface IFixedStepInputConsumer
    {
        void ExecuteFixedStep(FixedStepInput input);
    }
}
