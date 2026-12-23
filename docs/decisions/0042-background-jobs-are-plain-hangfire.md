# 0042. Background jobs are plain Hangfire

Status: Accepted

## Context

Letters need work after the request has ended, and so will other things. Should Lynxford have a jobs package?

## Decision

- **No Lynxford.Jobs.** A wrapper would rename `Enqueue` and hide the documentation. Lynxford.Email uses `Hangfire.Core` directly; the app
  chooses the storage and the server.
- **What goes into a job**: work the user need not wait for and that must survive a restart (a letter, an import, a
  document), work on a timetable, work with a slow outside service.
- **What does not**: anything whose result the user waits for on the page, and anything that takes a few milliseconds.
- **How a job is written**:
  1. Its arguments are ids, never entities and never secrets: Hangfire stores them as readable text for days.
  2. It can run twice. Hangfire promises "at least once", so a job first checks whether the work is done.
  3. It is enqueued after the save, from a domain event handler ([0016](0016-domain-events-dispatched-on-save.md)); otherwise it
     may start before its data is there.
  4. Whatever must not be lost has a status in the app's own table, and a recurring job picks up the forgotten.
  5. An expected failure is written down; an exception is left to Hangfire's retry.

## Rejected

- **`BackgroundService` with a channel.** Everything in memory is lost at a restart. *Wins when* losing the work is fine.
- **Quartz.NET.** Stronger at calendars, but has no page to look at. *Wins when* timetables get complicated.
- **A Lynxford wrapper.** *Wins when* the same lines around jobs are written a third time (a system identity for jobs is the likely one).

## Consequences

- Lynxford.Email depends on Hangfire.
