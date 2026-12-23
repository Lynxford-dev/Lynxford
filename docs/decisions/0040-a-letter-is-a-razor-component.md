# 0040. A letter is a record and a .razor view, with samples

Status: Accepted

## Context

Letters used to be HTML strings with `{{Name}}` in them: a misspelt placeholder went out to a customer, nobody knew which
letters the app had, and the only way to see one was to send it. The HTML of a letter is also not the HTML of a page:
Outlook draws with Word's engine, Gmail drops a stylesheet it dislikes and cuts a letter off after about 100 KB.

## Decision

- **The data is a record, the look a component**: `RepairReady : ILetter<RepairReady>` and `RepairReadyView.razor` that
  inherits `LetterView<RepairReady>`. `HtmlRenderer`, part of ASP.NET Core, turns it into HTML. The compiler checks every name.
- **They are found in the assemblies given to `AddLynxfordEmail`**, not in a folder on the disk: a letter is code and is
  published with it. A `Letters/` folder is the convention. A letter without a view, or with two, stops the app at its start.
- **Samples are part of the letter** (`static abstract Samples`), so a letter without them does not compile. The gallery and a test
  draw them.
- **Building blocks** (`LetterLayout`, `LetterButton`, `LetterCode`, `LetterRows`…) hold the tables and inline styles that mail
  programs need. An app composes them and writes no mail HTML.
- **The plain-text part is made from the same view.** Two templates always drift apart.
- **Letters keep their alphabet.** Blazor's default encoder writes a Cyrillic letter as `&#x41E;`, eight bytes for two, which
  brings Gmail's limit four times closer. `<`, `>`, `&` and quotes are still encoded.
- **Pictures travel inside the letter** (`cid:`): a link to a picture is blocked until the reader allows it.

## Rejected

- **Text templates** (Scriban, Handlebars, files on the disk). *Wins when* people who do not build the app edit the letters.
- **MJML, react-email.** Better at hard layouts, but bring Node into the build. *Wins when* marketing letters with columns appear.
- **Random sample data** (Bogus). A gallery that changes on every look cannot be compared, and a made-up name never happens to be
  the long one that breaks the layout. *Wins when* a letter needs hundreds of rows.

## Consequences

- Changing a text means a release.
- The look in a real Outlook still has to be checked there: the gallery draws with the browser's engine.
