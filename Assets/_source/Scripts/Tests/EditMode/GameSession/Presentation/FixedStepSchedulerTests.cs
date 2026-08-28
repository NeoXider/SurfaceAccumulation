using System.Collections.Generic;
using NUnit.Framework;
using SurfaceTool.GameSession.Presentation.Input;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.GameSession.Presentation
{
    public sealed class FixedStepSchedulerTests
    {
        [Test]
        public void Timeline_IsIdenticalAt15_30_60And144Fps()
        {
            List<FixedStepInput> baseline = RunTimeline(120);
            int[] supportedFrameRates = { 15, 30, 60, 144 };

            foreach (int framesPerSecond in supportedFrameRates)
            {
                List<FixedStepInput> actual = RunTimeline(framesPerSecond);
                Assert.That(actual.Count, Is.EqualTo(120), $"Unexpected step count at {framesPerSecond} FPS.");
                for (int index = 0; index < baseline.Count; index++)
                {
                    AssertStepEqual(baseline[index], actual[index], framesPerSecond);
                }
            }
        }

        [Test]
        public void OneShotEdges_AreConsumedOnceWithoutLosingShortTap()
        {
            var scheduler = new FixedStepScheduler();
            var consumer = new RecordingConsumer();
            scheduler.Enqueue(GameInputSignal.AccumulateStarted, 0.009d);
            scheduler.Enqueue(GameInputSignal.AccumulateEnded, 0.010d);
            scheduler.Enqueue(GameInputSignal.RestartRequested, 0.020d);

            int executed = scheduler.AdvanceTo(0.1d, consumer);

            Assert.That(executed, Is.EqualTo(12));
            Assert.That(consumer.Steps.FindAll(step => step.Accumulate).Count, Is.EqualTo(1));
            Assert.That(consumer.Steps.FindAll(step => step.StrokeEnded).Count, Is.EqualTo(1));
            Assert.That(consumer.Steps.FindAll(step => step.RestartRequested).Count, Is.EqualTo(1));
            Assert.That(scheduler.BufferedInputCount, Is.Zero);

            scheduler.Enqueue(GameInputSignal.SaveRequested, 30d);
            int catchUpSteps = scheduler.AdvanceTo(60d, consumer);

            Assert.That(catchUpSteps, Is.Zero, "A long suspension must not replay thousands of fixed steps.");
            Assert.That(scheduler.StepCount, Is.EqualTo(12));
            Assert.That(scheduler.SimulationTime, Is.EqualTo(60d));
            Assert.That(scheduler.RebaseCount, Is.EqualTo(1));
            Assert.That(scheduler.BufferedInputCount, Is.Zero, "Input from the stale timeline must be discarded.");

            scheduler.Enqueue(GameInputSignal.MoveChanged, 60d, Vector2.right);
            int resumedSteps = scheduler.AdvanceTo(60d + FixedStepScheduler.FixedStepSeconds, consumer);

            Assert.That(resumedSteps, Is.EqualTo(1));
            FixedStepInput resumedStep = consumer.Steps[consumer.Steps.Count - 1];
            Assert.That(resumedStep.StepIndex, Is.EqualTo(12));
            Assert.That(resumedStep.Movement, Is.EqualTo(Vector2.right));
        }

        private static List<FixedStepInput> RunTimeline(int framesPerSecond)
        {
            var scheduler = new FixedStepScheduler();
            var consumer = new RecordingConsumer();
            scheduler.Enqueue(GameInputSignal.MoveChanged, 0.05d, new Vector2(1f, 1f));
            scheduler.Enqueue(GameInputSignal.AccumulateStarted, 0.10d);
            scheduler.Enqueue(GameInputSignal.SaveRequested, 0.251d);
            scheduler.Enqueue(GameInputSignal.AccumulateEnded, 0.351d);
            scheduler.Enqueue(GameInputSignal.MoveChanged, 0.50d, Vector2.zero);
            scheduler.Enqueue(GameInputSignal.RestartRequested, 0.70d);
            scheduler.Enqueue(GameInputSignal.LoadRequested, 0.80d);

            double frameDuration = 1d / framesPerSecond;
            for (double frameTime = frameDuration; frameTime < 1d; frameTime += frameDuration)
            {
                scheduler.AdvanceTo(frameTime, consumer);
            }

            scheduler.AdvanceTo(1d, consumer);
            return consumer.Steps;
        }

        private static void AssertStepEqual(FixedStepInput expected, FixedStepInput actual, int framesPerSecond)
        {
            string context = $"Mismatch at step {expected.StepIndex}, {framesPerSecond} FPS.";
            Assert.That(actual.StepIndex, Is.EqualTo(expected.StepIndex), context);
            Assert.That(actual.StepEndTime, Is.EqualTo(expected.StepEndTime).Within(1e-12d), context);
            Assert.That(actual.DeltaTime, Is.EqualTo(expected.DeltaTime), context);
            Assert.That(actual.Movement, Is.EqualTo(expected.Movement), context);
            Assert.That(actual.Accumulate, Is.EqualTo(expected.Accumulate), context);
            Assert.That(actual.StrokeEnded, Is.EqualTo(expected.StrokeEnded), context);
            Assert.That(actual.RestartRequested, Is.EqualTo(expected.RestartRequested), context);
            Assert.That(actual.SaveRequested, Is.EqualTo(expected.SaveRequested), context);
            Assert.That(actual.LoadRequested, Is.EqualTo(expected.LoadRequested), context);
        }

        private sealed class RecordingConsumer : IFixedStepInputConsumer
        {
            public List<FixedStepInput> Steps { get; } = new List<FixedStepInput>();

            public void ExecuteFixedStep(FixedStepInput input)
            {
                Steps.Add(input);
            }
        }
    }
}
