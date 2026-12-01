# EnjoyEveryday – Premium Scandinavian SaaS Design System Proposal
**Target Application**: `src/EnjoyEveryday.Daycare.Web`  
**Initiative**: Premium UI/UX Modernization (Phase 0 Proposal)  
**Date**: November 2026

---

## 1. Aesthetic Philosophy & Visual Identity

The modernized design system embodies **Scandinavian Nature-Inspired Premium SaaS** crafted specifically for daycare management:
- **Calm, Organic, Premium**: Soft natural ivory surfaces, warm timber accents, muted sage vegetation tones, and gentle earthen borders.
- **Warm & Child-Centred**: Playful yet restrained touches (rounded corners, soft pastel tag backgrounds, friendly micro-typography, crisp icons) without resembling an unorganized toy app.
- **Professional SaaS Precision**: Crisp data hierarchy, high legibility, accessible contrast (WCAG AA compliant), consistent 8px/4px spacing system, and refined hover/focus elevations.

---

## 2. Color Palette & Semantic Tokens

### 2.1 Core Base & Surfaces
| Token Name | Value | Purpose |
|:---|:---|:---|
| `--ee-bg` | `#f7f8f5` (Warm Ivory Canvas) | Overall viewport background |
| `--ee-surface` | `#ffffff` (Pure Crisp White) | Primary elevated cards, data panels, modals |
| `--ee-surface-soft` | `#f2f4ef` (Subtle Sage-Ivory) | Card headers, table stripes, inner panels, tag pills |
| `--ee-surface-warm` | `#fdfaf4` (Warm Linen Sand) | Special highlight containers, child story cards |
| `--ee-border` | `#e2e6de` (Warm Slate Line) | Standard card and separator borders |
| `--ee-border-subtle` | `#edf0ea` (Whisper Border) | Subtle inner dividers, grid lines |

### 2.2 Brand & Forest Palette
| Token Name | Value | Purpose |
|:---|:---|:---|
| `--ee-primary` | `#557c6c` (Signature Sage Green) | Active highlights, primary icons, key accents |
| `--ee-primary-dark` | `#263c35` (Deep Nordic Forest) | Primary buttons, deep headings, strong branding |
| `--ee-primary-deep` | `#3e6253` (Mid Forest Pine) | Button hovers, active navigation markers |
| `--ee-primary-light` | `#eaf1ed` (Sage Mist) | Selected item backgrounds, avatar backgrounds |
| `--ee-text-main` | `#24332c` (Deep Forest Charcoal) | Primary reading text, card titles, table headers |
| `--ee-text-muted` | `#637269` (Muted Lichen Grey) | Subtitles, labels, timestamps, metadata |
| `--ee-text-light` | `#8b9790` (Soft Slate) | Watermark hints, disabled labels |

### 2.3 Semantic Module Accent Identities
To remove monotony and give each module a recognizable personality:
| Module | Accent Colors | Meaning & Use |
|:---|:---|:---|
| **Organization Dashboard** | Forest (`#263c35`) & Sage (`#557c6c`) | Executive stability, whole-school rhythm |
| **Experience Planning** | Sage (`#557c6c`) & Soft Lavender (`#9575cd` / `#f3effa`) | Creativity, rhythm, calm structured learning |
| **Attendance & Gates** | Soft Blue (`#4a7b9d` / `#eaf2f8`) & Sage | Verification, trust, clock-in clarity |
| **Admissions & Pipeline** | Terracotta Sand (`#c97a56` / `#fcf3ee`) | Welcoming, family intake, warmth |
| **Children & Journey** | Nature Green (`#438965` / `#edf7f1`) & Mint | Growth, milestones, observations |
| **Daily Care (Meals/Naps)** | Warm Honey Sand (`#b8860b` / `#fdf8ea`) | Warm daily routines, comfort |
| **Safety & Medical** | Crimson Alert (`#c53030` / `#fff5f5`) | Allergy & medical urgency |
| **Finance & Billing** | Muted Gold Olive (`#7d6b38` / `#f9f6ee`) | Invoicing, payments, subscriptions |

---

## 3. Typography & Sizing Hierarchy

- **Font Family**: `"Roboto", -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif`
  - Already loaded globally in `App.razor` and configured with weights 300, 400, 500, 700, 900.
- **Hierarchy Scale**:
  - `Hero Title / H1`: `28px - 32px`, font-weight `800`, letter-spacing `-0.6px`, line-height `1.2`
  - `Section Title / H2`: `20px - 22px`, font-weight `750`, letter-spacing `-0.3px`
  - `Card Header / H3`: `15px - 16px`, font-weight `700`, letter-spacing `-0.2px`
  - `Body Regular`: `13px - 14px`, font-weight `400` / `500`, line-height `1.5`
  - `Metadata / Subtitle`: `12px - 12.5px`, font-weight `500`, color `var(--ee-text-muted)`
  - `Micro Tag / Eyebrow`: `10px - 11px`, font-weight `800`, letter-spacing `0.8px`, uppercase

---

## 4. Elevation, Radii & Depth System

- **Border Radii**:
  - Cards & Panels: `14px` (natural softened rectangle replacing harsh 0px)
  - Buttons & Inputs: `8px`
  - Small Badges & Chips: `6px`
  - Circular Avatars & Icon Dots: `50%` or `10px`
- **Natural Light Shadows**:
  - `--ee-shadow-sm`: `0 2px 8px rgba(36, 51, 44, 0.04)`
  - `--ee-shadow-md`: `0 6px 20px rgba(36, 51, 44, 0.06)`
  - `--ee-shadow-lg`: `0 12px 32px rgba(36, 51, 44, 0.09)`
  - `--ee-shadow-hover`: `0 8px 26px rgba(36, 51, 44, 0.08), 0 1px 3px rgba(36, 51, 44, 0.04)`

---

## 5. Component Modernization Patterns

### 5.1 Buttons
- **Primary**: Background `#263c35`, color `#ffffff`, border `none`, border-radius `8px`, font-weight `700`, transition `all 0.15s ease`. Hover: `#1e302a`, translateY(-1px), shadow.
- **Secondary**: Background `#ffffff`, color `#24332c`, border `1px solid var(--ee-border)`, border-radius `8px`, font-weight `650`. Hover: `#f7f8f5`, border-color `#cfd6cb`.
- **Soft Accent Button**: Background `var(--ee-primary-light)`, color `var(--ee-primary-dark)`, border `1px solid #d0e0d6`.

### 5.2 KPI & Snapshot Cards
- Soft dual-tone background with a subtle colored micro-accent pill or top bar.
- Refined metric typography: primary count in large `26px` font-weight `800`, denominator in `15px` muted slate.
- Icon enclosed in a soft-tint circular or rounded badge (`36px` x `36px`).
- Hover lift effect (`translateY(-2px)` + `--ee-shadow-hover`).

### 5.3 Sidebar Navigation (`NavMenu.razor`)
- Left accent indicator bar (3px vertical sage/forest highlight) on active navigation items.
- Modernized search pill with subtle shortcut indicator `Ctrl K`.
- Clean section dividers with soft uppercase typography.
- Refined role-badge and organization selector in the top branding section.

### 5.4 Calendar Experience Chips (`ExperiencePlanning.razor`)
- Distinct domain accent colors (left border accent + soft tinted background):
  - **Sensory & Nature**: Sage & Forest (`#557c6c`)
  - **Creative Arts**: Warm Coral / Terracotta (`#d97757`)
  - **STEM & Discovery**: Soft Blue (`#3b7b9e`)
  - **Movement & Motor**: Warm Amber / Gold (`#b8860b`)
  - **Social & Emotional**: Soft Lavender (`#845ec2`)
- Clean event chip with activity title, time pill, material kit indicator, and status badge.
- Interactive day cells with subtle hover highlight and smooth "Add" action trigger.
