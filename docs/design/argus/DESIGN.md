---
name: Argus
description: A calm, minimal operations console where every monitoring and management job has its own clearly marked section.
colors:
  rail: "#141B26"
  rail-raised: "#1E2735"
  rail-text: "#C9D1DC"
  rail-muted: "#8A96A8"
  accent: "#2F5BD3"
  accent-deep: "#2449AE"
  accent-tint: "#EAF0FD"
  ground: "#F4F6F9"
  surface: "#FFFFFF"
  line: "#E3E7ED"
  line-strong: "#CDD3DC"
  ink: "#111827"
  ink-muted: "#5B6576"
  healthy: "#15703A"
  healthy-tint: "#E7F6EC"
  degraded: "#8A5A00"
  degraded-solid: "#F2B01E"
  degraded-tint: "#FDF3DC"
  down: "#B42318"
  down-tint: "#FDECEA"
  stopped: "#4B5563"
  stopped-tint: "#EEF0F3"
  series-1: "#2F5BD3"
  series-2: "#E07A10"
  series-3: "#12907E"
  series-4: "#8B5CF6"
  series-5: "#D1435B"
  series-6: "#6B7280"
typography:
  page-title:
    fontFamily: "IBM Plex Sans, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 600
    lineHeight: 1.25
    letterSpacing: "-0.01em"
  section-title:
    fontFamily: "IBM Plex Sans, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 600
    lineHeight: 1.4
  body:
    fontFamily: "IBM Plex Sans, system-ui, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 400
    lineHeight: 1.55
  label:
    fontFamily: "IBM Plex Sans, system-ui, sans-serif"
    fontSize: "0.8125rem"
    fontWeight: 500
    lineHeight: 1.4
  metric:
    fontFamily: "IBM Plex Mono, ui-monospace, monospace"
    fontSize: "2rem"
    fontWeight: 500
    lineHeight: 1.1
  data:
    fontFamily: "IBM Plex Mono, ui-monospace, monospace"
    fontSize: "0.8125rem"
    fontWeight: 400
    lineHeight: 1.5
rounded:
  sm: "4px"
  md: "8px"
  lg: "10px"
  pill: "999px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "16px"
  lg: "24px"
  xl: "32px"
components:
  rail:
    backgroundColor: "{colors.rail}"
    textColor: "{colors.rail-text}"
    width: "240px"
  rail-item-active:
    backgroundColor: "{colors.rail-raised}"
    textColor: "{colors.surface}"
    rounded: "{rounded.md}"
    padding: "8px 12px"
  context-bar:
    backgroundColor: "{colors.surface}"
    height: "56px"
  panel:
    backgroundColor: "{colors.surface}"
    rounded: "{rounded.lg}"
    padding: "20px"
  button-primary:
    backgroundColor: "{colors.accent}"
    textColor: "{colors.surface}"
    rounded: "{rounded.md}"
    padding: "8px 14px"
  button-primary-hover:
    backgroundColor: "{colors.accent-deep}"
  button-secondary:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "8px 14px"
  status-healthy:
    backgroundColor: "{colors.healthy-tint}"
    textColor: "{colors.healthy}"
    rounded: "{rounded.pill}"
    padding: "2px 10px"
  status-degraded:
    backgroundColor: "{colors.degraded-tint}"
    textColor: "{colors.degraded}"
    rounded: "{rounded.pill}"
    padding: "2px 10px"
  status-down:
    backgroundColor: "{colors.down-tint}"
    textColor: "{colors.down}"
    rounded: "{rounded.pill}"
    padding: "2px 10px"
  status-stopped:
    backgroundColor: "{colors.stopped-tint}"
    textColor: "{colors.stopped}"
    rounded: "{rounded.pill}"
    padding: "2px 10px"
  input:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "8px 12px"
    height: "38px"
---

# Design System: Argus

## Overview

Argus is a minimal operations console. It is quiet everywhere, except where something needs attention. The screen is split in two:
- **the rail:** a dark slate column on the left, grouped into clearly labelled sections, so an Operator always knows which job they are in;
- **the work area:** a cool light-grey ground with white panels.

Colour is spent on **state**: health, incidents and error counts. It is also spent on data series in charts, and nowhere else.

The mode is **Operate**. Familiar controls, standard tables and filters; the look contributes only type, palette, density and the signature move.

**The signature move: the status lamp.**
- Every client app's health is a small round lamp: a 10px dot in the status colour.
- It shows next to the client's name everywhere that client appears: the board cards, the client switcher, the incident rows, page headers.
- When the status is Down or Degraded, the lamp has a slow soft pulse (2s). It is static under `prefers-reduced-motion`.
- The lamp is always paired with the status word.

The look is light only, with the dark rail. A dark work area is out of scope for this restyle.

**The State-First Rule.** On every monitoring page, the first thing a scanning eye lands on is state:
- which clients are not Healthy;
- how many incidents are open;
- whether errors spiked.

Numbers and detail come after.

## Colors

### Primary
- **Accent** (`accent`): primary buttons, links, the selected client in the switcher, the active tab, the focus ring, and the first chart series.
- **Accent Deep** (`accent-deep`): its hover state.
- **Accent Tint** (`accent-tint`): selected table rows and active filter chips.

### Secondary
- **The status colours** each come as a text colour plus a tint, used as pill badges and the lamp:
  - Healthy (`healthy`, `healthy-tint`);
  - Degraded (`degraded`, `degraded-tint`, with `degraded-solid` for the lamp and chart markers);
  - Down (`down`, `down-tint`);
  - Stopped (`stopped`, `stopped-tint`).
- Unknown uses `stopped-tint` with a dashed `line-strong` border.
- Maintenance and Suspended are **labels, not health**: an outlined pill in `ink-muted` with a Bootstrap Icons `cone-striped` (Maintenance) or `pause-circle` (Suspended) icon.

### Tertiary
- **Chart series** (`series-1` … `series-6`), assigned in order. Series 1 is the accent.
- A single-series chart uses `series-1` only.
- Grouped charts use the series in order, up to the top 6 groups.

### Neutral
- **The rail family:** `rail` (background), `rail-raised` (the active item and hover), `rail-text`, `rail-muted` (section headings in the rail).
- **The work area:** `ground` (the page), `surface` (panels, tables, inputs), `line` (borders and dividers), `line-strong` (input borders, table header rule).
- **Text:** `ink` and `ink-muted`.

**The State-Colour Rule.** Green, amber, red and grey mean health and nothing else. Buttons, links and decoration never use them. Destructive buttons are outlined in `down` and are the single exception.

## Typography

- **IBM Plex Sans** for the interface and **IBM Plex Mono** for measurements. Both are self-hosted woff2, OFL.
- Mono is used only for data:
  - numbers in tiles and tables (with `font-variant-numeric: tabular-nums`);
  - timestamps;
  - client ids (`agora`);
  - exception types and request paths on the Errors page.

### Hierarchy
- **Page title:** one per page, in the page header with its section ("Monitor / Incidents" as a breadcrumb in `label` type above it).
- **Section title:** panel headers ("Last 24 hours", "Open incidents").
- **Body:** text and table cells.
- **Label:** form labels, table headers, rail items, badge text.
- **Metric:** the big number in a number tile and the headline counts.
- **Data:** monospace cells, timestamps, ids.

All times stay UTC and say so once, in the page header or the column header ("Opened (UTC)"), not on every value.

## Layout

- **Shell:** a fixed left rail (240px), plus a context bar across the top of the work area (56px, white, with a `line` hairline under it).
- **The rail**, top to bottom:
  - the wordmark "Argus" with a lamp-style eye mark;
  - **Monitor:** Status board, Incidents, Errors;
  - **Analyze:** Dashboard, Metrics, Insights;
  - **Manage** (Admin only): Client apps, Operators;
  - at the bottom: the user name, role and Log out; Privacy as a small link.
  - Each section heading is `label` in `rail-muted`. Each item has a Bootstrap icon:
    - Status board: `grid-1x2`; Incidents: `exclamation-octagon`; Errors: `bug`;
    - Dashboard: `speedometer2`; Metrics: `bar-chart-line`; Insights: `stars`;
    - Client apps: `boxes`; Operators: `people`.
  - The current page's item is `rail-item-active`.
- **The context bar**:
  - left: the **client switcher** (the existing view component, restyled as a dropdown that shows the selected client's lamp, name and id);
  - right: the page's own actions (Generate insights, New chart, Create client app).
  - The switcher shows only on the per-client pages: Dashboard, Incidents, Errors, Metrics and Insights. Today it shows on every page. Hide it in `_Layout` by checking the current controller name, which is a view-only change.
- **The work area:** a max width of 1440px, with 32px padding (16px under 768px). The page header (breadcrumb, page title, optional one-line description) comes first, then the panels.
- **Grids:**
  - status board cards: 3 per row from 1200px, 2 from 768px, 1 below;
  - dashboard charts: 12 columns, with number tiles 3 wide and line or bar charts 6 wide (12 under 992px).
- **Below 992px**, the rail becomes a Bootstrap offcanvas opened from a menu button in the context bar, with the same sections and order.

**The Section Rule.** Every page belongs to exactly one rail section. Its breadcrumb names the section, and the rail highlights it. A page never mixes monitoring and management panels.

## Elevation & Depth

Almost flat. Panels are white on `ground` with a 1px `line` border and no shadow at rest.
- **Only floating things are elevated**, with one shadow (0 8px 24px at ink 12%): dropdowns, the offcanvas, toasts and the chart tooltip.
- **Hover** on a clickable row or card changes its background to `ground`. It doesn't lift.

## Shapes

- Precise and modest:
  - panels: 10px;
  - buttons and inputs: 8px;
  - small chips: 4px;
  - status pills and the lamp: fully round.
- Charts have no outer border of their own; they sit in a panel.

## Components

### Buttons
- **Primary:** accent fill. One per page header.
- **Secondary:** white with a `line-strong` border.
- **Danger:** Delete, Suspend. `down` text with a `down` border; it fills only on its confirm page.
- **Small** buttons (32px) go in table rows.
- Icons come before labels. Icon-only buttons have `aria-label`.

### Chips (if used)
- **Status pills:** described in Colors. Text plus tint, always with the word.
- **Incident status:** Open (down), Acknowledged (degraded), Resolved (healthy). This restyles `_IncidentStatusBadge`.
- **Insight severity:** Info (accent tint), Warning (degraded), Critical (down).
- **Filter and time-range chips** on the Dashboard: segmented buttons (Bootstrap `btn-group`) with the active segment in accent-tint plus accent text.

### Cards / Containers
- **Panel:** the one container. A section title row (title at the left, actions or a "View all" link at the right), then the content. Panels are never nested.
- **Status board card:**
  - **header:** the lamp, the client name (section title), the client id in data type, and the status pill at the right; the Maintenance and Suspended labels sit under the name;
  - **body:** a 2-column definition grid in `label` and `data` type: Last heartbeat (time plus "12 s ago"), Version, Database (OK, Failing or "—", plus response ms), Memory, Uptime, Requests, Errors, Avg response;
  - **footer:** links to that client's Dashboard, Incidents and Errors;
  - **non-Healthy cards** get a 1px border in the status colour and the status tint as the header background. That is the only coloured card on the screen;
  - it keeps `#board`, `[data-client]` and the partial structure that `Home/Board` reloads.
- **Number tile** (the `_Chart` tile): the metric name (section title) and its description in `label` / `ink-muted`, then the value in `metric` type. A "—" means no data.
- **Line or bar chart** (the `_Chart` chart):
  - the same header, then the canvas at 240px tall;
  - the Chart.js options in `site.js` set Plex Sans for text, `line` gridlines on the y axis only, no x-axis gridlines, the series colours in order, 2px lines with no area fill, points only on hover, and the legend at the bottom only when there are 2+ series;
  - a tooltip in `surface`, with `ink` text and the floating shadow;
  - the empty state "No data in this time range." is centred, with a `graph-up` icon in `ink-muted`.
- **Empty states:** an icon, one line and one action when the user can act. For example, the board with no clients says "No client apps are assigned to you yet. An Admin can assign them on the Operators page."

### Tables
- Used for Incidents, Errors, Client apps, Operators and the Metrics list.
- A `surface` panel, a sticky header row in `label` type on `ground` with a `line-strong` bottom rule, rows separated by `line`, 10px/12px cell padding, and numbers right-aligned in data type.
- A row that opens a detail page is clickable as a whole.
- Wide tables scroll horizontally inside their panel.

### Inputs / Fields
- 38px tall, a `line-strong` border and 8px radius. The label sits above the field.
- Focus: an accent border plus a 3px accent-tint ring.
- The validation text is `down` with an icon.
- The metric builder form (`Metrics/Edit`, which also serves Create) is grouped into short fieldsets: What (name, source), How (aggregation, bucket, group by), Show as (chart type). Each group is a panel section with its own section title.

### Navigation
- See Layout. The rail is the only primary navigation; there is no top navbar.
- The client switcher is the only global control in the context bar.

### Toasts (incident alerts)
- Bottom right. A white card with the floating shadow, the status lamp and the status word in the status colour, the client name and reason in ink, and the "View incident" link in accent.
- No solid coloured fills. That means editing how `site.js` builds the toast: same container `#alerts`, same events.

### Insights page
- Each insight is a panel with the severity pill and title in the header, then the detail in body type, then its time (UTC) in data type.
- The "Generate insights" button is the page's primary action in the context bar, with its existing busy state ("Asking the AI…").
- The one-line advisory note ("Suggestions only: Argus never acts on them") stays visible under the page title.

### Operators page
- A table of accounts. In the Operator rows, the client-app checkboxes are a compact wrapping list of check pills with the client's lamp and name, plus a small Save button.
- Admin rows show "All client apps" in `ink-muted`.

## Do's and Don'ts

### Do:
- Lead every monitoring page with state: lamps, status pills, open-incident and error counts.
- Pair every status colour with its word.
- Keep one rail section per page, named in the breadcrumb.
- Use mono and tabular numbers for every measured value and timestamp.
- Keep the panels plain and let the one non-Healthy card stand out.

### Don't:
- Don't use green, amber, red or grey for anything except health.
- Don't nest panels, or add decorative cards, sparklines or progress rings that carry no data.
- Don't add a top navbar alongside the rail.
- Don't use emoji or Unicode symbols as icons, gradient text, glass, or a coloured bar down one side of a card.
- Don't change any controller, service, hub, view model, form field or JS hook to make a design work.
