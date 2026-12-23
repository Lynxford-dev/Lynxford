# 0033. A scheduler of our own, drawn as a table

Status: Accepted

## Context

An app shows its tasks by month, week and day, and moves them with the mouse. The bought-in scheduler could not leave
the weekend out, so a fifth of the width went to days nobody works on, and tasks at one hour were squeezed side by side
until no text was left. Its look was changed by overriding the styles of its inner parts.

## Decision

- **An HTML table of equal columns.** A cell is a day, or an hour of it. Tasks in a cell stand one under the other and the row
  grows, so every task keeps the whole width of its day.
- **The weekend can be left out**, by the page or by the user. The switch says how many tasks are hidden: a deadline on a
  Saturday must not be lost silently. For the same reason a task out of the usual hours adds its hour.
- **It asks an operation for the days in sight**, as a table asks for its rows ([0030](0030-own-table-in-markup.md)), through `LynxLoad`.
- **A task has a day and maybe an hour**, nothing more.
- **The browser's own dragging**, as on the board: the task stands in its new place while the page saves.

## Rejected

- **A block as high as the task is long**, placed beside the ones it overlaps. *Wins when* tasks have a length that matters:
  meetings, bookings of a room.
- **A ready scheduler** (Radzen, a JavaScript one). *Wins when* repeating events, time zones or resources are needed.

## Consequences

- No duration, no event over several days, no repeating.
- A finger and the keyboard cannot drag: the day has to be a field in what a click opens.
- On a phone the days keep their width and the calendar scrolls sideways; the view by day fits.
