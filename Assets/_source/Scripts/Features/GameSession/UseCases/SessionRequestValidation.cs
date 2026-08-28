using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.UseCases.Persistence;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;

namespace SurfaceTool.GameSession.UseCases
{
    internal static class SessionRequestValidation
    {
        public static bool IsPositiveFinite(double value)
        {
            return value > 0d && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public static bool IsPersistenceReasonDefined(PersistenceReason reason)
        {
            return reason >= PersistenceReason.Startup && reason <= PersistenceReason.ApplicationQuit;
        }

        public static bool IsStructurallyValid(SurfaceStateSnapshotDTO snapshot)
        {
            long expectedHeightCount = (long)snapshot.Width * snapshot.Height;
            if (snapshot.Width < 2 || snapshot.Height < 2 ||
                expectedHeightCount > int.MaxValue || snapshot.HeightCount != expectedHeightCount ||
                snapshot.WorldSize.x <= 0f || snapshot.WorldSize.y <= 0f ||
                snapshot.MaxHeight <= 0f ||
                !IsFinite(snapshot.WorldSize.x) || !IsFinite(snapshot.WorldSize.y) ||
                !IsFinite(snapshot.GridOrigin.x) || !IsFinite(snapshot.GridOrigin.y) ||
                !IsFinite(snapshot.MaxHeight) ||
                !IsFinite(snapshot.BrushPosition.x) || !IsFinite(snapshot.BrushPosition.y) ||
                double.IsNaN(snapshot.BrushRadiusPhase) || double.IsInfinity(snapshot.BrushRadiusPhase) ||
                snapshot.SurfaceRevision < 0L || snapshot.SurfaceRevision > long.MaxValue - 2L ||
                snapshot.ConfigurationVersion < 1)
            {
                return false;
            }

            for (int i = 0; i < snapshot.HeightCount; i++)
            {
                float value = snapshot.GetHeight(i);
                if (!IsFinite(value) || value < 0f || value > snapshot.MaxHeight)
                {
                    return false;
                }
            }

            return true;
        }

        public static bool TryCalculateAuthoritativeSurfaceVolume(
            SurfaceStateSnapshotDTO snapshot,
            out double volume)
        {
            volume = 0d;
            if (!IsStructurallyValid(snapshot))
            {
                return false;
            }

            double cellSizeX = snapshot.WorldSize.x / (snapshot.Width - 1);
            double cellSizeZ = snapshot.WorldSize.y / (snapshot.Height - 1);
            double cellArea = cellSizeX * cellSizeZ;
            double compensation = 0d;
            for (int z = 0; z < snapshot.Height; z++)
            {
                double zWeight = z == 0 || z == snapshot.Height - 1 ? 0.5d : 1d;
                for (int x = 0; x < snapshot.Width; x++)
                {
                    double xWeight = x == 0 || x == snapshot.Width - 1 ? 0.5d : 1d;
                    double value = snapshot.GetHeight((z * snapshot.Width) + x) * cellArea * xWeight * zWeight;
                    double corrected = value - compensation;
                    double next = volume + corrected;
                    compensation = (next - volume) - corrected;
                    volume = next;
                }
            }

            return volume >= 0d && !double.IsNaN(volume) && !double.IsInfinity(volume);
        }

        public static bool IsStructurallyValid(GameSessionStateData state)
        {
            return state.RoundState >= RoundState.Idle &&
                   state.RoundState <= RoundState.Completed &&
                   IsPositiveFinite(state.GoalVolume) &&
                   state.Revision >= 0L &&
                   state.Revision <= long.MaxValue - 2L;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
