# 0019. The libraries are named Lynxford

Status: Accepted

## Context

The working name Roux was never meant to reach nuget.org: a short common word is taken or crowded everywhere a
package needs it. Before the first publish the name has to be one that can be owned whole — the package IDs, an ID
prefix reservation, a domain and a GitHub organization.

## Decision

- The libraries are **Lynxford**: packages `Lynxford.Core`, `Lynxford.Data`, `Lynxford.Operations`, `Lynxford.Rules`,
  `Lynxford.Conventions`; namespaces follow them.
- Names that carried the old one follow it: `UseLynxford`, `ApplyLynxfordConventions`, `LynxfordConventions`, the
  failure codes `Lynxford.Concurrency` / `Lynxford.Duplicate`, the telemetry source `Lynxford.Operations`.
- Earlier decision records were updated for the name only; what they decided is unchanged.

## Rejected

- **Vesper.** Short and pleasant, but `Vesper.Cli` already exists on NuGet, so the `Vesper.*` prefix cannot be reserved,
  and the GitHub name and the domains are taken. *Wins when* nothing else under that word is published.
- **Team Narcos.** Reads as a joke or a cartel, which a company's dependency review will question; the word belongs
  to a Netflix brand. *Wins* as a personal handle, never as a library name.
- **Keeping Roux.** Crowded search, no free prefix. *Wins when* the libraries stay private.

## Consequences

- An app on 0.x renames `using Roux…`, `UseRoux`, `ApplyRouxConventions`, `RouxConventions` and any check of the
  failure codes or the telemetry source by name. Encrypted data is unaffected: no key or ciphertext depends on the name.
- The `Lynxford.*` prefix is requested from nuget.org together with the first published package.

## Sources

- https://learn.microsoft.com/nuget/nuget-org/id-prefix-reservation
