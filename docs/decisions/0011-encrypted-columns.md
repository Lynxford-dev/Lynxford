# 0011. Encrypted columns: AES-GCM in a value converter, keys by version, a guard on queries

Status: Accepted

## Context

An app on Lynxford keeps personal data (names, tax codes, phones) that must stay unreadable in a leaked database or backup.
An app built before Lynxford already did this in its own code, and cannot move to Lynxford until Lynxford does the same.
What it taught us:

- An encrypted value has a fresh nonce every time, so `Where(c => c.Code == code)` silently matches nothing. That app
  made every encryption outside `SaveChanges` throw — which needed an override of `SaveChanges` in each context and also
  blocked `ExecuteUpdate`, which encrypts correctly.
- Finding or keeping unique an encrypted value needs a keyed hash in a plain column. That app derived that key from the
  newest encryption key, so adding a key changed every hash and meant re-saving every row.

## Decision

- **`property.Encrypted()`** in the entity's configuration stores the column as
  `"e1:" + base64(key version | nonce | ciphertext | tag)`: AES-256-GCM through an EF value converter, the label as
  associated data, so a value copied into another column does not open. `string`, `bool`, `long`, `DateOnly`. The
  format is that app's, byte for byte, so its rows open unchanged.
- **The label is the path to the property** (`Client.Name`, `Client.Director.Name` in an owned type) unless one
  is given. After a rename the old path must be given, or the stored values stop opening, loudly. Pin the labels with a
  test over the model (`FieldEncryption.Annotation`), so a rename fails there and not in production.
- **`FieldKeys`**: 32-byte keys by version — the highest encrypts, the older ones still decrypt — and a **separate
  lookup key** for `LookupHash(domain, value)`, so adding an encryption key changes no hash.
- **`FieldEncryption.Configure(keys)`** once at startup: a static, because a value converter is built with the model
  and cannot reach DI. Where the keys come from (Key Vault, configuration) is the app's business.
- **A query guard**, added by `UseLynxford`, reads every query before EF compiles it and **fails closed**: an encrypted
  column may only be read as it is in a `Select` (alone or as a member of a new object), checked for `null`, or set
  with `ExecuteUpdate`. Anywhere else — compared, sorted, grouped, passed to a function, filtered after a projection
  (`Select(p => p.Name).Where(…)`, `new { p.Name }.Name`), through `EF.Property` or a shadow property — it throws. The check runs once per query shape — EF caches the compiled query.
- **A value without the `e1:` prefix does not open**: it throws instead of being returned as plain text.
- **It lives in Lynxford.Data** (folder `Encryption/`): by [0010](0010-packages-split-by-dependency.md) a package is split
  by what it makes you depend on, and this needs nothing Lynxford.Data does not; and `UseLynxford` must add the guard.

## Rejected

- **SQL Server Always Encrypted.** Ties the app to SQL Server and its drivers, the column master key is RSA (no
  post-quantum path), and EF migrations and SQLite tests stop working. *Wins when* the database administrators must not
  see the data even with access to the app's server.
- **Deterministic encryption** (same text → same cipher) so `Where` works. Every encrypted column would leak which rows
  are equal; a lookup hash leaks that only for the columns that need it, and says so in the schema.
- **A write-only flag** (encrypt only inside `SaveChanges`). See Context: one override per context, and a working
  `ExecuteUpdate` refused.
- **Reading a value without the prefix as plain text,** as that app did for rows from before encryption. It hides a missing
  migration step and lets anyone with write access to the database plant a value the app shows as genuine. *Wins when*
  encryption is added to a column that already has rows and they cannot be encrypted in the same deployment.
- **A separate Lynxford.Data.Encryption package.** Same dependencies as Lynxford.Data, and the guard would need a second setup
  call that is easy to forget — a forgotten guard means queries that silently match nothing. *Wins when* encryption
  brings a dependency of its own (a Key Vault client, say).
- **Rewriting existing plaintext at startup** as that app did. Raw SQL for one provider and reflection
  over the model, for a one-time job. It belongs in the migration that adds the encryption.

## Consequences

- Lists sort by an encrypted column in memory, after the page is read; search by one goes through its lookup hash.
- Losing every copy of a key loses the data it encrypted: the keys need a backup outside the database.
- The label binds a value to its column, not its row: someone who can write to the database can copy one row's value
  into another row of the same column, and it opens.
- A random 96-bit nonce allows about 2³² values per key (NIST SP 800-38D) — far beyond an app of this size; add a new
  key version long before.
- The guard looks at the shape of the query: a projection that calls a method on an encrypted member (`p.Phone ?? ""`,
  `p.Name.Length`) is refused even if EF would have run it in memory — read the column, then do the rest in C#.
- An app moving from its own encryption in the same format keeps its rows; its lookup hashes match only if it passes
  its old hash key as the lookup key and hashed with the same domain.

## Sources

- https://learn.microsoft.com/dotnet/standard/security/cross-platform-cryptography#authenticated-encryption
- https://learn.microsoft.com/ef/core/modeling/value-conversions
- https://learn.microsoft.com/ef/core/logging-events-diagnostics/interceptors#query-expression-interception
- https://learn.microsoft.com/sql/relational-databases/security/encryption/always-encrypted-database-engine
- NIST SP 800-38D, section 8.3 (GCM invocations per key)
