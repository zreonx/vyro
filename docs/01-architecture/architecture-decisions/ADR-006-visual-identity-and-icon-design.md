# ADR-006: Visual Identity and Icon Design

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
VYRO requires a distinct, recognizable brand mark copied faithfully from the approved reference icon image (`assets/brand/vyro-icon-reference.png`).

## Decision
Adopt the layered rounded hollow play-triangle squircle design with its exact sampled palette:

| Element | Sampled Hex | Usage |
|---|---|---|
| Dark squircle bevel edge | `#000000` | Subtle outer depth on full squircle icon |
| Squircle surface top-left | `#151618` (highlight `#191A1E`) | App icon background & dark theme elevated surface |
| Squircle surface bottom-right | `#141318` | App icon background gradient stop |
| Inner triangle cutout | `#151419` | Cutout matching squircle surface via `evenOdd` fill |
| Play ring gradient start | `#FB5B4C` (warm highlight `#FF6747`) | Upper-left curve of primary play ring |
| Play ring gradient mid | `#F84649` | Mid-body of primary play ring |
| Play ring gradient end | `#FA2F43` | Lower-right corner of primary play ring |
| Tucked lower under-wing | `#EC1139` | Folded crimson layer beneath bottom-left curve |

### Brand Assets
- `assets/brand/vyro-icon-reference.png` — Exact copy of the uploaded reference icon.
- `assets/brand/vyro-icon.svg` — Scalable 512×512 full squircle icon.
- `assets/brand/vyro-mark.svg` — Scalable transparent logo mark.
- `vyro-android/core/designsystem/src/main/res/drawable/ic_vyro_brand_mark.xml` — In-app Android vector mark.
- `vyro-android/app/src/main/res/mipmap-anydpi-v26/ic_launcher*.xml` + `ic_launcher_background.xml` + `ic_launcher_foreground.xml` + `ic_launcher_monochrome.xml` — Adaptive & Android 13+ monochrome launcher icons with foreground paths strictly inside the 108×108 safe zone (`22..86`).

### UI Color Restraint
Per the minimalist UI guidelines, gradients remain strictly confined to the brand mark. General UI uses a single calibrated crimson accent (`#E0283B` light theme for ≥4.5:1 white-text contrast, `#FA3F47` dark theme) over calm neutral surfaces.

## Consequences
- Strong, cohesive brand recognition across launcher, splash, and in-app chrome without visual clutter.
