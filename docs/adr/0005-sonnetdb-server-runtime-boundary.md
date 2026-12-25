# ADR 0005：SonnetDB Server 运行边界

## 状态

Accepted for the GitCandy integration boundary. The index-store cutover remains in progress.

## Decision

GitCandy must connect to an independently running SonnetDB Server. GitCandy and Couplet must not start `SonnetDB.Core` as an embedded database for the production topology. Couplet remains an independently maintained repository and is connected through a remote SonnetDB connection string.

The connection contract is `Data Source=sonnetdb+http://host:port/database;Token=<secret>` or the HTTPS equivalent. Tokens are read from deployment secrets or environment variables and never printed by diagnostics.

Couplet now exposes a bounded `sonnetdb-server-probe` CLI command. It verifies the Server readiness endpoint without opening a local database directory or returning repository data.

## Current gap

`SonnetDbIndexGenerationStore` still contains the existing embedded C1 implementation and uses `Tsdb.Open`. The next Couplet slice must replace that store with the typed remote Document, FullText and KV client while preserving generation, cursor, recovery and atomic publish contracts. Until that cutover and its evidence are complete, GitCandy must not claim Couplet indexing is server-backed.

## Consequences

- SonnetDB Server lifecycle, backup, authentication and readiness are deployment concerns.
- Couplet source code stays in the Couplet repository.
- A local database path is not a valid Couplet production connection.
- The probe is an integration contract and does not make the embedded C1 store production-ready.
