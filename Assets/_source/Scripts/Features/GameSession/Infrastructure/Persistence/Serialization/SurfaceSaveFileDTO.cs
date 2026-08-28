using System;

namespace SurfaceTool.GameSession.Infrastructure.Persistence.Serialization
{
    [Serializable]
    internal sealed class SurfaceSaveFileDTO
    {
        public int width;
        public int height;
        public float worldSizeX;
        public float worldSizeZ;
        public float gridOriginX;
        public float gridOriginZ;
        public float maxHeight;
        public float[] heights;
        public float brushPositionX;
        public float brushPositionZ;
        public double brushRadiusPhase;
        public long surfaceRevision;
        public int configurationVersion;
    }
}
