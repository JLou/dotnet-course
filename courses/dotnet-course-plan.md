# University .NET Course Plan

## Course overview

- **Audience:** Final-year university computer science students who already know how to program
- **Format:** 8 sessions, 3 hours (180 minutes) per session; 24 contact hours total
- **Pair project:** Students develop a project in pairs throughout the trimester and present it in Session 8.
- **Assessments:** Two individual, one-hour coding tests. Each test is included in its session's 180 minutes.
- **LINQ dojo:** The instructor has an existing dojo in which students rewrite `Select` and `Where` to discover the `yield` keyword. This is the central LINQ activity in Session 3.

## Session schedule

### Session 1 — .NET introduction and setup

**Learning goals:** Understand the history and ecosystem of .NET, set up the development environment, and become comfortable with the .NET CLI and project/build workflow. The Hello World exercise is a quick environment check, not an introduction to programming.

| Time | Activity |
|---:|---|
| 15 min | Course overview and learning goals |
| 20 min | History of .NET and overview of the ecosystem |
| 35 min | Install the .NET SDK and editor; verify the installation |
| 10 min | Break |
| 20 min | Create, run, and briefly inspect a Hello World application |
| 35 min | Explore the CLI, project/solution structure, project references, and build/run/test commands |
| 30 min | Inspect compiler diagnostics, debugging workflow, and package/project configuration |
| 15 min | Introduce the pair project and discuss possible topics |
| **180 min** | **Total** |

### Session 2 — Hands-on testing with TUnit, collections, and LINQ

**Learning goals:** Create a test project from scratch, write basic and parameterized tests with TUnit, run them from the CLI, then review .NET collections and practise the standard LINQ operators on a kata. Most of the session is spent writing code.

| Time | Activity |
|---:|---|
| 10 min | Testing in .NET: test projects, runners, and TUnit |
| 30 min | Guided demo: run the app, create the test project, add the reference, run and filter tests, write basic and parameterized tests |
| 45 min | Hands-on: students write their own tests for the provided Festival Planner library |
| 5 min | Testing debrief |
| 10 min | Break |
| 15 min | Collections in .NET: arrays, `List<T>`, `Dictionary`, `HashSet`, and the sequence interfaces |
| 10 min | LINQ operator tour and first look at deferred execution |
| 40 min | LINQ kata: implement the kata methods until the provided test suite is green |
| 10 min | Kata debrief and bridge to Session 3 |
| 5 min | Pair project: form pairs and assign the scope statement |
| **180 min** | **Total** |

Workshop material: [`testing/`](../testing) — the Festival Planner, a runnable console demo plus a
library with no tests — and the
[LINQ katas](https://programmingheadache.com/2024/08/04/unlocking-linq-basic-katas-for-c-programmers/).
Test doubles and test seams are deferred to Session 4, where dependency injection makes them natural.

### Session 3 — LINQ, iterators, and coding test 1

**Learning goals:** Discover how sequence operators work by implementing `Select` and `Where`, and connect iterator behavior to `yield` and standard LINQ.

| Time | Activity |
|---:|---|
| 15 min | Introduce `IEnumerable<T>` and sequence transformations |
| 55 min | Existing dojo: rewrite `Select` and `Where`, using `yield` to discover iterator behavior |
| 10 min | Break |
| 25 min | Discuss dojo results, deferred execution, chaining, and the standard LINQ operators |
| 60 min | **Coding Test 1:** Write LINQ transformations over a provided dataset and unit tests for key behavior |
| 15 min | Debrief and review |
| **180 min** | **Total** |

### Session 4 — IoC, dependency injection, and workers

**Learning goals:** Understand inversion of control and dependency injection, configure service lifetimes, and implement background work.

| Time | Activity |
|---:|---|
| 30 min | IoC and dependency-injection concepts |
| 35 min | Service registration and lifetimes |
| 10 min | Break |
| 40 min | Workers and `BackgroundService` |
| 45 min | Build a worker that processes queued or periodic work |
| 20 min | Pair-project design checkpoint |
| **180 min** | **Total** |

### Session 5 — ASP.NET Core

**Learning goals:** Understand HTTP API fundamentals and build an ASP.NET Core API using dependency injection and validation.

| Time | Activity |
|---:|---|
| 25 min | HTTP and API fundamentals |
| 35 min | ASP.NET Core application structure and endpoint styles |
| 10 min | Break |
| 50 min | Build a small API |
| 35 min | Add validation, dependency injection, and endpoint tests |
| 25 min | Pair-project checkpoint: demonstrate an API slice |
| **180 min** | **Total** |

### Session 6 — EF Core and coding test 2

**Learning goals:** Model relational data, use EF Core for data access, and implement a small data-backed API feature.

| Time | Activity |
|---:|---|
| 25 min | Relational data and ORM concepts |
| 35 min | Entities, `DbContext`, and migrations |
| 10 min | Break |
| 35 min | CRUD operations and LINQ queries with EF Core |
| 60 min | **Coding Test 2:** Implement a small data-backed API feature in a prepared project and verify its behavior with tests |
| 15 min | Debrief and review |
| **180 min** | **Total** |

### Session 7 — AOT, GitHub Actions, and SignalR

**Learning goals:** Understand AOT trade-offs, read a GitHub Actions workflow, and explain SignalR through instructor-led demonstrations. Aspire is introduced in the existing workshop.

| Time | Activity |
|---:|---|
| 30 min | AOT: concepts and trade-offs |
| 25 min | Instructor demonstration: publish and benchmark a small API |
| 10 min | Break |
| 30 min | GitHub Actions concepts |
| 25 min | Instructor demonstration: .NET CI workflow |
| 30 min | SignalR concepts and use cases |
| 20 min | Instructor demonstration: live notifications |
| 10 min | Questions and wrap-up |
| **180 min** | **Total** |

### Session 8 — Pair-project presentations

**Learning goals:** Demonstrate the project, explain design decisions, and reflect on the course topics applied.

| Time | Activity |
|---:|---|
| 10 min | Setup and presentation guidance |
| 10 min | Break |
| 150 min | Project showcase: 10 minutes per pair (8-minute presentation/demo and 2 minutes for questions), accommodating up to 15 pairs |
| 10 min | Course wrap-up and reflection |
| **180 min** | **Total** |

## Coding tests

1. **Session 3 — LINQ and unit testing (60 minutes):** Given a small dataset and starter project, write code to filter, sort, and summarize records using LINQ, then add unit tests for key behavior. The existing `Select`/`Where` dojo is a learning activity before the test, not a replacement for the test.
2. **Session 6 — ASP.NET Core and EF Core (60 minutes):** Given a prepared project with the model and configuration in place, implement a small data-backed API feature, such as listing and adding records, and verify behavior with tests. Starter code keeps the assessment focused on writing application code rather than setup.

## Pair-project milestones

- **Session 1:** Introduce the project and brainstorm topics.
- **Session 2:** Form pairs; the scope statement and initial requirements are prepared as homework.
- **Session 4:** Review the design and identify dependencies and background-work needs.
- **Session 5:** Demonstrate a working API slice.
- **Session 6:** Add persistent data access with EF Core.
- **Session 7:** Study AOT, GitHub Actions, and SignalR through instructor-led demonstrations; project work and presentation preparation continue independently.
- **Session 8:** Present the finished project.

Students can develop the project between class meetings during the trimester; that independent work is outside the 24 contact hours.

## Detailed instructor notes

- [Session 1 — .NET basics, history, and tooling](./01-basics.md)
- [Session 2 — Hands-on testing with TUnit, collections, and LINQ](./02-workflow-testing.md)
- [Session 3 — LINQ, iterators, and coding test 1](./03-linq-iterators.md)
- [Session 4 — Dependency injection, IoC, and workers](./04-di-workers.md)
- [Session 5 — ASP.NET Core APIs](./05-aspnet-core.md)
- [Session 6 — EF Core and coding test 2](./06-efcore-test2.md)
- [Session 7 — AOT, GitHub Actions, and SignalR](./07-aot-aspire.md)
- [Session 8 — Pair-project presentations](./08-project-presentations.md)
