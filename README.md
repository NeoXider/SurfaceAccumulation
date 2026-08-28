# Surface Accumulation

Unity-проект с runtime-накоплением материала на регулярном heightfield. Полусферический инструмент перемещается над поверхностью, изменяет радиус по `AnimationCurve` и создаёт суммируемый объёмный след; swept-обработка сохраняет его непрерывность при быстром движении. Решение оформлено как небольшая проверяемая игровая механика с раздельными слоями, сохранением состояния и обновлением одного `Mesh`.

Короткое видео: [surface-accumulation-demo.mp4](Media/surface-accumulation-demo.mp4).

![Непрерывный объёмный след](Media/surface-accumulation-trail.png)

## Управление

- `WASD` — перемещение инструмента;
- `Space` — накопление материала;
- `R` — очистить поверхность и начать новый раунд;
- `F5` — сохранить текущий checkpoint;
- `F9` — загрузить последний checkpoint.

После достижения целевого объёма накопление приостанавливается, но перемещение и команды `F5`, `F9`, `R` продолжают работать.

## Хранение материала и обновление Mesh

Источник истины — заранее выделенный row-major `float[]` размером `width × depth` в `HeightfieldModel`: каждый элемент хранит абсолютную высоту узла регулярной сетки. Повторное воздействие добавляет только недостающую часть до hemispherical cap, а swept interval адаптивно дискретизируется между предыдущей и текущей позициями инструмента.

Topology, индексы и рабочие buffers `Mesh` создаются один раз. Domain сообщает одно batch-изменение и dirty rectangle через R3; `SurfaceMeshPresenter` объединяет изменения до `LateTick`, после чего View выполняет не более одного `Mesh.SetVertexBufferData` за render frame. `Mesh`, normals и UI не входят в сохраняемое состояние и полностью восстанавливаются из heightfield.

## Архитектура

| Библиотека | Версия | Роль |
|---|---:|---|
| [VContainer](https://github.com/hadashiA/VContainer) | 1.19.0 | composition root и constructor injection |
| [MessagePipe](https://github.com/Cysharp/MessagePipe) | 1.8.2 | запросы между Presenter и UseCases, события между фичами |
| [R3](https://github.com/Cysharp/R3) | 1.3.1 | read-only изменения Domain для Presenters |
| [UniTask](https://github.com/Cysharp/UniTask) | 2.5.11 | Unity-зависимость MessagePipe |

```text
Assets/_source/
├── Configs/
├── Materials/
├── Scenes/
└── Scripts/
    ├── Features/
    │   ├── SurfaceAccumulation/
    │   │   ├── DTO/{Events,Requests,Results,Snapshots}/
    │   │   ├── Domain/{Models,Services,ValueObjects}/
    │   │   ├── UseCases/
    │   │   ├── Infrastructure/Configuration/
    │   │   └── Presentation/{Presenters,Views}/
    │   └── GameSession/
    │       ├── DTO/{Events,Requests,Results}/
    │       ├── Domain/Models/
    │       ├── UseCases/{Handlers,Persistence,Ports}/
    │       ├── Infrastructure/Persistence/
    │       └── Presentation/{Input,Presenters,Views}/
    ├── Installers/
    └── Tests/{EditMode,PlayMode}/
```

Тринадцать asmdef фиксируют границы фич, слоёв, composition root и тестов; namespace следует формату `SurfaceTool.<Feature>.<Layer>...`.

## Сохранение

Versioned JSON slot в `Application.persistentDataPath/SurfaceTool/save-v1.json` содержит параметры сетки, heights, позицию инструмента, фазу радиуса, состояние раунда и revisions. Запись использует временный файл с последующей заменой; загрузка сначала валидирует схему и данные, затем атомарно восстанавливает обе фичи с rollback при ошибке. `F5` создаёт ручной checkpoint, `F9` возвращает его, а штатное завершение сохраняет актуальное состояние для следующего запуска.

![Восстановленный после запуска след](Media/surface-accumulation-restored.png)

## Проверка

- Unity compile — успешно;
- EditMode — `18/18`;
- PlayMode — `2/2`;
- всего `20` основных тестов;
- allocation gate — `0 B` managed allocations за `120` прогретых шагов gameplay/presentation;
- проверены swept trail, пересечения, volume accounting, фиксированный timestep, Mesh upload, save/load, rollback, restart и восстановление состояния.

## Фактически затраченное время

1 рабочий день.

## Основные ограничения

- одна высота на XZ-координату: нет пещер, навесов и вертикальных стенок;
- фиксированное разрешение регулярной сетки;
- solver и Mesh upload выполняются на CPU/main thread;
- визуальная геометрия не синхронизируется с `MeshCollider`;
- малый радиус относительно шага сетки усиливает aliasing;
- центр инструмента ограничен grid, но визуальный cap может частично выйти за его границу;
- один локальный save slot без cloud, backup, migrations и профилей.

## Предложения по улучшению

1. После профилирования сеток 128² и 256² перенести тяжёлые вычисления в Jobs + Burst.
2. Разбить heightfield на chunks и загружать только изменённые ranges vertex buffer.
3. Добавить сменный Compute Shader backend за тем же UseCase API.
4. Реализовать LOD/adaptive grid и radius-aware boundary clamp.
5. Добавить backup/migrations, replay benchmark и редкое асинхронное обновление collider.
