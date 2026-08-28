using System;
using System.IO;
using NUnit.Framework;
using SurfaceTool.GameSession.UseCases.Persistence;
using SurfaceTool.GameSession.UseCases.Ports;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.Infrastructure.Persistence;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.GameSession.Persistence
{
    public sealed class JsonGameSaveRepositoryTests
    {
        private string _directoryPath;
        private string _saveFilePath;
        private JsonGameSaveRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _directoryPath = Path.Combine(Path.GetTempPath(), "SurfaceTool", Guid.NewGuid().ToString("N"));
            _saveFilePath = Path.Combine(_directoryPath, "save-v1.json");
            _repository = new JsonGameSaveRepository(_saveFilePath);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directoryPath))
            {
                Directory.Delete(_directoryPath, true);
            }
        }

        [Test]
        public void WriteThenRead_RoundTripsAggregateState()
        {
            GameSaveData expected = CreateSaveData(0.4f, RoundState.Running, 7L);

            GameSaveWriteResult write = _repository.Write(expected);
            GameSaveReadResult read = _repository.Read();

            Assert.That(write.Status, Is.EqualTo(PersistenceStatus.Success));
            Assert.That(read.Status, Is.EqualTo(PersistenceStatus.Success));
            Assert.That(read.Data.SchemaVersion, Is.EqualTo(expected.SchemaVersion));
            Assert.That(read.Data.UnixTimestampSeconds, Is.EqualTo(expected.UnixTimestampSeconds));
            Assert.That(read.Data.Surface.Width, Is.EqualTo(expected.Surface.Width));
            Assert.That(read.Data.Surface.Height, Is.EqualTo(expected.Surface.Height));
            Assert.That(read.Data.Surface.WorldSize, Is.EqualTo(expected.Surface.WorldSize));
            Assert.That(read.Data.Surface.GridOrigin, Is.EqualTo(expected.Surface.GridOrigin));
            Assert.That(read.Data.Surface.BrushPosition, Is.EqualTo(expected.Surface.BrushPosition));
            Assert.That(read.Data.Surface.BrushRadiusPhase, Is.EqualTo(expected.Surface.BrushRadiusPhase));
            Assert.That(read.Data.Surface.SurfaceRevision, Is.EqualTo(expected.Surface.SurfaceRevision));
            Assert.That(read.Data.Surface.ConfigurationVersion, Is.EqualTo(expected.Surface.ConfigurationVersion));
            CollectionAssert.AreEqual(expected.Surface.CopyHeights(), read.Data.Surface.CopyHeights());
            Assert.That(read.Data.Session.RoundState, Is.EqualTo(expected.Session.RoundState));
            Assert.That(read.Data.Session.GoalVolume, Is.EqualTo(expected.Session.GoalVolume));
            Assert.That(read.Data.Session.Revision, Is.EqualTo(expected.Session.Revision));
            Assert.That(File.Exists(_saveFilePath + ".tmp"), Is.False);
        }

        [Test]
        public void Read_WhenJsonIsCorrupt_ReturnsInvalidData()
        {
            Directory.CreateDirectory(_directoryPath);
            File.WriteAllText(_saveFilePath, "{ definitely-not-json }");

            GameSaveReadResult result = _repository.Read();

            Assert.That(result.Status, Is.EqualTo(PersistenceStatus.InvalidData));
        }

        [Test]
        public void SecondWrite_AtomicallyReplacesSlotAndRemovesStaleTemp()
        {
            Assert.That(_repository.Write(CreateSaveData(0.1f, RoundState.Idle, 1L)).Succeeded, Is.True);
            File.WriteAllText(_saveFilePath + ".tmp", "stale partial write");

            GameSaveWriteResult write = _repository.Write(CreateSaveData(0.8f, RoundState.Completed, 2L));
            GameSaveReadResult read = _repository.Read();

            Assert.That(write.Succeeded, Is.True);
            Assert.That(read.Succeeded, Is.True);
            Assert.That(read.Data.Surface.GetHeight(0), Is.EqualTo(0.8f));
            Assert.That(read.Data.Session.RoundState, Is.EqualTo(RoundState.Completed));
            Assert.That(read.Data.Session.Revision, Is.EqualTo(2L));
            Assert.That(File.Exists(_saveFilePath + ".tmp"), Is.False);
        }

        private static GameSaveData CreateSaveData(float firstHeight, RoundState roundState, long revision)
        {
            var surface = new SurfaceStateSnapshotDTO(
                2,
                2,
                new Vector2(4f, 3f),
                new Vector2(-2f, -1.5f),
                1f,
                new[] { firstHeight, 0.2f, 0.3f, 0.4f },
                new Vector2(0.25f, -0.5f),
                2.75d,
                11L);
            var session = new GameSessionStateData(roundState, 20d, revision);
            return new GameSaveData(GameSaveData.CurrentSchemaVersion, 1_700_000_000L, surface, session);
        }
    }
}
