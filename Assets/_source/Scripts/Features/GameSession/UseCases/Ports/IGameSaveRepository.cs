using SurfaceTool.GameSession.UseCases.Persistence;

namespace SurfaceTool.GameSession.UseCases.Ports
{
    /// <summary>Provides synchronous access to the deliberately simple single-slot save.</summary>
    public interface IGameSaveRepository
    {
        GameSaveWriteResult Write(GameSaveData data);
        GameSaveReadResult Read();
    }
}
