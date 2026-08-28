using UnityEngine;

namespace SurfaceTool.GameSession.Presentation.Input
{
    /// <summary>Contains the deterministic input state consumed by one simulation step.</summary>
    public readonly struct FixedStepInput
    {
        public FixedStepInput(
            long stepIndex,
            double stepEndTime,
            float deltaTime,
            Vector2 movement,
            bool accumulate,
            bool strokeEnded,
            bool restartRequested,
            bool saveRequested,
            bool loadRequested)
        {
            StepIndex = stepIndex;
            StepEndTime = stepEndTime;
            DeltaTime = deltaTime;
            Movement = movement;
            Accumulate = accumulate;
            StrokeEnded = strokeEnded;
            RestartRequested = restartRequested;
            SaveRequested = saveRequested;
            LoadRequested = loadRequested;
        }

        public long StepIndex { get; }
        public double StepEndTime { get; }
        public float DeltaTime { get; }
        public Vector2 Movement { get; }
        public bool Accumulate { get; }
        public bool StrokeEnded { get; }
        public bool RestartRequested { get; }
        public bool SaveRequested { get; }
        public bool LoadRequested { get; }
    }
}
