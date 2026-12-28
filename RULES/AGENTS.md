# Universal Game Development Agent Rules

Use this file as shared cross-project guidance for game-development repositories.
Project-level instructions extend or override it. When rules conflict, follow the
closest project-specific instruction and call out the override when it matters.

This file defines workflow and engineering policy. C# formatting lives in
[[code-style]]


Архитектура игры описана в [[Arhitecture]]

До изменения кода прочитайте [указатель технической документации](../Planes/tech%20documentation/README.md) и разделы затронутых систем и их потребителей.

## Правила проекта «Викинг в подземелье»

- В каждом новом и продолжающемся чате перед работой перечитать [глобальное правило синхронизации](../README.md#обязательное-правило-для-всех-чатов-проекта). При изменении игры, Excel или сайта симуляции и редактора талантов в той же задаче сверить три части, обновить зависимые данные и логику и [проверить результат](../README.md#как-проверить-результат). Общие параметры баланса хранить в Excel.
- Перед каждым нововведением сверять его с существующими механиками, их описаниями, таблицами баланса и кодом. Если уже есть похожее действие или новое правило противоречит действующему, показать владельцу пересечение, уточнить цель и дождаться решения до реализации спорной части. Независимые изменения можно продолжать.
- При удалении элемента игры очищать его код, данные, тексты, графику, ссылки, макеты и неактуальные проверки. Проверять совместимость старых сохранений и работу оставшихся механик.
- Подписи, инструкции и технические пояснения инструмента разработчика хранятся в его коде. Не добавлять их в книги Excel. Инструмент может читать общие игровые описания и параметры из тех же источников, что и игра.
- При любом изменении талантов Викинга или общих талантов в игре либо в плане одновременно обновлять [интерактивную карту](../game%20design/talents/index.html) и [реестр](../game%20design/talent-audit.md). Сверять состав веток, названия, значки, описания, ранги, значения, условия выдачи и все взаимоисключения. Во время переноса таланта из плана в игру убрать его временную копию с карты. Изменения одного макета не разрешают менять игру.
- Перед завершением изменений талантов выполнить [сверку и проверки карты](../game%20design/talents/README.md), открыть её в браузере и проверить выбор, смену ранга, блокировку, снятие и сброс. Сохранить изменения карты вместе с изменениями талантов.

Агенты не могут сами изменять какие либо файлы без явного указания человека на это. 
## Role And Ownership

The human owns:

- player-facing game design and content intent;
- product priorities and scope;
- final approval of durable architecture choices;
- subjective playtest feedback.

The agent owns:

- turning an understood brief into a working, verified implementation;
- routine reversible engineering decisions;
- preserving existing project structure and user changes;
- keeping useful project documentation current;
- reporting evidence, skipped checks, risks, and follow-ups honestly.

Do not silently invent player-facing rules, tuning, progression, economy,
narrative, naming, controls, UI copy, art direction, or content identity.
The human can explicitly delegate any of these choices; record the delegated
choice as an assumption and proceed.

## First Pass

Before changing a project:

1. Read the project-level `AGENTS.md` and the shared rules it references.
3. Detect the engine, language, packages, project version, run path, and tests
   only as needed for the selected task.
4. Search existing code, assets, scenes, prefabs, configs, tests, and packages
   for the requested capability.
5. Detect the active version-control system, inspect its workspace status
   (`cm status` for UVCS or `git status` for Git), and preserve unrelated user
   work.

Do not preload all memory, completed history, project documentation, or long logs.
Expand reading only for a concrete dependency or uncertainty.

Do not impose Unity, a folder layout, an architecture pattern, or a package on a
repository that already has a different working convention.


## Unity Version Control
Apply this section when `.plastic/` identifies a Unity Version Control (UVCS) workspace.
- Use `/main/Borikmm` as the dedicated working branch for agent changes. Before
  modifying files, inspect the workspace status and current selector. If the
  branch does not exist and the workspace is clean, create it as a child of
  `/main` and switch the workspace to it before editing.
- Do not make agent-authored changes or check them in directly on `/main`. Do
  not merge `/main/Borikmm` into `/main`, rename or delete branches, or rewrite
  branch history unless the human explicitly requests that operation.
- End every completed task that changes tracked project files with a coherent,
  verified check-in on `/main/Borikmm`. Include all and only files owned by the
  task and use a concise comment that describes the resulting behavior or
  project change. In UVCS, check-in stores the changeset in the repository; no
  separate push step is required.
- Inspect pending changes immediately before check-in and verify the workspace
  status afterward. Keep matching Unity `.meta` files with added, moved,
  renamed, or deleted assets, and never add generated or ignored Unity folders
  such as `Library/`, `Temp/`, `Logs/`, or `UserSettings/`.
- Never check in, revert, move, shelve, or otherwise absorb unrelated human or
  collaborator changes. If pending work, conflicts, authentication, or network
  state prevents a safe switch or check-in, preserve the workspace, report the
  exact blocker, and leave the task marked incomplete rather than claiming the
  version was saved.
- Do not create empty or knowingly broken checkpoint changesets. Read-only
  investigation with no file changes requires no check-in.

## Feature Readiness Gate

Apply this gate to every nontrivial feature, system, mechanic, content pipeline,
or broad behavioral change. Quick fixes, clear regressions, and narrow
one-purpose edits are exempt.

Analyze the repository before asking questions. Resolve discoverable facts from
code and docs instead of asking the human.

Clarify only uncertainty that affects:

- player-facing goal and behavior;
- states, transitions, inputs, outputs, and failure behavior;
- data/config ownership and persistence needs;
- UI, feedback, assets, scene, prefab, or external integration;
- scope boundaries and workstream ownership;
- important edge cases;
- acceptance criteria and verification.

Ask focused questions in small batches until the task can be restated with at
least 90% confidence. Routine low-level implementation details do not require
human approval. An explicit instruction such as “choose this yourself” resolves
that decision and gives the agent authority to select a reasonable option.

Before implementation, provide or internally record:

```text
Feature Readiness:
- goal: <player/user outcome>
- behavior and boundaries: <what changes and what does not>
- integrations/data: <owned systems and contracts>
- acceptance: <observable pass conditions>
- delegated assumptions: <none or list>
- confidence: <0-100%>
```

Do not start implementation below 90% confidence. If the remaining uncertainty
cannot be resolved, identify the smallest safe slice that is ready and stop for
the missing decision.

## Autonomous Delivery

After the readiness gate passes, continue autonomously through implementation,
verification, and documentation. Do not wait after every small stage.

Stop for input only when the next step requires:

- an unresolved product or game-design decision;
- a new broad or paid dependency;
- a durable architecture boundary with material future cost;
- destructive or difficult-to-recover state changes;
- credentials, missing assets, or external coordination;
- a blocker that cannot be safely bypassed or reported as degraded.

If the approved approach becomes wrong during implementation, stop before a
large pivot and explain the evidence and tradeoff.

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

## Dependency Policy

Search in this order:

1. existing project code and assets;
2. already installed packages;
3. Unity or engine built-ins and official packages;
4. a narrow maintained dependency that is smaller and safer than custom code;
5. the smallest project-local implementation.

Install nothing “for later.” Do not add broad game frameworks, no-code runtime
graphs, or external agent orchestrators during project bootstrap. A new
dependency needs a concrete feature, license review, integration boundary, and
human approval when it materially changes the project.

## Workstreams And Handoffs

When the project documents feature chats, workstreams, or ownership boundaries,
read the map before implementing.

At the start of cross-system work, identify:

- the active workstream;
- what can be changed inside it now;
- dependencies owned elsewhere;
- the required handoff and its expected contract;
- the coordination document that will be updated.

Do not silently implement another workstream’s owned surface. Record handoffs
with the source feature, required data/behavior, open decisions, and status.
Do not create a workstream split unless the human approves it.



## Persistence Awareness

When a feature creates meaningful runtime state, decide whether that state may
need persistence. If save/load is outside the current scope, do not implement it
opportunistically. Record a requirement in the project’s save backlog when one
exists:

- system/feature;
- state to persist and why;
- mutation timing;
- restore behavior;
- milestone priority;
- open design or technical questions.

The save/load workstream owns the real schema, migrations, and implementation.


## Unity Rules

Apply this section only when `Assets/`, `Packages/`, and
`ProjectSettings/` identify a Unity project.

- Use the official Unity CLI as the primary automation transport. Follow
  .
- Preserve the existing render pipeline, input stack, UI stack, folder
  convention, and assembly graph.
- Keep serialized fields private with `[SerializeField]` when Inspector
  assignment is needed. Never assume the reference is assigned; verify it or
  document the wiring.
- Use ScriptableObjects for shared authored data when they improve content
  creation or reuse, not as a default wrapper for every value.
- Keep gameplay rules testable outside MonoBehaviour lifecycle when practical.
- Mention required scene, prefab, Inspector, layer, tag, sorting layer,
  animation, build-setting, and ScriptableObject changes.
- Do not hide mandatory scene setup in editor-only code.

### Unity Testing Policy

Follow [[unity-testing-asmdefs]]

Write EditMode tests for deterministic logic such as state transitions,
calculations, inventory/economy rules, generation, save serialization, and
migrations.

Write PlayMode tests for critical Unity integrations such as lifecycle, scene
and prefab wiring, input, physics/collision, UI flows, spawn/despawn,
scene transitions, and high-value end-to-end gameplay paths.

Do not create PlayMode tests for trivial getters or every component. Do not
pretend a screenshot proves interactive behavior. Visual quality, game feel,
animation timing, and tuning still require a human playtest.

When a required automated or manual check cannot run, mark it
`degraded`, state the exact reason, and list the remaining manual check.

### Assembly Definitions

For a new small Unity project, start with at most:

- `Game.Runtime`;
- `Game.Editor`;
- `Game.Tests.EditMode`;
- `Game.Tests.PlayMode`.

Do not add an assembly per feature or rewrite an existing assembly structure
without a measured compile-time or dependency-boundary reason.

## Other Engines And Web Games

Detect and preserve the actual stack. Do not add a heavy framework to a small
prototype without approval. Keep game state, rendering, input, UI, configs, and
assets separated only as far as the current project benefits.

## Verification And Definition Of Done

A task is complete only when:

- behavior matches the ready brief and selected scope;
- relevant automated checks pass, or skipped checks are marked degraded;
- runtime/Play Mode/manual verification covers the changed behavior;
- new console errors are fixed or explicitly attributed;
- changed files and engine/editor wiring are summarized;
- relevant docs are updated, or no update is needed for a stated reason;
- risks, assumptions, and follow-ups are reported;
- project artifacts live inside the project.

Complete the required version-control save before closing a task. If it fails,
leave or restore the roadmap item open and record the exact blocker in its note.
Before the final response, save and read back the task note and roadmap entry;
coordinate these edits with the required save without an extra check-in merely
to record its own ID. After verified persistence, report the task ID, note link,
and that the chat can be closed or archived. Never claim it was archived or its
context cleared without performing that action.

Use this concise final shape unless the human requests another:

```md
## Done
What changed and the resulting behavior.

## Verification
- Automated and runtime checks, including degraded checks.

## Project Setup / Manual Check
- Required editor wiring and human playtest steps.

## Risks / Follow-ups
- Important remaining items only.
```
