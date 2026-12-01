---
name: Agora
description: A community forum that feels like a social app, warm, airy and content-first.
colors:
  ember: "#C2410C"
  ember-deep: "#9A3412"
  ember-bright: "#F97316"
  ember-tint: "#FFF1EA"
  teal: "#0F766E"
  teal-tint: "#E6F4F2"
  pro-gold: "#8A5A00"
  pro-tint: "#FDF3DC"
  ground: "#FBF8F4"
  surface: "#FFFFFF"
  surface-sunk: "#F4EFE9"
  line: "#ECE4DC"
  ink: "#1C1917"
  ink-muted: "#6B635C"
  success: "#15803D"
  danger: "#B42318"
  warning-tint: "#FDF3DC"
  forum-1: "#C2410C"
  forum-2: "#0F766E"
  forum-3: "#6D28D9"
  forum-4: "#B91C5C"
  forum-5: "#1D4ED8"
  forum-6: "#4D7C0F"
  forum-7: "#A16207"
  forum-8: "#0E7490"
typography:
  display:
    fontFamily: "Bricolage Grotesque, Figtree, system-ui, sans-serif"
    fontSize: "2.5rem"
    fontWeight: 700
    lineHeight: 1.1
    letterSpacing: "-0.02em"
  title:
    fontFamily: "Bricolage Grotesque, Figtree, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 650
    lineHeight: 1.2
    letterSpacing: "-0.01em"
  card-title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 650
    lineHeight: 1.35
  body:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.6
  meta:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "0.8125rem"
    fontWeight: 500
    lineHeight: 1.4
rounded:
  sm: "8px"
  md: "14px"
  lg: "20px"
  pill: "999px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "16px"
  lg: "24px"
  xl: "40px"
  xxl: "64px"
components:
  button-primary:
    backgroundColor: "{colors.ember}"
    textColor: "{colors.surface}"
    rounded: "{rounded.pill}"
    padding: "10px 20px"
  button-primary-hover:
    backgroundColor: "{colors.ember-deep}"
  button-secondary:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    padding: "10px 20px"
  button-quiet:
    backgroundColor: "{colors.surface-sunk}"
    textColor: "{colors.ink}"
    rounded: "{rounded.pill}"
    padding: "6px 14px"
  post-card:
    backgroundColor: "{colors.surface}"
    rounded: "{rounded.lg}"
    padding: "20px 24px"
  forum-card:
    backgroundColor: "{colors.surface}"
    rounded: "{rounded.lg}"
    padding: "24px"
  chip-forum:
    rounded: "{rounded.pill}"
    padding: "2px 10px"
    typography: "{typography.meta}"
  badge-pro:
    backgroundColor: "{colors.pro-tint}"
    textColor: "{colors.pro-gold}"
    rounded: "{rounded.pill}"
    padding: "1px 8px"
    typography: "{typography.meta}"
  avatar:
    rounded: "{rounded.pill}"
    size: "40px"
  input:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "10px 14px"
  topbar:
    backgroundColor: "{colors.surface}"
    height: "64px"
---

# Design System: Agora

## Overview

Agora is a fresh, uncrowded forum that feels like a social app. Think of a warm, sunlit common room: a soft off-white ground, white cards that float slightly above it, a confident ember-orange for actions, and generous space between items. People and their posts are the hero. Every post shows who wrote it (avatar, name, Pro badge), where it lives (a coloured forum chip) and how people reacted (likes, comments), before any secondary metadata.

The mode is **Experience** for reading and browsing, and **Operate** for the Moderation area. Moderation keeps the same palette and type but is denser and table-based, so moderators can work quickly (see Components → Moderation area).

The look is light only. It is used in casual daytime browsing, and a dark theme is out of scope for this restyle.

**The Breathing-Room Rule.** One idea per row. Feeds are a single centred column of cards, never a three-column grid of posts. If a page feels crowded, remove chrome before shrinking spacing.

## Colors

The palette is warm neutrals plus one action colour. A second colour (teal) is reserved for positive and community signals.

### Primary
- **Ember** (`ember`): every primary action (Create post, Create forum, Log in, Register, Upgrade), the active nav item, links in body text and the focus ring.
- **Ember Deep** (`ember-deep`): its hover and pressed state.
- **Ember Bright** (`ember-bright`): decoration only, such as the like-heart when liked, the brand mark and illustration accents. It is never used for text: it fails contrast on white.
- **Ember Tint** (`ember-tint`): selected and highlighted surfaces: the current forum in a list, the active tab background, the like button when liked.

### Secondary
- **Teal** (`teal`) and **Teal Tint** (`teal-tint`): community and success signals: "Approved", rule numbers, the comment count icon, success toasts.

### Tertiary
- **Pro Gold** (`pro-gold`) on **Pro Tint** (`pro-tint`): only the Agora Pro badge and the Pro upgrade page.
- **The forum hues** (`forum-1` … `forum-8`): each forum gets one hue, picked deterministically in the view by hashing the forum's name modulo 8. It shows in the forum chip on every post card, the forum card's avatar tile and a thin top band on the forum page header. The same forum is always the same colour everywhere. The text on a forum chip is the hue on a 10% tint of the same hue.

### Neutral
- **Ground** (`ground`): the page background.
- **Surface** (`surface`): cards, the top bar, inputs, dropdowns.
- **Surface Sunk** (`surface-sunk`): quiet buttons, comment bubbles, code and quote blocks.
- **Line** (`line`): hairline borders (1px) on cards, inputs and dividers.
- **Ink** (`ink`): text. **Ink Muted** (`ink-muted`): metadata, timestamps, helper text.
- **Success** (`success`) and **Danger** (`danger`): form validation, destructive actions (delete, ban, reject) and their toasts.
- **Warning Tint** (`warning-tint`): the maintenance banner ground, with `ink` text and a Bootstrap Icons `cone-striped` icon.

**The One-Ember Rule.** A screen has at most one filled ember button. Other actions are secondary (white with a `line` border) or quiet.

## Typography

- **Bricolage Grotesque** (display and title): friendly and a little quirky. Use it for page titles, the wordmark, forum names in headers and the home hero.
- **Figtree** (everything else): round and very readable.

Both are self-hosted woff2, from Google Fonts under the OFL licence.

### Hierarchy
- **Display:** the home hero and the Pro upgrade headline only.
- **Title:** page titles ("Forums", a forum's name, "Report queue").
- **Card title:** post titles in cards, forum names in cards.
- **Body:** post content and comments. The measure is capped at 68ch, and `white-space: pre-wrap` stays.
- **Meta:** author line, timestamps, counts, chips, badges.

Timestamps read relatively when the view already has the value ("3 h ago" is computed in Razor from `CreatedAtUtc`), with the full date in a `title` attribute.

**The Two-Faces Rule.** Only these two families. Weight and size make the hierarchy, never colour alone and never all-caps labels.

## Layout

- **Shell:**
  - a sticky white top bar (64px) with a `line` hairline under it;
  - inside it, the wordmark at the left, primary nav (Forums, Rules) next to it, and at the right: "My forums", an "Agora Pro" pill (gold; the layout doesn't know whether the user is Pro, so it is always shown), and an avatar button that opens a dropdown (Profile, Log out);
  - logged-out users see "Log in" (secondary) and "Register" (primary) instead;
  - Moderators and Admins get one "Moderation" nav item that opens a dropdown: Forums to review, Report queue, Rules, Users (Admin only, as today) and Argus panel.
- **Below 992px**, the nav collapses into a Bootstrap offcanvas from the right, with the same groups in the same order.
- **Content widths:**
  - feeds and reading pages (forum page, post page, profile, forms): a single column, max 720px, centred;
  - the forum list and the home page: max 1080px, with a 2-column grid of forum cards (1 column under 768px);
  - the Moderation area: max 1200px.
- **Rhythm:** 16px inside groups, 24px between cards, 40–64px between page sections. A page title has 40px above it and 16px below it.
- **The footer** is one quiet line: the wordmark, the Privacy link and © 2026.

## Elevation & Depth

The look is flat with one soft lift: a card sits on the ground with a 1px `line` border and a soft, offset shadow (0 1px 2px, and 0 8px 24px at ink 6%).
- **Hover** on clickable cards raises the shadow slightly and moves the card 1px up (150ms ease-out).
- **Dropdowns, the offcanvas and toasts** use one stronger shadow (0 12px 32px at ink 12%).
- No coloured glows, no glass.

## Shapes

- Soft and friendly:
  - cards: 20px;
  - inputs and small panels: 14px;
  - buttons, chips, badges and avatars: fully round (pills and circles).
- Images aren't part of the content model, so there are none to shape.
- **Avatars:** a circle with the user's initials in white on a hue picked from the display name the same way forums pick theirs. They are 40px in cards, 32px in comments and the top bar, and 72px on the profile.

## Components

### Buttons
- **Primary:** an ember pill.
- **Secondary:** a white pill with a `line` border and ink text.
- **Quiet:** a `surface-sunk` pill, for Like, Edit, Cancel and "All forums".
- **Danger:** Delete, Ban, Reject. A white pill with a `danger` border and text; it fills only on the confirm pages.
- An icon goes before the label (Bootstrap Icons, 1em, 2px gap from the text). Icon-only buttons always have `aria-label`.

### Chips (if used)
- **Forum chip:** a pill in the forum's hue with a dot and the forum name. It links to the forum.
- **Status chips** in My Forums: Pending (warning tint), Approved (teal tint), Rejected (danger 10% tint). Each has a word, never colour alone.

### Cards / Containers
- **Post card** (in a forum feed and wherever posts are listed):
  - a header row with the avatar, the author's name and Pro badge on one line, and the forum chip and relative time below;
  - then the title (card title), then a 3-line preview clamp of the content;
  - then an action row: like count with a heart icon, comment count with a chat icon (only if the view model has it), and "Read" at the right;
  - the whole card is the link, so keep it one `<a>` or use a stretched link.
- **Forum card:**
  - a 48px rounded tile in the forum's hue with the forum's first letter;
  - the name (card title), a 2-line description and "by {creator}" with the Pro badge.
- **Post page:**
  - the post is one large card: the header row as above, the title in `title` type, the full content in body type, and a like button (a quiet pill that turns ember-tint with an ember-bright heart when liked);
  - Report and Edit/Delete are quiet actions in a "⋯" dropdown at the top right of the card (Bootstrap Icons `three-dots`);
  - comments follow as a thread: avatar, then a `surface-sunk` bubble with the name, meta and comment text;
  - the add-comment form sits under the thread as one input row with a send button.
- **Empty states:** a centred block with a 40px Bootstrap icon in `ink-muted`, one line saying what is missing and one primary action if the user can fix it ("No posts yet. Start the conversation." → Create post).

### Inputs / Fields
- White, a `line` border, 14px radius, 44px minimum height.
- Focus: an ember border plus a 3px ember-tint ring.
- The label sits above the field (no floating labels), and helper or counter text sits below it in meta type.
- Validation messages are `danger` meta text with an icon. The character counters from `post-form.js` sit at the right under the field.

### Navigation
- Top bar links are ink, in meta weight 600. The active link is ember text with a 2px ember underline 6px below it, and the hover state is an ember-tint pill.
- The Moderation area has a **tab strip** under the page title: Forums, Reports, Rules, Users and Argus panel, as underline tabs. That way moderators move between queues without returning to the top bar.

### Agora Pro badge
- A gold pill reading "Pro" with a Bootstrap Icons `patch-check-fill` icon before it. It keeps `title` and `aria-label` "Verified Pro member".
- It follows the name it belongs to, with 4px between them.

### Maintenance banner
- The full-width `warning-tint` strip under the top bar, with the icon, the message and nothing else.
- It keeps `#maintenance-banner`, `hidden` and `[data-maintenance-message]`.

### Toasts
- Top right. A white card with a 14px radius and the strong shadow, a 24px icon in the toast's colour (success teal, danger red, warning gold), and the message in ink.
- No solid coloured fills.
- This means editing how `notifications.js` builds the toast: the same container and the same data, a new structure and classes.

### Moderation area
- The same tokens, denser: tables with a `surface` background, a `line` header rule, 12px cell padding, meta-size headers in ink weight 600, and a 4% ember row hover.
- Each queue row ends with its actions (Approve as primary, Reject or Ban as danger).
- Queue counts show as a small ember pill next to the tab label. That is the live count `notifications.js` refreshes.
- The Argus panel shows Argus's health event history and AI insights:
  - health status is a word plus a coloured dot;
  - insights are cards with a severity chip (Info teal, Warning gold, Critical danger).

### Home page
- The view has no model, so the home page is a static welcome:
  - a display headline (something like "Find your people. Start the conversation."), one line of body text, and two buttons: Browse forums (primary) and Register or Create a forum (secondary);
  - then a 3-up row of short explainers (Forums, Rules, Agora Pro), each with an icon and a link.
- No fake feed, no stock photos.

## Do's and Don'ts

### Do:
- Show who and where on every post (avatar, name, Pro, forum chip) before anything else.
- Keep reading columns at 720px and let the ground breathe around them.
- Use the forum's hue consistently on its chip, tile and header band.
- Design the empty, pending, rejected, banned, maintenance and access-denied states as properly as the happy path.
- Restyle forms in place: same fields, names, validation and counters.

### Don't:
- Don't put posts in a multi-column grid or a table outside Moderation.
- Don't use more than one filled ember button per screen.
- Don't use emoji or Unicode symbols as icons.
- Don't use eyebrow or kicker labels above headings, gradient text, glassmorphism, or a coloured bar down one side of a card.
- Don't change any controller, service, view model or form contract to make a design work.
