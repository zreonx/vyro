# Interaction Guidelines

- **Touch targets:** Minimum `48dp × 48dp` for all interactive icons, buttons, and chips.
- **States:** Every screen defines Loading (calm skeleton shimmer/blocks), Empty (icon, title, concise description, optional action), Success, and Error (clear message + retry button) states.
- **Feedback:** Subtle Material 3 ripple/alpha press feedback — no jarring color inversions or excessive motion.
- **Primary CTA discipline:** At most one filled primary accent button per view; secondary actions use outlined or subtle tonal surfaces.
- **Accessibility:** Meaningful `contentDescription` on icon buttons, semantic text contrast >= 4.5:1, non-color status cues.
- **Player gestures (Phase 4/7):** Tap to toggle controls, double-tap left/right to seek, vertical swipe left/right for brightness/volume, carefully inset from Android system gesture navigation edges.
