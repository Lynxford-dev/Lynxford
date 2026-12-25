# The menu of a site is two components; what is in it is the app's

Each app wrote its own menu: the mark of the open page, folding to icons, numbers beside the items. Those parts were the same everywhere.

## Decision

- **`LynxNav` places the items, `LynxNavItem` is one link.** The items, who sees them, the logo and the user's corner are the app's markup.
- **The developer chooses the side**, `Left` or `Top`; the items do not change.
- **Folding is the browser's work.** A click sets an attribute on `<html>` and the stylesheet does the rest; the server is not asked, and a
  drawing of the menu cannot undo it.
- **It is remembered in the browser**, not in the user's settings: a small screen and a big one want different things.
- **`lynx-nav.js` in `<head>` folds it before the first paint.** Without it the menu is seen open for a moment.
- **An item is marked on the pages below its address too**; the start page only on itself, because every address begins with it.
- **A disabled item is a text, not a link**, with the reason under the pointer.
- **A folded item keeps its title** for a screen reader, and under the pointer.

## Rejected

- **A list of items as a parameter** (`Items="..."`). Rights, a live number and a divider would each need a property. *Wins when* the menu comes
  from a database.
- **The user drags the menu to another side.** *Wins when* users ask; the parameter may change on an open page already.
- **The state in C#.** A trip to the server for each click, and a flash at each load. *Wins when* the page itself must know of it.
- **Groups that open and close.** *Wins when* a menu has more items than fit the window.

## Worth knowing

- There is one folded state: two menus on the left of one site fold together.
- On a phone nothing is different yet: a menu on the left takes its width, one on the top scrolls sideways.

Sources: [aria-current](https://developer.mozilla.org/docs/Web/Accessibility/ARIA/Attributes/aria-current),
[NavLink](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/navigation#navlink-component).
