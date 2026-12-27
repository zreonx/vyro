# Design System

VYRO pairs its coral-crimson layered play mark with a calm, minimalist, content-focused Material 3 interface supporting **Light**, **Dark**, and **System** themes.

## Color Tokens

### Light Theme
| Token | Hex | Purpose |
|---|---|---|
| `background` | `#FAFAFA` | Primary screen canvas |
| `surface` | `#FFFFFF` | Cards, bars, sheets |
| `surfaceVariant` | `#F3F4F6` | Subtle wells, chips, skeletons |
| `onBackground` / `onSurface` | `#111318` | Primary text & icons |
| `textSecondary` | `#5F6673` | Metadata, captions, subtitles |
| `border` | `#E5E7EB` | 1dp hairline dividers & card outlines |
| `primary` | `#E0283B` | Single brand accent (>= 4.5:1 with `#FFFFFF`) |
| `success` | `#15803D` | Healthy / verified statuses |
| `warning` | `#B45309` | Processing / degraded statuses |
| `error` | `#DC2626` | Errors / destructive actions |

### Dark Theme
| Token | Hex | Purpose |
|---|---|---|
| `background` | `#0E0F12` | Primary dark canvas |
| `surface` | `#151618` | Matches VYRO icon squircle surface |
| `surfaceVariant` | `#1E2025` | Chips, skeletons, subtle elevated wells |
| `onBackground` / `onSurface` | `#F5F6F8` | Primary text & icons |
| `textSecondary` | `#9CA3AF` | Metadata, captions, subtitles |
| `border` | `#262930` | 1dp hairline dividers & card outlines |
| `primary` | `#FA3F47` | Brand accent legible on dark surfaces |
| `success` | `#4ADE80` | Healthy / verified statuses |
| `warning` | `#FBBF24` | Processing / degraded statuses |
| `error` | `#F87171` | Errors / destructive actions |

## Typography Scale

Clean sans-serif hierarchy with restrained weights (Regular, Medium, SemiBold, Bold):
- `displayMedium`: 32sp / 38sp, Bold (hero counters)
- `headlineSmall`: 22sp / 28sp, SemiBold (screen titles)
- `titleMedium`: 17sp / 24sp, SemiBold (card & modal titles)
- `bodyLarge`: 16sp / 24sp, Regular (primary readable content)
- `bodyMedium`: 14sp / 21sp, Regular (descriptions, metadata)
- `labelLarge`: 13sp / 18sp, SemiBold (buttons, chips, tabs)
- `labelSmall`: 11sp / 16sp, Medium (timestamps, captions, nav labels)

## Spacing & Shape Scale

- **Spacing:** `4dp` (`xs`), `8dp` (`sm`), `12dp` (`md`), `16dp` (`lg`), `20dp` (`xl`), `24dp` (`xxl`), `32dp` (`xxxl`).
- **Screen horizontal padding:** `16dp`.
- **Corner radii:** `8dp` (`sm`), `12dp` (`md`), `16dp` (`lg`), `999dp` (`full` pills & avatars).
- **Elevation:** Flat surfaces differentiated by tone and 1dp hairline borders rather than drop shadows.

## Core Rules
- Never hardcode hex colors inside feature screens.
- Reserve gradients exclusively for the VYRO brand mark.
- Never communicate status by color alone — always pair with icons/text.
