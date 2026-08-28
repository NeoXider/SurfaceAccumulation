namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports the first dropped input edge on a fresh input timeline.</summary>
    public readonly struct InputBufferOverflowEventDTO
    {
        public InputBufferOverflowEventDTO(int capacity, long droppedInputCount)
        {
            Capacity = capacity;
            DroppedInputCount = droppedInputCount;
        }

        public int Capacity { get; }
        public long DroppedInputCount { get; }
    }
}
