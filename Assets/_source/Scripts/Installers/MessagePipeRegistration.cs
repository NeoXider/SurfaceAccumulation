using MessagePipe;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.UseCases;
using SurfaceTool.SurfaceAccumulation.DTO.Events;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.UseCases;
using VContainer;

namespace SurfaceTool.Installers
{
    internal static class MessagePipeRegistration
    {
        internal static void Register(IContainerBuilder builder)
        {
            MessagePipeOptions options = builder.RegisterMessagePipe(configure =>
            {
                configure.InstanceLifetime = InstanceLifetime.Singleton;
                configure.RequestHandlerLifetime = InstanceLifetime.Singleton;
            });

            RegisterEventBrokers(builder, options);
            RegisterRequestHandlers(builder, options);
        }

        private static void RegisterEventBrokers(IContainerBuilder builder, MessagePipeOptions options)
        {
            builder.RegisterMessageBroker<AccumulationAppliedEventDTO>(options);
            builder.RegisterMessageBroker<SurfaceResetEventDTO>(options);
            builder.RegisterMessageBroker<RoundStartedEventDTO>(options);
            builder.RegisterMessageBroker<RoundCompletedEventDTO>(options);
            builder.RegisterMessageBroker<GameSavedEventDTO>(options);
            builder.RegisterMessageBroker<GameLoadedEventDTO>(options);
            builder.RegisterMessageBroker<GamePersistenceFailedEventDTO>(options);
            builder.RegisterMessageBroker<InputBufferOverflowEventDTO>(options);
        }

        private static void RegisterRequestHandlers(IContainerBuilder builder, MessagePipeOptions options)
        {
            builder.RegisterRequestHandler<
                MoveBrushRequestDTO,
                MoveBrushResultDTO,
                MoveBrushUseCase>(options);
            builder.RegisterRequestHandler<
                AdvanceBrushRadiusRequestDTO,
                AdvanceBrushRadiusResultDTO,
                AdvanceBrushRadiusUseCase>(options);
            builder.RegisterRequestHandler<
                ApplyAccumulationRequestDTO,
                ApplyAccumulationResultDTO,
                ApplyAccumulationUseCase>(options);
            builder.RegisterRequestHandler<
                ResetSurfaceRequestDTO,
                ResetSurfaceResultDTO,
                ResetSurfaceUseCase>(options);
            builder.RegisterRequestHandler<
                CaptureSurfaceStateRequestDTO,
                SurfaceTool.SurfaceAccumulation.DTO.Snapshots.SurfaceStateSnapshotDTO,
                CaptureSurfaceStateUseCase>(options);
            builder.RegisterRequestHandler<
                RestoreSurfaceStateRequestDTO,
                RestoreSurfaceStateResultDTO,
                RestoreSurfaceStateUseCase>(options);

            builder.RegisterRequestHandler<StartRoundRequestDTO, StartRoundResultDTO, StartRoundUseCase>(options);
            builder.RegisterRequestHandler<
                RecordAccumulatedVolumeRequestDTO,
                RecordAccumulatedVolumeResultDTO,
                RecordAccumulatedVolumeUseCase>(options);
            builder.RegisterRequestHandler<CompleteRoundRequestDTO, CompleteRoundResultDTO, CompleteRoundUseCase>(options);
            builder.RegisterRequestHandler<RestartGameRequestDTO, RestartGameResultDTO, RestartGameUseCase>(options);
            builder.RegisterRequestHandler<SaveGameRequestDTO, SaveGameResultDTO, SaveGameUseCase>(options);
            builder.RegisterRequestHandler<LoadGameRequestDTO, LoadGameResultDTO, LoadGameUseCase>(options);
            builder.RegisterRequestHandler<InitializeGameRequestDTO, InitializeGameResultDTO, InitializeGameUseCase>(options);
        }
    }
}
