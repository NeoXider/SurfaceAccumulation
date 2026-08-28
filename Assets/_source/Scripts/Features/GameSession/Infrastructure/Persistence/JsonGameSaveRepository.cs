using System;
using System.IO;
using System.Text;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.Infrastructure.Persistence.Serialization;
using SurfaceTool.GameSession.UseCases.Persistence;
using SurfaceTool.GameSession.UseCases.Ports;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using UnityEngine;

namespace SurfaceTool.GameSession.Infrastructure.Persistence
{
    /// <summary>Stores one aggregate save as a validated JSON file replaced through a sibling temp file.</summary>
    public sealed class JsonGameSaveRepository : IGameSaveRepository
    {
        private const string SaveDirectoryName = "SurfaceTool";
        private const string SaveFileName = "save-v1.json";
        private static readonly Encoding Utf8WithoutBom = new UTF8Encoding(false);

        private readonly string _temporaryFilePath;

        /// <summary>Creates a repository in the Player persistent-data directory.</summary>
        public JsonGameSaveRepository()
            : this(Path.Combine(UnityEngine.Application.persistentDataPath, SaveDirectoryName, SaveFileName))
        {
        }

        /// <summary>Creates a repository at an explicit path, primarily for isolated tests.</summary>
        public JsonGameSaveRepository(string saveFilePath)
        {
            if (string.IsNullOrWhiteSpace(saveFilePath))
            {
                throw new ArgumentException("A save-file path is required.", nameof(saveFilePath));
            }

            SaveFilePath = Path.GetFullPath(saveFilePath);
            _temporaryFilePath = SaveFilePath + ".tmp";
        }

        public string SaveFilePath { get; }

        /// <inheritdoc />
        public GameSaveWriteResult Write(GameSaveData data)
        {
            if (!TryMapToWire(data, out GameSaveFileDTO wire, out PersistenceStatus status, out string errorMessage))
            {
                return new GameSaveWriteResult(status, errorMessage);
            }

            try
            {
                string directoryPath = Path.GetDirectoryName(SaveFilePath);
                if (string.IsNullOrEmpty(directoryPath))
                {
                    return new GameSaveWriteResult(PersistenceStatus.IoError, "The save directory could not be resolved.");
                }

                Directory.CreateDirectory(directoryPath);
                string json = JsonUtility.ToJson(wire, false);
                File.WriteAllText(_temporaryFilePath, json, Utf8WithoutBom);

                if (File.Exists(SaveFilePath))
                {
                    File.Replace(_temporaryFilePath, SaveFilePath, null);
                }
                else
                {
                    File.Move(_temporaryFilePath, SaveFilePath);
                }

                return new GameSaveWriteResult(PersistenceStatus.Success, string.Empty);
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                TryDeleteTemporaryFile();
                return new GameSaveWriteResult(PersistenceStatus.IoError, exception.Message);
            }
        }

        /// <inheritdoc />
        public GameSaveReadResult Read()
        {
            string json;
            try
            {
                json = File.ReadAllText(SaveFilePath, Utf8WithoutBom);
            }
            catch (Exception exception) when (exception is FileNotFoundException || exception is DirectoryNotFoundException)
            {
                return new GameSaveReadResult(PersistenceStatus.NotFound, default, "No save file exists.");
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                return new GameSaveReadResult(PersistenceStatus.IoError, default, exception.Message);
            }

            GameSaveFileDTO wire;
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new GameSaveReadResult(PersistenceStatus.InvalidData, default, "The save file is empty.");
                }

                wire = JsonUtility.FromJson<GameSaveFileDTO>(json);
            }
            catch (ArgumentException exception)
            {
                return new GameSaveReadResult(PersistenceStatus.InvalidData, default, exception.Message);
            }

            if (wire == null || wire.surface == null || wire.session == null)
            {
                return new GameSaveReadResult(PersistenceStatus.InvalidData, default, "The save structure is incomplete.");
            }

            if (wire.schemaVersion != GameSaveData.CurrentSchemaVersion)
            {
                return new GameSaveReadResult(
                    PersistenceStatus.IncompatibleData,
                    default,
                    "The save schema is not supported.");
            }

            if (!TryMapFromWire(wire, out GameSaveData data, out string errorMessage))
            {
                return new GameSaveReadResult(PersistenceStatus.InvalidData, default, errorMessage);
            }

            return new GameSaveReadResult(PersistenceStatus.Success, data, string.Empty);
        }

        private static bool TryMapToWire(
            GameSaveData data,
            out GameSaveFileDTO wire,
            out PersistenceStatus status,
            out string errorMessage)
        {
            wire = null;
            if (data.SchemaVersion != GameSaveData.CurrentSchemaVersion)
            {
                status = PersistenceStatus.IncompatibleData;
                errorMessage = "Only the current save schema can be written.";
                return false;
            }

            if (!IsValid(data.Surface) || !IsValid(data.Session) || data.UnixTimestampSeconds < 0L)
            {
                status = PersistenceStatus.InvalidData;
                errorMessage = "The aggregate state is not valid for persistence.";
                return false;
            }

            SurfaceStateSnapshotDTO surface = data.Surface;
            GameSessionStateData session = data.Session;
            wire = new GameSaveFileDTO
            {
                schemaVersion = data.SchemaVersion,
                unixTimestampSeconds = data.UnixTimestampSeconds,
                surface = new SurfaceSaveFileDTO
                {
                    width = surface.Width,
                    height = surface.Height,
                    worldSizeX = surface.WorldSize.x,
                    worldSizeZ = surface.WorldSize.y,
                    gridOriginX = surface.GridOrigin.x,
                    gridOriginZ = surface.GridOrigin.y,
                    maxHeight = surface.MaxHeight,
                    heights = surface.CopyHeights(),
                    brushPositionX = surface.BrushPosition.x,
                    brushPositionZ = surface.BrushPosition.y,
                    brushRadiusPhase = surface.BrushRadiusPhase,
                    surfaceRevision = surface.SurfaceRevision,
                    configurationVersion = surface.ConfigurationVersion,
                },
                session = new GameSessionSaveFileDTO
                {
                    roundState = (int)session.RoundState,
                    goalVolume = session.GoalVolume,
                    revision = session.Revision,
                },
            };
            status = PersistenceStatus.Success;
            errorMessage = string.Empty;
            return true;
        }

        private static bool TryMapFromWire(GameSaveFileDTO wire, out GameSaveData data, out string errorMessage)
        {
            data = default;
            if (!IsValid(wire))
            {
                errorMessage = "The save contains invalid or out-of-range values.";
                return false;
            }

            SurfaceSaveFileDTO surface = wire.surface;
            GameSessionSaveFileDTO session = wire.session;
            var snapshot = new SurfaceStateSnapshotDTO(
                surface.width,
                surface.height,
                new Vector2(surface.worldSizeX, surface.worldSizeZ),
                new Vector2(surface.gridOriginX, surface.gridOriginZ),
                surface.maxHeight,
                surface.heights,
                new Vector2(surface.brushPositionX, surface.brushPositionZ),
                surface.brushRadiusPhase,
                surface.surfaceRevision,
                surface.configurationVersion);
            var sessionState = new GameSessionStateData(
                (RoundState)session.roundState,
                session.goalVolume,
                session.revision);
            data = new GameSaveData(
                wire.schemaVersion,
                wire.unixTimestampSeconds,
                snapshot,
                sessionState);
            errorMessage = string.Empty;
            return true;
        }

        private static bool IsValid(GameSaveFileDTO wire)
        {
            if (wire.unixTimestampSeconds < 0L || wire.surface == null || wire.session == null)
            {
                return false;
            }

            SurfaceSaveFileDTO surface = wire.surface;
            if (!HasValidDimensions(surface.width, surface.height, surface.heights) ||
                !IsPositiveFinite(surface.worldSizeX) ||
                !IsPositiveFinite(surface.worldSizeZ) ||
                !IsFinite(surface.gridOriginX) ||
                !IsFinite(surface.gridOriginZ) ||
                !IsPositiveFinite(surface.maxHeight) ||
                !IsFinite(surface.brushPositionX) ||
                !IsFinite(surface.brushPositionZ) ||
                !IsFinite(surface.brushRadiusPhase) ||
                surface.surfaceRevision < 0L ||
                surface.surfaceRevision > long.MaxValue - 2L ||
                surface.configurationVersion < 1)
            {
                return false;
            }

            for (int index = 0; index < surface.heights.Length; index++)
            {
                float height = surface.heights[index];
                if (!IsFinite(height) || height < 0f || height > surface.maxHeight)
                {
                    return false;
                }
            }

            GameSessionSaveFileDTO session = wire.session;
            return session.roundState >= (int)RoundState.Idle &&
                   session.roundState <= (int)RoundState.Completed &&
                   IsPositiveFinite(session.goalVolume) &&
                   session.revision >= 0L &&
                   session.revision <= long.MaxValue - 2L;
        }

        private static bool IsValid(SurfaceStateSnapshotDTO surface)
        {
            if (!HasValidDimensions(surface.Width, surface.Height, surface.HeightCount) ||
                !IsPositiveFinite(surface.WorldSize.x) ||
                !IsPositiveFinite(surface.WorldSize.y) ||
                !IsFinite(surface.GridOrigin.x) ||
                !IsFinite(surface.GridOrigin.y) ||
                !IsPositiveFinite(surface.MaxHeight) ||
                !IsFinite(surface.BrushPosition.x) ||
                !IsFinite(surface.BrushPosition.y) ||
                !IsFinite(surface.BrushRadiusPhase) ||
                surface.SurfaceRevision < 0L ||
                surface.SurfaceRevision > long.MaxValue - 2L ||
                surface.ConfigurationVersion < 1)
            {
                return false;
            }

            for (int index = 0; index < surface.HeightCount; index++)
            {
                float height = surface.GetHeight(index);
                if (!IsFinite(height) || height < 0f || height > surface.MaxHeight)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsValid(GameSessionStateData session)
        {
            return session.RoundState >= RoundState.Idle &&
                   session.RoundState <= RoundState.Completed &&
                   IsPositiveFinite(session.GoalVolume) &&
                   session.Revision >= 0L &&
                   session.Revision <= long.MaxValue - 2L;
        }

        private static bool HasValidDimensions(int width, int height, float[] heights)
        {
            return heights != null && HasValidDimensions(width, height, heights.Length);
        }

        private static bool HasValidDimensions(int width, int height, int heightCount)
        {
            return width >= 2 && height >= 2 && (long)width * height == heightCount;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && IsFinite(value);
        }

        private static bool IsPositiveFinite(double value)
        {
            return value > 0d && IsFinite(value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool IsFileSystemException(Exception exception)
        {
            return exception is IOException ||
                   exception is UnauthorizedAccessException ||
                   exception is NotSupportedException;
        }

        private void TryDeleteTemporaryFile()
        {
            try
            {
                if (File.Exists(_temporaryFilePath))
                {
                    File.Delete(_temporaryFilePath);
                }
            }
            catch (Exception exception) when (IsFileSystemException(exception))
            {
                // WHY: Cleanup failure must not replace the original persistence result.
            }
        }
    }
}
