# Unity Testing Policy & Assembly Definitions

Extends [project instructions](../../AGENTS.md). Use the project's Unity and Unity Test Framework versions.
Reuse existing tests; follow [Unity CLI](unity-cli.md) for automation and check
installed command support before using flags.

## Test Scope

- Test changed behavior and important failure cases. Add a small regression test
  for a reproducible bug when practical; confirm it detects the original defect.
- Prefer **EditMode** for calculations, state transitions, inventory/economy,
  generation, serialization, migrations, and Editor tooling.
- Use **PlayMode** for critical lifecycle, input, physics, UI, spawn/despawn,
  and scene flows. Wiring tests must exercise the actual relevant prefab/scene.
- Prefer `[Test]` / `[TestCase]`; use `[UnityTest]` when frame progression or
  Unity yield instructions are required. [1]
- Assert observable outcomes. Avoid tests for trivial getters, Unity internals,
  or assertions that merely repeat the implementation. No blanket coverage target.

## Assembly Boundaries

Preserve the existing assembly graph. For a new small project, create only the
needed assemblies from this set; split further only for a measured compile-time
or concrete dependency-boundary reason.

| Assembly | Platform scope | Project references |
| --- | --- | --- |
| `Game.Runtime` | Required runtime targets | No Editor or test assemblies |
| `Game.Editor` | Editor only | `Game.Runtime` |
| `Game.Tests.EditMode` | Editor only | Runtime; Editor when needed |
| `Game.Tests.PlayMode` | Any Platform or required targets | Runtime; no Editor dependencies |

- Create test asmdefs with the installed Test Runner's template/configuration.
  Keep NUnit and test tooling in test assemblies; exclude tests from normal
  Player builds. Production code must never reference test assemblies. [1][2]
- An asmdef cannot reference `Assembly-CSharp`. If necessary, identify the
  smallest viable assembly boundary; follow the architecture approval rules
  before a broad migration. Never add a root `Assets/` asmdef as a shortcut. [3]

## Reliable Tests

- Keep fixtures independent: control randomness/time, isolate external services,
  and clean up created objects, subscriptions, static state, files, and settings.
- Prefer small fixtures. Wait for a meaningful condition or required engine step
  with a bounded timeout; avoid arbitrary sleeps.
- Investigate unexpected errors. Declare intentional logs narrowly with
  `LogAssert.Expect`; never hide failures by weakening assertions or disabling tests.

## Execution and Evidence

- During iteration: finish compilation/import, run relevant EditMode tests,
  then required PlayMode tests. Filter by test, fixture, category, or assembly
  using supported tooling. Do not require Git-based selection in UVCS projects.
- Before completing a behavior-changing task, run the project's final gate.
  If none exists, run each existing EditMode/PlayMode suite once on the final
  state. Documentation/formatting-only changes do not require runtime suites. [4]
- Reuse results for unchanged code/assets/settings. Repeat only after a relevant
  change, a resolved environment failure, or explicit flakiness investigation.
  A passing retry does not erase an earlier failure.
- Check a target Player build when assembly boundaries, platform dependencies,
  or scripting backend change, and at release gates. Editor PlayMode alone does
  not verify Player behavior. Run performance/coverage suites when relevant.
- For direct Editor `-runTests`, omit `-quit`. Use `-nographics` only when
  the checks do not require rendering or a graphics device. [5][6]
- Read the completed result and logs. Report scope, passed/failed/skipped counts,
  and artifact paths. Zero selected tests or successful compilation is not a pass.
  Keep reports inside the project in a VCS-ignored location; separate modes and
  preserve final-suite reports from targeted-run overwrites.
- Report real test failures as `failed`. Mark unavailable required checks
  `degraded` with the exact blocker and remaining verification steps.
  Game feel, visual quality, and tuning require human playtesting.

## References

These are project rules adapted from Unity guidance, not a verbatim standard.
Use documentation matching the installed versions.

[1]: https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/edit-mode-vs-play-mode-tests.html
[2]: https://docs.unity3d.com/6000.0/Documentation/Manual/assembly-definitions-creating.html
[3]: https://docs.unity3d.com/6000.0/Documentation/Manual/assembly-definitions-referencing.html
[4]: https://github.com/Unity-Technologies/skills/blob/main/skills/unity-cli/references/build-run-test.md
[5]: https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html
[6]: https://docs.unity3d.com/6000.0/Documentation/Manual/EditorCommandLineArguments.html

