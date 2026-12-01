# UI design: start here

This folder is the design authority for the frontend of Agora.Web and Argus.Web (`src/`). Any person or agent restyling a page reads the files in this order:

1. [PRODUCT.md](PRODUCT.md): who uses each app and what it is for. Shared by both apps.
2. [agora/DESIGN.md](agora/DESIGN.md): how Agora (the forum) looks.
3. [argus/DESIGN.md](argus/DESIGN.md): how Argus (monitoring and analytics) looks.
4. This file: the rules both apps follow, and the hooks the JavaScript depends on.

The two apps are separate products. They **don't share a palette or a typeface**. Each one must be consistent with itself across every page.

These docs were written with three design skills. They aren't committed: install them in your own `.claude/skills/` if you want an agent to use them:
- `impeccable` (github.com/pbakaus/impeccable): design, critique, audit, polish.
- `design-taste-frontend` (github.com/Leonxlnx/taste-skill): the anti-generic checks.
- `web-design-guidelines` (github.com/vercel-labs/agent-skills): an accessibility and UX review.

[samples/](samples/) has two static mock-ups, `agora.html` and `argus.html`, showing the target look. Open them in a browser: Bootstrap and Chart.js load from `src/`, and the fonts and icons from the internet.

Use `impeccable` for building and polishing, and `web-design-guidelines` to review a finished page.

## The rules both apps follow

**The Frontend-Only Rule.** No change to anything outside the frontend. That means nothing under `Controllers/`, `Services/`, `Repositories/`, `Data/`, `Hubs/`, `Consumers/`, `Program.cs`, view models, `appsettings*.json`, migrations, tests or Docker files.

You may change:
- `Views/**/*.cshtml`, including `Areas/Moderation/Views`;
- `wwwroot/css`, `wwwroot/js` and `wwwroot/fonts`;
- `libman.json`, to add a client-side library;
- new partials under `Views/Shared`.

Every feature already returns what it needs. If a page seems to need data the view model doesn't have, design without it. Don't add it.

**The Same-Form Rule.** A restyle never changes:
- what a form posts: `asp-action`, `asp-controller`, `asp-area`, `asp-route-*`, `name=` attributes, the anti-forgery token, `method`;
- validation spans (`asp-validation-for`, `asp-validation-summary`) and `_ValidationScriptsPartial`;
- `[Authorize]`-driven visibility checks (`User.IsInRole(...)`, `IsAuthenticated`);
- the text of the messages controllers put in `TempData`.

Markup around these may move. The attributes stay exactly as they are.

**The Same-Hooks Rule.** The JavaScript and SignalR depend on these ids, attributes and classes. Keep each one on an element with the same role:

| App | Hook | Used by |
|---|---|---|
| Agora | `#maintenance-banner` (with `hidden`) and `[data-maintenance-message]` inside it | `maintenance-status.js` |
| Agora | `#notification-toasts` (Bootstrap `.toast-container`) | `notifications.js` builds `.toast` elements in it |
| Agora | `#my-forums-list`, `[data-moderation-queue]` | `notifications.js` reloads these |
| Agora | `[data-post-form]`, `[data-post-field]`, `[data-length-form]`, `[data-length-field]`, `[data-counter-for]`, `[data-length-message-for]` | `post-form.js` (character counters) |
| Agora | `[data-rejection-form]`, `[data-rejection-field]`, `#ReasonCounter`, `#ReasonMessage` | `moderation-rejection.js` |
| Agora | `body[data-authenticated]` | `notifications.js` |
| Argus | `#board` (holds `_Board` and is reloaded from `Home/Board`), `[data-client]` | `site.js` |
| Argus | `#alerts` (Bootstrap `.toast-container`) | `site.js` builds `.toast text-bg-*` toasts |
| Argus | `canvas[data-chart]` plus `<script type="application/json" id="chart-data-{id}">` | `site.js` draws Chart.js charts |

The JS may be edited to restyle what it builds, such as toast markup, classes and Chart.js options. Its behaviour must not change: same events, same endpoints, same reload logic.

**The Bootstrap-Base Rule.**
- Both apps keep Bootstrap 5, which is already in `wwwroot/lib`, and its JS bundle: collapse, dropdown, offcanvas, toast.
- Theme it by overriding Bootstrap's CSS variables (`--bs-*`) and a small set of the app's own tokens in `site.css`. There is no Sass build.
- Don't fork Bootstrap, and don't add Tailwind or a component framework.
- Charts in Argus stay Chart.js.

**The Self-Hosted Rule.**
- Fonts are self-hosted as `woff2` in `wwwroot/fonts`, with `@font-face` and `font-display: swap`.
- Icons come from **Bootstrap Icons**, added through LibMan into `wwwroot/lib/bootstrap-icons`.
- Nothing loads from a CDN at runtime, because the apps run in Docker for the demo.
- Emoji and Unicode glyphs never stand in for icons. That includes the `⚠` in Agora's maintenance banner and the `✓` in its Pro badge.

**The Accessibility Floor.**
- Body text is at least 4.5:1 against its background, and large text at least 3:1. The palettes in the two DESIGN.md files are checked against this.
- Every interactive element has a visible focus ring, in the app's own accent colour.
- Status is never colour alone: a health badge has a word, and a toast has a heading or icon plus text.
- Everything works at 375px wide with no horizontal scroll, except a wide data table, which scrolls inside its own container.
- Honour `prefers-reduced-motion`.

**The Copy Rule.**
- Keep the product's own words.
- Rename only what is template boilerplate: the brand "Agora.Web", the "Home Page" title and the ASP.NET welcome text, footer text.
- Buttons name their action ("Create post", not "Submit").
- Empty states say what is missing and what to do next.

## How to work

1. Read PRODUCT.md and the app's DESIGN.md before touching a page.
2. Do the shell first: `_Layout.cshtml`, `site.css` tokens, fonts, icons. Then go through the pages one area at a time, in this order:
   - **Agora:**
     1. Home
     2. Forums (Index, Details, Mine, Create, Edit, Delete)
     3. Posts (Details, Create, Edit, Delete) and Reports/Create
     4. Account (Login, Register, Profile, AccessDenied)
     5. Rules
     6. Subscription (Upgrade, Checkout, Result)
     7. The Moderation area
     8. Error and Privacy
   - **Argus:**
     1. Account/Login
     2. Status board (`Home/Index` + `_Board`)
     3. Incidents (Index, Details)
     4. Errors
     5. Dashboard + `_Chart`
     6. Metrics (Index, Edit, Delete)
     7. Insights
     8. Client apps (Index, Create, Edit, Delete)
     9. Operators
     10. Error and Privacy
3. After each area, run both apps and check:
   - every page in that area, logged in as each role;
   - the empty state, the error state and the 375px width;
   - live behaviour: Agora's toasts and maintenance banner; Argus's board reload, alerts and charts.
4. Finish with a `web-design-guidelines` review of the changed views.
5. The backend tests must still pass unchanged: `dotnet test`.
