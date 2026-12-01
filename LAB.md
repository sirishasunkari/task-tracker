# Lab: Task Tracker

| Field | Value |
|---|---|
| Ladder # | 01 |
| Main concept | REST API, layered design, relational data, CI/CD, cloud deploy |
| Main question | What does a small, well-layered API need to run safely in the cloud, and what is its latency under a fixed load? |
| Repo | https://github.com/sirishasunkari/task-tracker |
| Current phase | 3-test |
| Live URL | none yet |
| Azure | Personal Visual Studio Enterprise subscription (monthly credit) |

## Phases
| # | Phase | Status | Evidence |
|---|---|---|---|
| 1 | Design | Done (written after the build) | [docs/design.md](docs/design.md), ADRs 0001–0003 |
| 2 | Build | Done | Controllers → Service → Repository; build and format pass with 0 warnings |
| 3 | Test | In progress | 21 manual API checks pass; no automated test project yet |
| 4 | Review and push | Done for the current code | CI green on `0912bad`; `main` updated |
| 5 | Infra | Not started | |
| 6 | Deploy | Not started | |
| 7 | Observe and break | Not started | |
| 8 | Write-up | Not started | |
| 9 | Teardown | Not started | |

## Decisions
| Decision | ADR |
|---|---|
| Controllers with service and repository layers instead of Minimal API handlers | [0001](docs/adr/0001-layered-controllers.md) |
| ADO.NET with raw parameterized SQL instead of EF Core | [0002](docs/adr/0002-adonet-over-ef-core.md) |
| Result type for expected outcomes instead of exceptions | [0003](docs/adr/0003-result-type-over-exceptions.md) |

## Results
| Test | Before | After | Why it changed |
|---|---|---|---|

## Open items
- Phase 3: add an MSTest project with a fake `ITaskRepository`. Sirisha writes the tests for `TaskService.UpdateAsync` (the core piece).
- Phase 5: pick a region (Central India suggested) and approve the `azure-prepare` plan. The personal Azure login is done.
- UI has no delete button yet.
