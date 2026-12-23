# Backlog

Needs seen in real projects, not built yet. Each entry says where the need came from, so the design starts from a real case.

## A dialog that recovers from a conflict

**First real need: dialogs that each edit one block of a page** (2026-12-22).

- Today a `Conflict` is shown as text plus «close the window and open it again»; the user reopens it by hand.
- Wanted: the dialog itself reloads the fresh record on `Conflict` and says someone else changed it, keeping what the
  user typed visible, so they decide. Never reload silently: that throws away their input.
- One place (the dialog shell or the action button in the planned `Lynxford.Blazor`), not an `.OnConflict(...)` after
  every `Send`.
- Meaningful once the entity is `IVersioned` and the update calls `ExpectVersion`; without a row version the last save
  wins and no conflict is raised.
