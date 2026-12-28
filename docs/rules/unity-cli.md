# Unity CLI: Test Execution

Use this file to run real Unity Test Framework tests and evaluate their results.
Test selection, test authoring, and final gates follow [unity-testing.md](unity-testing.md).

## 1. Preparation

- Resolve the absolute Unity project path, its Editor version from
  `ProjectSettings/ProjectVersion.txt`, installed packages, and existing tests.
  Use that Editor version.
- Identify the standalone Unity CLI. Read `unity --version` and the selected
  route's help/schema once; repeat discovery only when tools/packages change.
  Installed help is authoritative. [1]
- Choose the smallest test/fixture covering the changed behavior. Add a meaningful
  test under the testing policy if coverage is missing. A placeholder assertion
  or compilation alone cannot verify the feature.
- For every submitted run, create a new directory in the project's ignored test-output folder,
  for example `Logs/Tests/<run-id>/`. Record mode, filter, and start time.
  Replace every `<...>` below with an actual value; paths must be absolute.

## 2. Open Editor: Reuse Its Test Runner

Prefer an already available Unity Pipeline connection for iteration. It requires
`com.unity.pipeline`; installation follows the project's dependency policy.
Explicitly target the project and discover the installed test command schema. [2][3]

```text
unity command --project-path "<PROJECT>" --query test --detail full --format json
unity command --project-path "<PROJECT>" editor status --format json
```

- Confirm the correct Editor, completed import/compilation, and stopped Play Mode.
  Preserve the user's active play session and unsaved work.
- After a batch of edits, request `script recompile` only when needed, then read
  `script recompile_status` until compilation completes. Fix compile errors first.
  Ensure background Editor updates continue; restore temporary settings you change.
- Discover test names with `test list` when needed; reuse the inventory until
  tests or assembly definitions change.
- Use the installed schema. Current examples are below; older packages may expose
  different names/flags. Pipeline `editor` means EditMode; `playmode` means PlayMode.

```text
unity command --project-path "<PROJECT>" test run --mode editor --filter "<TEST_OR_FIXTURE>" --async-tests true --format json
unity command --project-path "<PROJECT>" test status --format json
```

Confirm no test run is active; never overlap live and batch runs for this project.
Submit once, then poll status at reasonable intervals until a terminal result.
Apply a finite overall deadline. A request timeout may leave tests running:
inspect status before retrying; cancel only your own run if necessary.
Save the final structured result and relevant logs in the run directory.
Do not assume the batch `--output` flag exists on live commands.

## 3. Closed Project: Batch Tests

`unity test` starts a separate Editor; use it only when the project is closed.
Read `unity test --help` once. The following writes NUnit XML and an Editor log;
600 seconds is an example deadline, adjustable to known suite/import duration. [4]

```text
unity test "<PROJECT>" --mode EditMode --filter "<TEST_OR_FIXTURE>" --output "<RUN_DIR>/editmode-targeted.xml" --timeout 600 --format json --non-interactive -- -logFile "<RUN_DIR>/editmode-targeted.log"
```

If standalone CLI is unavailable, invoke the installed Editor directly: [5]

```text
"<UNITY_EDITOR>" -batchmode -projectPath "<PROJECT>" -runTests -testPlatform EditMode -testFilter "<TEST_OR_FIXTURE>" -testResults "<RUN_DIR>/editmode-targeted.xml" -logFile "<RUN_DIR>/editmode-targeted.log"
```

In PowerShell, prefix the quoted executable with `&`. Give direct Editor runs a
finite process-runner timeout; do not invent a Unity `-testTimeout` flag.
After a timeout, confirm your process has stopped before another run;
terminate only processes owned by that run.

- For PlayMode, change the mode and output filenames. For the policy's final
  suites, remove the filter and use separate final-result files.
- Run one test job per project. Never bypass a lock or close/kill the user's
  Editor to make room. If no working route exists, report the precise blocker.
- Omit `-quit` with `-runTests`. Avoid `-runSynchronously` as a default:
  it excludes multi-frame tests. Use `-nographics` only for GPU-independent checks.
  With `unity test`, let the wrapper supply its reserved Editor flags. [4][5][6]

## 4. Accept Evidence, Then Stop

- Inspect the completed run, its actual test selection, result, and logs.
  A launch acknowledgment, exit code zero, or initial 0/0 status is insufficient.
  Match live results to this request using its run ID or start time and filter.
- For NUnit XML, inspect `result`, `passed`, `failed`, `inconclusive`,
  `skipped`, and individual failures. A clean pass requires `result="Passed"`,
  expected tests to have run, at least one pass, zero failures/inconclusive
  results, and no
  unexplained execution error. Required skipped tests remain unverified. [7]
- Reject missing, incomplete, or stale reports. For live runs, require equivalent
  completed Test Runner evidence. Inspect Test Runner/logs if a response is opaque.
  Report proven test failures as `failed`; unverified required checks as `degraded`
  with the exact reason.
- On failure, inspect the cause, fix it, and rerun the relevant tests. Reuse valid
  results for unchanged code/assets/settings; preserve earlier failure evidence.
  Execute the final gate from the testing policy once on the final state.
- In UVCS, use explicit filters; Git-based `--affected` is not the default.
  Reuse import caches. Collect coverage or build Players only when the testing
  policy requires it.
- Report: `scope | passed/failed/degraded | passed/failed/skipped/inconclusive
  counts | duration | result/log paths | remaining checks`.

## References

[1]: https://docs.unity.com/en-us/unity-cli/reference
[2]: https://github.com/Unity-Technologies/skills/blob/main/skills/unity-pipeline/SKILL.md
[3]: https://github.com/Unity-Technologies/unity-agent-plugin/blob/main/skills/unity-cli/references/integration-advanced.md
[4]: https://github.com/Unity-Technologies/skills/blob/main/skills/unity-cli/references/build-run-test.md
[5]: https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html
[6]: https://docs.unity3d.com/6000.0/Documentation/Manual/EditorCommandLineArguments.html
[7]: https://docs.nunit.org/articles/nunit/technical-notes/usage/Test-Result-XML-Format.html

