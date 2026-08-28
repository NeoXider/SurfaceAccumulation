using NUnit.Framework;
using SurfaceTool.GameSession.Domain.Models;

namespace SurfaceTool.Tests.EditMode.GameSession.Domain
{
    public sealed class GameSessionModelTests
    {
        [Test]
        public void RoundLifecycle_StartsRecordsCompletesAndRestartsAuthoritativeProgress()
        {
            using var model = new GameSessionModel(3d);

            Assert.That(model.StartRound(), Is.True);
            Assert.That(model.RoundState, Is.EqualTo(SessionRoundState.Running));
            Assert.That(model.CompleteRound(), Is.False);
            Assert.That(model.RecordAccumulatedVolume(1.25d, out bool firstGoalReached), Is.True);
            Assert.That(firstGoalReached, Is.False);
            Assert.That(model.AccumulatedVolume, Is.EqualTo(1.25d));
            Assert.That(model.RecordAccumulatedVolume(1.75d, out bool secondGoalReached), Is.True);
            Assert.That(secondGoalReached, Is.True);
            Assert.That(model.CompleteRound(), Is.True);
            Assert.That(model.RoundState, Is.EqualTo(SessionRoundState.Completed));

            long restartRevision = model.Restart();

            Assert.That(model.IsReady, Is.True);
            Assert.That(model.RoundState, Is.EqualTo(SessionRoundState.Idle));
            Assert.That(model.AccumulatedVolume, Is.Zero);
            Assert.That(restartRevision, Is.EqualTo(5L));

            Assert.That(
                model.CanRestore(new SessionStateSnapshot(SessionRoundState.Running, 3d, 1L), 2d),
                Is.True);
            Assert.That(
                model.CanRestore(new SessionStateSnapshot(SessionRoundState.Running, 4d, 1L), 2d),
                Is.False,
                "A save cannot replace the scene-configured goal.");
            Assert.That(
                model.CanRestore(new SessionStateSnapshot(SessionRoundState.Running, 3d, 1L), 3d),
                Is.False,
                "A running save cannot already satisfy the completion goal.");
            Assert.That(
                model.CanRestore(new SessionStateSnapshot(SessionRoundState.Completed, 3d, 1L), 2d),
                Is.False,
                "A completed save must contain enough authoritative surface volume.");
        }
    }
}
