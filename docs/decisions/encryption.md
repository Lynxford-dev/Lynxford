# Encrypted columns: AES-GCM in a value converter, keys by version, a guard on queries

Personal data must stay unreadable in a leaked database or backup.

## Decision

- **`property.Encrypted()`** stores `"e1:" + base64(key version | nonce | ciphertext | tag)`, AES-256-GCM. `string`, `bool`, `long`, `DateOnly`.
- **Each value is sealed under a label**, by default the path to the property, so a value copied into another column does not open. After
  a rename give the old path; pin the labels with a test over the model.
- **Keys by version**: the highest encrypts, the older ones still open. A **separate key for lookup hashes**, so a new encryption key changes no
  hash. `LookupHash(domain, value)` finds a value and keeps it unique; the domain may not contain `|`.
- **`FieldEncryption.Configure(keys)` once at startup**, a static: a converter is built with the model and cannot reach DI.
- **A guard reads every query and fails closed.** The same value is stored differently each time, so `Where(c => c.Code == code)` would silently
  find nothing. An encrypted column may be read as it is, checked for `null`, or set by `ExecuteUpdate`; anything else throws.
- **A value without the prefix throws**, or somebody with access to the database could plant plain text.
- It lives in Lynxford.Data: it needs nothing more, and a forgotten guard would be silent.

## Rejected

- **SQL Server Always Encrypted.** Ties the app to one database and its drivers. *Wins when* the database administrators must not see the data.
- **Deterministic encryption.** Shows which rows are equal in every column; a lookup hash does so only where it is needed.
- **Encrypting only inside `SaveChanges`.** An override in each context, and `ExecuteUpdate` refused for nothing.
- **Reading old plain text as it is.** *Wins when* the rows cannot be encrypted in the same release.
- **Encrypting old rows at startup.** It belongs in the migration.

## Worth knowing

- Lists sort by an encrypted column in memory, after the page is read.
- A lost key loses its data: keep a copy outside the database.
- The label binds a value to its column, not its row: whoever can write to the database can copy it to another row.
- A key is good for about 2³² values (NIST SP 800-38D); add a version long before.

Sources: [authenticated encryption](https://learn.microsoft.com/dotnet/standard/security/cross-platform-cryptography#authenticated-encryption),
[value conversions](https://learn.microsoft.com/ef/core/modeling/value-conversions).
