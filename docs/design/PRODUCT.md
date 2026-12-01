# Product

<!-- impeccable:product-schema 1 -->

These are two products in one repository (`agora-argus`), built for an Advanced Programming course and presented live as a demo. They are separate systems that talk only through RabbitMQ (see `docs/architecture.md`). Each has its own users, login and look.

## Platform

web

## Users

**Agora**
- **Members** read forums, write posts and comments, like posts, report content and buy Agora Pro. Anyone can browse; posting needs an account.
- **Moderators** review new forums (approve or reject), work through the report queue, warn or ban users, manage community rules, and see the Argus panel: their forum's health and AI insights, as Argus sends them.
- **Admins** do everything Moderators do, plus manage users.

**Argus**
- **Operators** watch the health of the client apps an Admin assigned to them: the status board, incidents, errors, dashboards, metrics and AI insights. They also switch maintenance mode.
- **Admins** see every client app, manage client apps (create, edit, suspend, delete) and manage Operator accounts and their assignments.

## Product Purpose

- **Agora** is a community forum: people gather in topic forums, post, discuss and react, and moderators keep it healthy.
- **Argus** is a monitoring and analytics platform any app can plug into through its SDK. It tells staff whether each client app is up, what went wrong, and what is happening inside it, and offers AI-written suggestions.

Success for the demo: each app looks like a finished product of its category, and every feature can be shown in a 3–5 minute walkthrough without anyone getting lost.

## Positioning

- **Agora** is a social, community-first forum. Inferred from the brief: it should feel like a social media app, not a bulletin board.
- **Argus** is a calm operations console. Its edge over a raw log is that health, incidents, errors, charts and AI insights for each client app sit in clearly separated sections, and Operators see only their own clients.

## Operating Context

- Both run in Docker for the demo and from Visual Studio during development. They are shown on a laptop screen, often side by side or switched quickly during the walkthrough.
- **Agora:** casual reading and writing; sessions are short; content is user-written and can be long or contain any characters.
- **Argus:** a page is left open and updates live over SignalR (board cards, incident toasts). Operators scan for state changes first and read detail second. Times are shown in UTC.

## Capabilities and Constraints

- The stack is ASP.NET Core MVC (.NET 10) with Razor views, Bootstrap 5, jQuery validation and SignalR. Argus also uses Chart.js.
- **The backend is final.** The restyle changes only views and client assets: see `README.md` → the Frontend-Only Rule. No view gets data its view model doesn't already provide.
- Agora's home page has no data model today. It can link and explain, but it can't show a feed.
- Agora's live features:
  - the maintenance banner, pushed by Argus;
  - notification toasts: forum approved or rejected, post removed, user banned, new items for moderators;
  - live moderation queue counts.
- Argus's live features:
  - status board cards that reload;
  - incident alert toasts on every page.
- Argus terms (use them as they are): Status board, Dashboard, Metrics, Insights, Incidents, Errors, Client apps, Operators, Maintenance, Suspended; and the health statuses Healthy, Degraded, Down, Stopped and Unknown.
- Agora terms: Forums, My Forums, Posts, Comments, Likes, Reports, Rules, Agora Pro (the "Pro" badge), Moderation, Report queue, Argus panel.

## Brand Commitments

- The names are "Agora" and "Argus". Today they show as "Agora.Web" and "Argus" in the navbar: drop the ".Web".
- There are no logos or brand assets yet; a wordmark in the chosen typeface is enough.
- The Pro badge means "Verified Pro member" and must stay recognisable as such.

## Evidence on Hand

- The real content comes from the development seeds: Agora's seeded users, four community rules, and the forums and posts made during the demo; Argus's seeded client apps `agora` and `demo`, seeded charts, and the data Agora sends.
- There are no photographs, testimonials or marketing claims. Don't invent any.

## Product Principles

1. **Find it in seconds.** Every role reaches each of its tasks from the shell in at most two clicks.
2. **State before detail.** In Argus, health and change are visible before numbers. In Agora, what's new and what's popular in a forum is visible before the metadata.
3. **The content is the hero.** Agora's posts and Argus's data carry each page; chrome stays quiet.
4. **Honest states.** Empty, loading, error, maintenance and suspended each have a designed look, not a bare sentence or a browser default.

## Accessibility & Inclusion

WCAG 2.2 AA contrast and keyboard access, as set out in `README.md` → the Accessibility Floor. No product-specific needs beyond that were given.
