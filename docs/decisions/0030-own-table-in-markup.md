# 0030. A table asks an operation for the rows in sight

Status: Accepted

## Context

Lists of thousands of rows need a search, filters, an order, ticked rows, buttons in a row and a total. Pages did it with a
table of their own, a query object of their own and a reload call after every change of a filter.

## Decision

- **Columns are markup** (`LynxColumn`), so a cell can hold anything and a column can stand inside an `@if`.
- **The question is an operation**: `Operation="q => new FindOrders(search, statuses, q.Sort, q.Descending, q.Skip, q.Take)"`. When
  the operation built now is not equal to the last one, the table asks again. Filters are the page's own fields.
- **The answer is `PagedList<T>`**, in `Lynxford.Core`, because the handler that makes it knows nothing of Blazor.
- **Scrolling, not pages**: the framework's `Virtualize` draws and asks only for the rows in sight. Rows in memory are all
  drawn up to 200, and virtualized from there on.
- **Ticked rows are compared by `Key`**, not by reference: a reload brings new objects. "Select all" sends the same operation
  for all the rows.
- **`LynxBoard` uses the browser's own dragging.** A dropped card stands in its new column while the page saves.

## Rejected

- **`QuickGrid` from Microsoft.** It has the same idea of columns. It has no ticked rows, no place for a failure, and its own
  way to ask for data. *Wins when* a list only has to be shown and sorted.
- **Column definitions in C#.** *Wins when* the user chooses and orders the columns himself.
- **Pages with numbers as the only way.** *Wins when* the user must come back to the same place: `LynxPager` with `LynxLoad`.

## Consequences

- All rows of a long table have one height; text does not wrap in them. An app that changes the height sets `RowHeight`.
- `Sort` is a name the handler has to know: it maps names to columns itself, so nobody sorts by a column that has no index.
- The handler limits `Take` if "select all" on a huge list would be too much.
- A finger and the keyboard cannot drag a card: the same move has to be in the card's menu or dialog.
- With callbacks, name the row type (`T="Order"`): the compiler cannot work it out from a method.

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/components/virtualization
- https://learn.microsoft.com/aspnet/core/blazor/components/quickgrid
