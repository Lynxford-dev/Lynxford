# A table, a board and a scheduler ask an operation for what they show

## Decision

- **The question is an operation**: `Operation="q => new FindOrders(search, q.Sort, q.Descending, q.Skip, q.Take)"`. When the one built now differs from the last, the table
  asks again. Filters are the page's own fields. The answer is a `PagedList<T>`, in Lynxford.Core.
- **Columns are markup**, so a cell holds anything and a column can stand in an `@if`.
- **Pages of 50**; `Virtual` makes one long list that draws only the rows in sight.
- **Ticked rows are compared by `Key`**: a reload brings new objects. "Select all" sends the same operation for all the rows.
- **`Sort` is a name the handler maps to a column**, so nobody sorts by one without an index.
- **Dragging is the browser's own**, on the board and in the scheduler. A dropped card stands in its new place while the page saves.
- **The scheduler is an HTML table**: tasks of one hour stand one under the other and the row grows, so each keeps the width of its day. The one we
  bought squeezed them side by side and could not leave the weekend out.
- **What is hidden is told**: the switch of the weekend says how many tasks it hides, and a task out of hours adds its hour.

## Rejected

- **`QuickGrid`.** No ticked rows and no place for a failure. *Wins when* a list is only shown and sorted.
- **Columns in C#.** *Wins when* the user chooses and orders them.
- **`Virtual` in every table.** One height for all rows, the browser's search finds only what is drawn. *Wins when* the user scrolls through thousands.
- **A task as high as it is long.** *Wins when* the length matters: meetings, bookings.
- **A ready scheduler.** *Wins when* repeating events, time zones or resources are needed.

## Worth knowing

- A finger and the keyboard cannot drag: the same move has to be in a menu or a dialog.
- The handler limits `Take` when "select all" on a huge list would be too much.
- With callbacks, name the row type (`T="Order"`).
- A task has a day and maybe an hour: no length, no repeating.

Sources: [virtualization](https://learn.microsoft.com/aspnet/core/blazor/components/virtualization),
[QuickGrid](https://learn.microsoft.com/aspnet/core/blazor/components/quickgrid).
