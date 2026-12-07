# Session 7: AOT benchmark and CI

## What this experiment measures

The same small Minimal API returns the same fixed JSON array in both modes.
Its source-generated JSON metadata makes serialization compatible with Native
AOT. The launch scripts create **self-contained Release** builds for the same
Windows runtime: one normally compiled to IL and JIT-compiled at runtime, the
other published with Native AOT. Neither mode includes a database or OpenAPI
package; this deliberately keeps the benchmark workload small and identical.

Each launch script starts one fresh process and prints its startup time.
It measures wall-clock time from
immediately before `Start-Process` until the first complete, successful HTTP
response from `/todos`; the response is then checked against the sample data.
It polls every 20 ms, so the value includes polling, process-launch and HTTP
overhead, not just application initialization. Server logs are saved alongside
the published artifacts.

Run Bombardier manually in a second terminal. Its native report shows throughput,
request rate, latency distribution, status counts and errors. The launch
script also prints published directory size, including all files such as
symbols if present.

Each startup uses a new process, but OS and disk caches may already be warm;
this is not a controlled cold-machine startup test. It does not measure memory
or represent a production workload. Results also depend on the machine, load
generator, concurrency, run order, runtime version, and workload. Use repeated
runs and compare their spread; don't claim AOT is universally faster or smaller.

## Prerequisites

- Windows, PowerShell, and the .NET 10 SDK.
- [Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites),
  including the C++ native build tools and Windows SDK for the target runtime.
  An AOT publish can take substantially longer than a regular publish.
- [Bombardier](https://github.com/codesenberg/bombardier), installed at
  `C:\dev\bin\bombardier.exe` in the commands below. Adjust the path if needed.

On Windows ARM64 pass `-Runtime win-arm64` to the launch scripts and install the
matching native toolchain. The default is `win-x64`. The scripts bind only to localhost; do not
run a load test against a system you do not own or have permission to test.

## Run

From a PowerShell terminal at the repository root, publish and start the JIT
version:

```powershell
.\courses\session-07-aot\run-jit.ps1
```

Wait for `Ready`, then open a **second** PowerShell terminal and run a two-second
warm-up followed by three identical ten-second measurements. You can also copy
these commands from [`bombardier-commands.txt`](./bombardier-commands.txt):

```powershell
& 'C:\dev\bin\bombardier.exe' -c 32 -d 2s -l http://127.0.0.1:5188/todos
& 'C:\dev\bin\bombardier.exe' -c 32 -d 10s -l http://127.0.0.1:5188/todos
& 'C:\dev\bin\bombardier.exe' -c 32 -d 10s -l http://127.0.0.1:5188/todos
& 'C:\dev\bin\bombardier.exe' -c 32 -d 10s -l http://127.0.0.1:5188/todos
```

Check the HTTP status counts and errors in each report; do not interpret a run
with failures as a valid throughput result. Record the results yourself:
Bombardier is not launched or saved automatically.

Stop the server with **Ctrl+C** in the first terminal. Publish and start the
AOT version in that terminal:

```powershell
.\courses\session-07-aot\run-aot.ps1
```

Once it is ready, run **the same four Bombardier commands** again in the
second terminal, then stop the server with Ctrl+C. Repeat each launch if you
want several startup measurements; each run republishes before starting the
clock. Published artifacts and server logs go into a new directory under
`AotBenchmark/bin/benchmark/` per run, so older files do not affect its size.
Use `-Port` if 5188 is occupied, and update the URL in the Bombardier commands
accordingly. A failed publish or startup stops the launch script.

For an individual request, see
[`AotBenchmark.http`](./AotBenchmark/AotBenchmark.http). Source, settings,
SDK, runtime identifier, endpoint and load parameters must be the same when
comparing modes. Instructors can use the JIT script when the native toolchain
is missing; clearly identify the missing AOT result.

## CI activity

### Runnable demonstration in this repository

The [Session 7 workflow](../../.github/workflows/session-07-ci.yml) is ready to
run once committed and pushed. In GitHub, open **Actions**, select
**Session 7 - .NET CI**, then **Run workflow**. It also runs on pushes and pull
requests that change the API, the testing material, or the workflow.

Walk through its steps:

1. Checkout the repository and install the .NET 10 SDK.
2. Restore and build in Release.
3. Run the existing Festival Planner tests with `dotnet test`.
4. Publish self-contained JIT and AOT applications in two matrix jobs.
5. Upload the published binaries as downloadable artifacts.

The runner is Ubuntu 24.04, with native build tools available for AOT. The
artifacts target **linux-x64**, not Windows: do not run them with the Windows
launch scripts. Publishing AOT in CI does not require installing the Windows
C++ linker locally.

The AOT API has no unit-test project. For this teaching demo, the test step
reuses the Festival Planner TUnit tests from Session 2; it does not test the
AOT API. Its working directory is `testing`, where `global.json` selects
Microsoft.Testing.Platform. To demonstrate a red run, deliberately change an
assertion in a test on a demonstration branch and push. Restore the assertion
and push again to demonstrate a green run. For the pair project, point the
test step at its own test project. Bombardier remains a manual local exercise;
shared CI runners are not a reliable performance baseline.

Local validation currently reports 61 passing tests and one failing test:
`CanWatchBoth_DependsOnTheWalkingTime(15, True)`. This existing failure will
make the CI test step red until resolved; the workflow does not hide it.

### Adapt CI for the pair project

Copy [`dotnet-ci.yml`](./dotnet-ci.yml) into the pair project's
`.github/workflows/` directory. Replace `MySolution.sln` in all three commands
with the actual solution or project path and set the SDK to one the project
supports. Push a branch, open a pull request, and inspect the Actions run.
Check the test output actually reports executed tests; a solution with no test
projects can otherwise produce a misleading green result. Start with tests
that don't require live external services, or configure those services
explicitly. Never commit credentials.

## Teaching prompts

1. What does AOT change about when native machine code is generated?
2. Why does this API register a `JsonSerializerContext`?
3. Which measurements vary across runs, and what are possible confounders?
4. What would change in the workflow if the solution needs a database to test?
