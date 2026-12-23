# 0041. A letter is saved first, then sent; the journal is that table

Status: Accepted

## Context

A letter sent inside a request is lost when the mail service is down, or goes out about data whose save then failed. And the
question support hears most, "did they get the letter?", has no answer.

## Decision

- **A letter is a row** (`email.Emails`). `SendWithSaveAsync` adds it to the caller's context: the data and its letter
  are committed together or not at all.
- **It is drawn when it is queued**, not when it is sent. A mistake in the view reaches the caller, a new version of the app cannot
  break what is waiting, and the journal shows what really went out.
- **Every attempt is a row** with its time and error, written before the letter goes: an attempt whose end was lost counts too, so
  no letter goes out for ever. The journal is not a log beside the queue: it is the queue.
- **Our own retries** (1 min, 5 min, 15 min, 1 h, 3 h, 8 h), because the journal has to know when the next one is. The service said no
  for good → no retries. The letter has passed its `ValidFor` → not sent: a dead code only confuses.
- **One `UPDATE` takes a letter** for ten minutes, so two servers never send the same one. A letter whose job was lost is
  found by a job that runs every minute.
- **Subject and body are encrypted** (Data Protection): they hold sign-in codes and reset links, and a copy of the database
  must not open accounts. The address stays readable for the search.
- **Kept for 90 days** (`KeepFor`), then deleted: long enough for a complaint, not a personal-data store for ever.
- **Outside of production the app does not start** until it is told where its letters go (`RedirectAllTo`) or that real people may get
  them (`AllowRealAddresses`). A copy of the production database on a developer's machine is full of customers' addresses.
  The redirect is read when a letter is sent, so it holds for the letters that were already waiting in that copy.

## Rejected

- **Hangfire's own history as the journal.** It deletes finished jobs after a day, keeps arguments as plain text and cannot be
  searched by address.
- **Only the mail provider's log.** It never sees a letter that did not reach the provider, and every provider's is different.
- **"Exactly once".** Impossible: the service can take a letter and the answer can be lost. A letter is delivered at
  least once; `OutgoingEmail.Id` lets a service that can recognise a repeat do so.

## Consequences

- The Data Protection keys must be kept (a folder, a vault), and not in the same database: its copy would open the letters by itself. Lost keys leave the journal without the letters' texts.
- `Sent` means the mail service took it. `Delivered` and `Bounced` come only when the app passes the service's reports to
  `IEmailJournal.ReportAsync`.
