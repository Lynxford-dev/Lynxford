# Charts are our own, drawn by the server, five kinds

Two apps drew the same few charts by hand. They need a line, bars, a small line, shares and a ranking, on pages of an administrator.

## Decision

- **Five kinds, four components**: `LynxChart` (a line or bars), `LynxSparkline`, `LynxShares`, `LynxRanking`. One record for all, `LynxChartItem`.
- **HTML and SVG from the server, no foreign library.** The colours are the theme's, so a dark theme needs nothing more.
- **The browser stretches the drawing**: positions are percents, the line keeps its width, the text is HTML. No script measures anything.
- **What is under the pointer is shown by `:hover`.** Every hint is on the page already; the server is not asked. The arrows walk along the values.
- **The axis begins at zero** and ends at a round number. Only `LynxSparkline` is stretched from lowest to highest: it has no axis and shows a shape.
- **Null is a gap, not a zero.** At night nobody waited zero milliseconds.
- **A tone only for what is good or bad.** Other parts of a whole are steps of one colour, up to five.
- **Today stands out and a day off is paler** (`LynxChartMark`): the first page that moved here, a plan for two weeks, needed both.
- **The app writes the texts**: labels, units, hints. It knows the language and the time zone.
- **Timings give periods, empty ones too** (`OperationTimings.GetPeriodsAsync`): a chart without the quiet hours would lie.

## Rejected

- **ECharts, ApexCharts.** *Wins when* zoom, thousands of points or many kinds are needed. ECharts is Apache 2.0; ApexCharts is free only below a
  yearly revenue, so a public library cannot bring it along.
- **A pie.** Angles are compared worse than lengths. *Wins when* there are two parts, and then a number says it.
- **Two scales on one chart.** Where the lines cross would mean nothing. Draw two charts.
- **Several lines on one chart.** *Wins when* two of one unit must be compared; then it also needs a legend.
- **A smoothed line.** It shows values nobody measured.

## Worth knowing

- Every value is an element with its hint: good for some hundreds, not for thousands. Take longer periods.
- A negative value is drawn as zero.
- Days of `GetPeriodsAsync` are 24 hours long, so after the clocks change they begin an hour off.

Sources: [vector-effect](https://developer.mozilla.org/docs/Web/SVG/Attribute/vector-effect),
[container queries](https://developer.mozilla.org/docs/Web/CSS/CSS_containment/Container_queries).
