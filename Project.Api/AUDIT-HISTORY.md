# Audit history with EF Core

Implement `IAuditing` on a mapped source entity to opt in. EF derives the `{EntityName}_History` table from the mapped source columns. The source must have a single-column primary key assigned before saving. The current entities use PostgreSQL HiLo.

The context captures current tracked values on insert and update and original tracked values on delete. Load the full entity before updating or deleting it so the snapshot has all source fields. Source and history writes share the EF save transaction. On failure, the context detaches the snapshots staged by that attempt so the pending source changes can be retried.

History stores the source `Id`, an identity-generated `HistoryId` primary key, and a UTC `HistoryCreationDate` shared by snapshots from the same save. History endpoints return parent entities ordered by `HistoryId`.

Tracked batches passed through `SaveChanges` or `SaveChangesAsync` produce one snapshot per changed entity. Direct SQL, PostgreSQL `COPY`, and set-based `ExecuteUpdate` and `ExecuteDelete` bypass the audit hook.

To add an audited entity, implement the marker, register the source in EF Core, and scaffold and review a migration. Verify that it adds the history table and its lookup index.

If a caller saves with `acceptAllChangesOnSuccess: false`, it must complete its transaction and change-acceptance lifecycle before saving again.

The API reads `Database:Provider` (default `PostgreSql`) and `ConnectionStrings:ProcessDatabase`. The current initial migration is in `Project.Persistence.PostgreSql`. Check the model with `dotnet ef migrations has-pending-model-changes --project Project.Persistence.PostgreSql --startup-project Project.Api`.

To add a provider, implement `IDatabaseProvider`, register it in the API, and create its own migrations. Ensure audited source IDs are final before saving and history IDs are generated on insert. The audit library can also be used by a separate context derived from `AuditedDbContext`. Configure its source model first, then call `ConfigureAuditHistory`.

Run the relational tests with `dotnet test Example.Projects.slnx`. Set `EXAMPLE_TEST_POSTGRES` to run the PostgreSQL test against a server that permits creating and dropping a disposable test database.
