# ADR-005: Ad-Free and Privacy-First Policy

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
VYRO's core differentiator is an independent, distraction-free watching experience without advertising interruptions or invasive tracking.

## Decision
Prohibit all advertising formats (video, banner, interstitial, sponsored interruptions), ad SDKs, and third-party ad trackers in both Android and backend codebases. Restrict telemetry to minimal structured operational logs and anonymized performance/error diagnostics without PII.

## Consequences
- Smaller Android APK size, faster startup, and lower battery/network usage.
- Future sustainability options must be non-advertising (e.g., optional memberships or creator support).
