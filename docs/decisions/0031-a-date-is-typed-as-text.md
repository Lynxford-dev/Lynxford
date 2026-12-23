# 0031. A date is typed as text and picked from our own calendar

Status: Accepted

## Context

`LynxDateField` was the browser's `<input type="date">`. Users complained: the year fills in from the right (0002, 0020, 0202),
a date cannot be pasted, the calendar looks different in every browser and in none of them like the app. An app cannot close
weekends in it, and it speaks the language of the browser, not of the page.

## Decision

- **The input is a text**, in the order and with the separator of the page's language (`CultureInfo.CurrentCulture`).
- **The separators put themselves**: `26022026` becomes `26.02.2026`, a `4` for the day becomes `04`. It is done in the browser,
  and only at the end of the text: a correction in the middle is left alone.
- **The server reads whatever was typed** (`DateText`): `26.2.26`, `26 02 2026`, `2026-02-26` pasted from a table. The mask is a
  convenience; nothing depends on it. What is not a date stays on the screen with an error.
- **`LynxCalendar` is a component of its own.** The field opens it, and a page can show it as it is. The arrows move by a day
  and a week, PageUp and PageDown by a month, a click on the title shows the year.
- **`Min`, `Max` and `Off`** close days, in the calendar and for the typed text alike. `Off` is a function, so weekends
  (`LynxCalendar.Weekend`) and an app's own holidays are the same thing.
- **A time stays the browser's own**: nobody complained, and there is nothing to choose from.

## Rejected

- **`<input type="date">`.** It costs nothing and opens the phone's own wheel. *Wins when* the field is used mostly on phones.
- **A strict mask with fixed places** (`__.__.____`). It fights with corrections and pasting. *Wins when* the text has one form
  and no meaning of its own: a card number.
- **A calendar library.** A dependency with its own styles to fight. *Wins when* ranges and several months at once are needed.

## Consequences

- The app sets the culture (`UseRequestLocalization`), or the date comes in the server's.
- `Off` is only a help in the page. A rule that matters is in the operation's validator too.
- A two-digit year is read as .NET does it: 26 is 2026, 60 is 1960.
- The week is the culture's: Monday first in Ukrainian, Sunday first in American English.

## Sources

- https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/examples/datepicker-dialog/
- https://learn.microsoft.com/aspnet/core/blazor/globalization-localization
