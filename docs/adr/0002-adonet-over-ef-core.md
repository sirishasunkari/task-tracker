# ADR 0002: ADO.NET with parameterized SQL instead of EF Core

- Status: Accepted
- Date: 2026-11-30

## Context
The app has one table and five queries. The lab also aims to learn SQL itself: `OUTPUT INSERTED`, `COALESCE` partial updates and parameters.

## Options considered
| Option | How it works | Pros | Cons |
|---|---|---|---|
| A. EF Core | `DbContext`, LINQ, migrations | Less SQL; migrations built in | Hides the SQL being learned; heavier for one table |
| B. Dapper | Raw SQL, auto-mapping | Little code; still real SQL | One more package to restore offline |
| C. ADO.NET (`Microsoft.Data.SqlClient`) | Raw SQL, manual mapping | Full control; one package; shows exactly what runs | More mapping code; schema changes by hand |

## Decision
Option C. Every query is parameterized, writes return the row with `OUTPUT INSERTED.*` in one round trip, and PATCH uses `COALESCE(@param, Column)`.

## Consequences
- Easier: seeing and tuning the exact SQL; no SQL injection; fewer packages.
- Harder: manual mapping; no migrations, so the schema script is kept in the README.
- Revisit when: the schema grows beyond a few tables or needs versioned migrations; then move to EF Core or Dapper with a migration tool.
