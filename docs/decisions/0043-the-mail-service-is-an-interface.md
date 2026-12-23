# 0043. The mail service is an interface the app implements

Status: Accepted

## Context

One app sends through Azure, another through its own SMTP server. The package must not bring either's SDK.

## Decision

`IEmailTransport` has one method that hands over one letter. The app writes the class: about thirty lines, with examples in
[docs/email.md](../email.md). What it returns decides what happens next:

| The transport | Means | What follows |
|---|---|---|
| returns the service's id | taken | `Sent` |
| returns a `Failure` | refused for good: no such mailbox | `Failed`, no retries |
| throws | did not work this time | the next attempt, by the schedule |

The app does not start without a transport: a mail system that silently sends nothing is the worst kind.

## Rejected

- **Lynxford.Email.Azure, Lynxford.Email.Smtp.** A package to version for one short class. *Wins when* a third app copies the same one.
- **SMTP inside the package.** Every service speaks it, but it brings MailKit to everyone, and the services' own APIs answer better.

## Consequences

- The first set-up takes one class more.
