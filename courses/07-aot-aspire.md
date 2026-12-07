# Session 7 — Native AOT, GitHub Actions, and SignalR

**Duration:** 180 minutes

## Learning outcomes

Students should be able to:

- Explain JIT versus Native AOT, trimming, source generation, and deployment trade-offs.
- Publish and exercise the same API in JIT and AOT modes, interpreting measurements cautiously.
- Explain CI events, jobs, runners, and steps in GitHub Actions.
- Read a workflow that restores, builds, tests, and publishes a .NET project.
- Explain how a SignalR hub sends updates to connected clients.

## Session outline

| Time | Activity |
|---:|---|
| 30 min | AOT concepts and trade-offs |
| 25 min | Instructor demonstration: publish and benchmark a small API |
| 10 min | Break |
| 30 min | GitHub Actions concepts |
| 25 min | Instructor demonstration: .NET CI workflow |
| 30 min | SignalR concepts and use cases |
| 20 min | Instructor demonstration: live notifications in two tabs |
| 10 min | Questions and wrap-up |
| **180 min** | **Total** |

## Teaching notes

### AOT — 30 min

Use the [AOT slide deck](./session-07-aot/aot.pptx) to compare the
normal IL/JIT path with native compilation at publish time. Discuss trimming,
reflection, source-generated JSON, platform-specific outputs, native toolchain
prerequisites and library compatibility. AOT can improve startup but is not a
universal throughput or size improvement.

### Publish and benchmark demonstration — 25 min

Use the [benchmark exercise](./session-07-aot/README.md): inspect the fixed
JSON endpoint, publish self-contained JIT and Native AOT versions for the same
runtime, and run Bombardier against each. Record startup-to-first-response
times, request rate, latency, HTTP status distribution and errors. Repeat and
discuss variation and limitations: process startup measurements include polling
and HTTP overhead, OS caches may be warm, and this small HTTP workload does not
prove that a real application will behave similarly.

Each script publishes and launches its own mode; run Bombardier manually in a
second terminal. If the native compiler is unavailable, demonstrate the JIT
path and discuss the AOT publish failure; do not present a JIT run as AOT.

### GitHub Actions — 30 min

- Explain triggers (`push`, `pull_request`, and manual dispatch), runners, jobs,
  steps, actions, and exit codes.
- Explain restore, build, test, publish, and artifacts. CI verifies code; it
  is not itself deployment.
- Explain least-privilege permissions and never committing credentials. Use
  GitHub secrets only when a job actually needs them.

### GitHub Actions demonstration — 25 min

- Walk through the [runnable demo workflow](../.github/workflows/session-07-ci.yml):
  checkout, SDK setup, restore, Release build, unit tests, JIT/AOT publish,
  and uploaded artifacts. The tests cover Festival Planner, not the AOT API.
- Inspect a run and its logs. Explain a failing test and how to diagnose it.
  The existing Festival Planner suite currently has a known failing test, so
  do not promise a green run without checking it first.
- Show the [project template](./session-07-aot/dotnet-ci.yml) as an example
  students can adapt independently, not as an in-class exercise.

### SignalR — 30 min

- Contrast HTTP request/response with server-to-client updates over a live
  connection. Give examples: notifications, dashboards, collaborative views.
- Explain hubs, client connections, invoking a hub method and broadcasting
  events. Describe WebSockets and transport fallback at a high level.
- Cover reconnection, authorization, lost messages and persistence as separate
  concerns; do not imply a hub automatically provides durable delivery.
- SignalR is optional for the pair project.

### SignalR demonstration — 20 min

Use the [prepared notification demo](./session-07-signalr/README.md). Open two
tabs, send messages in both directions and inspect the hub and browser client.
Stop the server to illustrate disconnection and explain reconnect limitations.
The demonstration is instructor-led; no student exercise is scheduled.

### Questions and wrap-up — 10 min

Compare when to use AOT, CI and SignalR, and answer questions about their
trade-offs and the project requirements.

## Preparation and follow-up

- Check the [.NET SDK, native compiler and Bombardier prerequisites](./session-07-aot/README.md)
  on the instructor machine before class.
- Prepare an accessible sample GitHub repository and a test that can fail safely.
- Verify the SignalR demo and access to its JavaScript CDN before class.
- Aspire was introduced in the [workshop](../tp-aspire/README.md); reuse it rather
  than repeating its introduction.
- Project implementation and presentation preparation remain independent work.
