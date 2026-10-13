# Figma prompts for SmartLiving screens

Use these prompts in Figma (Make / First Draft) or in any AI design tool, then let Claude Code read the frame through
the Figma MCP server (`.mcp.json`) and build it in `Client/apps/admin-web/src/features/<module>/presentation`.

## 1. Global context (paste first, once per file)

```
Design a web portal "SmartLiving" for managing rental mini-houses in Vietnam. Users: property owner, resident,
technician, local service provider, administrator. Desktop-first admin portal (1440px) that also works at 768px and 390px.

Visual style: clean, calm, friendly. Light background #F8FBF9, white cards with 18px radius and a soft shadow,
1px borders #E1E9E6, muted text #60758A, headings #123B35.
Primary deep emerald #126B57 (hover #0E5A49), secondary fresh green #20B982, soft green #E5F4EC / #DDF3E9,
accents blue #55AEE8 and orange #F4A261. Danger red for errors, amber for warnings.
Font: Plus Jakarta Sans. Spacing on an 8px grid. Icons: outline style, 20px.

Shared layout: left sidebar (grouped menu: Account, Property, Billing, Operations, External), top bar with search,
notification bell and avatar menu, breadcrumb, page title with a one-line description, content area.
Every screen needs these states: loading skeleton, empty state with a call to action, error banner, and form validation.
Build reusable components: buttons (primary, secondary, ghost, danger), inputs, selects, tables with pagination,
status badges, modals, drawers, toasts, tabs, stat cards.
```

## 2. Template for one page

```
Create the full page "<Page name>" (<feature code>) for <role>.
Goal: <what the user achieves in one sentence>.
Sections: <header with actions> / <filters> / <main content: table or cards or form> / <side panel or footer>.
Data shown: <fields>.
Actions: <create, edit, delete, export...>, each with a confirmation or success message.
States to include: loading, empty, error, and <role/permission-specific state>.
Provide desktop (1440) and mobile (390) frames. Reuse the shared components and colors.
```

## 3. Ready prompts

**Login / Register / Forgot password (FE-01)**
```
Create the authentication screens: Login, Register (full name, email, phone, role selector Owner / Resident / Provider,
password with strength hint, confirm password), Verify email (6-box OTP input, 5-minute timer, "Resend code in 60s"),
Forgot password (email), OTP popup, Reset password (new + confirm), and a "Too many failed attempts, try again in 15 minutes"
locked state. Split layout: form on the left, green illustration of a building on the right. Mobile: single column.
```

**Maintenance board for the owner (FE-10..14)**
```
Create "Maintenance requests" for the property owner: stat cards (Pending, In progress, Completed this month),
filters (Mini-House, priority, status, date), a kanban board with columns Pending / Assigned / In progress / Completed,
request cards (request no, title, room, priority badge, age), and a right-side detail drawer with a timeline
(who did what and when), photos, and the actions Assign technician, Reassign, Cancel assignment.
Include the assign-technician modal (technician list with availability, scheduled time, note).
```

**Nearby services for the resident (FE-15/16)**
```
Create "Nearby services" for the resident: a map on the right with markers, on the left a search box, a category chips
row, a radius selector (500 m, 1 km, 2 km, 5 km), and a list of service cards (name, category, distance, opening hours,
Call button). Include the service detail panel and the no-results state.
```

**Provider profile and services (FE-17/18)**
```
Create the local service provider area: profile form (business name, address with map pin, contact, opening hours) with a
status badge Draft / Pending review / Approved / Rejected and a Submit for review button; a services table with
Publish / Unpublish toggles; a create-service form with images; and an administrator review screen with Approve / Reject
(with a required reason).
```

## 4. After the design exists

Ask Claude Code: "Read this Figma frame <link> and build it in `features/<module>/presentation`, using the Tailwind tokens
in `tailwind.config.js` and the existing components. Do not change API code." Keep each frame small (one page per request)
so the generated code stays reviewable.
