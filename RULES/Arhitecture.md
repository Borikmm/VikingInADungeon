
## О чем этот документ 
Здесь описана техническая архитектура для игры.
Нужно ей следовать. Агенты не могут его изменять.

## Описание архитектуры
Data-driven Layered Architecture
Архитектура состоит из слоев:
- Data
- Game Logic
- View
- Input
- UI
- Save/Load
- Utils


## Change And Architecture Rules

- Make the smallest coherent change that solves the requested problem.
- Extend existing architecture before creating a parallel system.
- Preserve public APIs, serialized field names, scenes, prefabs,
  ScriptableObjects, save formats, and data layouts unless migration is part of
  the task.
- Prefer explicit references, narrow components, plain classes, and small
  adapters over new global managers or frameworks.
- Do not add Manager, Service, EventBus, Singleton, DI, ServiceLocator, state
  machine, object pool, or interface layers without a concrete current need.
- Use configuration for genuinely tunable or reusable content. Do not turn every
  local value into a global config asset.
- Implement only what the human requested and the smallest support required to
  make it work. Do not add settings, controls, documents, states, or architecture
  for completeness. If an unrequested detail seems necessary with 80% or higher
  confidence, propose it and wait for approval; otherwise omit it.
- A player-controlled camera config contains only the tuning explicitly requested
  by the human. Keep implementation constants such as fixed view orientation or
  safety bounds local unless configurability was requested.
- Do not refactor unrelated code or revert user-owned changes.
- Treat generated files and third-party packages as read-only unless the task
  explicitly targets them.