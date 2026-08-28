namespace SurfaceTool.SurfaceAccumulation.Domain.Services
{
    /// <summary>
    /// Provides deterministic radius evaluation without coupling the domain to Unity animation assets.
    /// </summary>
    public interface IRadiusProfile
    {
        /// <summary>Evaluates the brush radius at an unwrapped phase measured in cycles.</summary>
        float EvaluateRadius(double unwrappedPhase);

        /// <summary>Returns a conservative upper bound for radial variation over the phase interval.</summary>
        float GetMaximumVariation(double fromUnwrappedPhase, double toUnwrappedPhase);
    }
}
