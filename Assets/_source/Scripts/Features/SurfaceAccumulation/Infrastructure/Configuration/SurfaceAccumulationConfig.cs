using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Infrastructure.Configuration
{
    [CreateAssetMenu(fileName = "SurfaceAccumulationConfig", menuName = "Surface Tool/Accumulation Config")]
    public sealed class SurfaceAccumulationConfig : ScriptableObject
    {
        [Header("Grid")]
        [SerializeField, Min(2)] private int _gridWidth = 65;
        [SerializeField, Min(2)] private int _gridDepth = 65;
        [SerializeField] private Vector2 _gridOrigin = new Vector2(-5f, -5f);
        [SerializeField] private Vector2 _worldSize = new Vector2(10f, 10f);
        [SerializeField, Min(0.01f)] private float _maxHeight = 2f;

        [Header("Brush")]
        [SerializeField] private Vector2 _initialBrushPosition = Vector2.zero;
        [SerializeField, Min(0f)] private float _movementSpeed = 4f;
        [SerializeField, Min(0f)] private float _baseRadius = 1.25f;
        [SerializeField, Min(0f)] private float _radiusAmplitude = 0.5f;
        [SerializeField, Min(0f)] private float _minimumRadius = 0.5f;
        [SerializeField, Min(0f)] private float _radiusFrequencyCyclesPerSecond = 0.2f;
        [SerializeField] private AnimationCurve _radiusCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 4f, 4f),
            new Keyframe(0.25f, 1f, 0f, 0f),
            new Keyframe(0.5f, 0f, -4f, -4f),
            new Keyframe(0.75f, -1f, 0f, 0f),
            new Keyframe(1f, 0f, 4f, 4f));

        [Header("Simulation")]
        [SerializeField, Min(1)] private int _saveCompatibilityVersion = 1;
        [SerializeField, Min(0f)] private float _accumulationSpeed = 0.75f;
        [SerializeField, Min(0.000001f)] private float _maxPhaseStep = 0.01f;
        [SerializeField, Min(0.000001f)] private float _maxRadiusError = 0.05f;

        public Vector2 InitialBrushPosition => _initialBrushPosition;

        public GridDefinition CreateGridDefinition()
        {
            return new GridDefinition(_gridWidth, _gridDepth, _gridOrigin, _worldSize, _maxHeight);
        }

        public IRadiusProfile CreateRadiusProfile()
        {
            return new AnimationCurveRadiusProfile(
                _radiusCurve,
                _baseRadius,
                _radiusAmplitude,
                _minimumRadius,
                _maxPhaseStep,
                _maxRadiusError);
        }

        public SurfaceAccumulationSettings CreateSettings()
        {
            return new SurfaceAccumulationSettings(
                _movementSpeed,
                _radiusFrequencyCyclesPerSecond,
                _accumulationSpeed,
                _maxPhaseStep,
                _saveCompatibilityVersion);
        }
    }
}
