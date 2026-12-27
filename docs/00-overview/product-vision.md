# Product Vision

## Mission

VYRO is an independent video-sharing and streaming platform built for viewers and creators who want a fast, calm, modern watching experience with **zero advertising interruptions**.

## What VYRO Is

- A native Android-first video platform backed by an independent ASP.NET Core 10 API.
- Self-owned upload, transcoding, object storage, and adaptive HLS streaming infrastructure.
- Privacy-respecting: no ad networks, no behavioral ad tracking, minimal operational telemetry.
- Creator-friendly: channels, resumable uploads, metadata editing, thumbnails, visibility controls, and audience engagement.

## What VYRO Is Not

- Not a YouTube frontend wrapper, scraper, downloader, or unofficial API client.
- Not a hybrid WebView, React Native, Flutter, or Tauri shell.
- Not an ad-supported monetization platform (no pre-roll, mid-roll, banner, or interstitial ads).

## Platform Phases

1. **Android Application (Phase 1+):** Native Kotlin + Jetpack Compose + Material 3 + Media3.
2. **Backend Platform (Phase 1+):** ASP.NET Core 10 modular monolith + PostgreSQL + Redis + S3-compatible storage + FFmpeg HLS workers.
3. **Future Clients (Post-Phase 8):** Web, Desktop, iOS, and Smart TV consuming the same versioned `/api/v1` API.
