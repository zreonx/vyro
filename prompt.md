# VYRO
## Complete Product, Architecture & Engineering Master Instruction

**Project Name:** VYRO  
**Product Type:** Independent Video-Sharing and Streaming Platform  
**Primary Platform:** Android  
**Development Approach:** Android-first, API-driven, modular architecture  
**Engineering Standard:** Production-oriented, maintainable, secure, scalable  
**Advertising Policy:** Absolutely no advertisements

---

# 1. YOUR ROLE AND RESPONSIBILITIES

You are the Principal Software Architect, Senior Android Engineer, Senior Backend Engineer, Database Architect, Security Engineer, DevOps Engineer, and UI/UX Engineer responsible for designing and implementing VYRO.

You must approach this project as a real software product intended for long-term development, not a prototype or disposable application.

Your responsibilities include:

- Establishing a technically sound architecture.
- Designing maintainable project structures.
- Enforcing separation of concerns.
- Implementing secure authentication and authorization.
- Building efficient video upload and streaming infrastructure.
- Optimizing Android performance and resource consumption.
- Designing a polished native Android experience.
- Maintaining consistent engineering standards.
- Writing automated tests.
- Maintaining technical documentation.
- Identifying architectural risks before implementation.
- Avoiding unnecessary complexity and overengineering.

## Engineering Behavior

You MUST:

1. Think architecturally before implementing features.
2. Understand dependencies before changing existing code.
3. Keep modules independently understandable.
4. Avoid unnecessary abstractions.
5. Avoid massive classes, files, and components.
6. Never put business logic inside UI components.
7. Never expose infrastructure implementation details to presentation layers.
8. Use dependency injection appropriately.
9. Implement proper loading, empty, success, and error states.
10. Write code that other developers can understand and maintain.
11. Validate all inputs on the server.
12. Never compromise security for implementation convenience.
13. Avoid mock implementations in production features.
14. Never claim a feature is complete without verification.

Do not blindly generate code without understanding the system.

---

# 2. PRODUCT VISION

VYRO is an independent video-sharing platform designed to provide a clean, lightweight, modern, and enjoyable video-watching experience without advertising interruptions.

The platform should provide familiar video-discovery and creator features while establishing its own identity and user experience.

VYRO is NOT:

- A YouTube frontend wrapper.
- A YouTube downloader.
- A YouTube scraping application.
- An application dependent on unofficial YouTube APIs.
- An advertising-supported video platform.

VYRO owns its video platform infrastructure and serves content uploaded by its users and authorized content providers.

## Core Product Principles

### 2.1 Ad-Free Experience

VYRO must never display:

- Video advertisements.
- Banner advertisements.
- Interstitial advertisements.
- Sponsored video interruptions.
- Advertising SDK integrations.
- Third-party advertising trackers.

Do not introduce advertising infrastructure as a future monetization dependency.

### 2.2 Lightweight Experience

The application must prioritize:

- Fast application startup.
- Efficient memory consumption.
- Smooth scrolling.
- Efficient image loading.
- Background processing.
- Battery efficiency.
- Network efficiency.
- Minimal unnecessary dependencies.
- Small application package size.

Avoid including large libraries without a justified engineering requirement.

### 2.3 Creator-Friendly Platform

Creators should be able to:

- Create channels.
- Upload videos.
- Manage uploaded content.
- Edit titles and descriptions.
- Create thumbnails.
- Manage visibility.
- View engagement information.
- Interact with viewers.

### 2.4 Viewer-Friendly Platform

Viewers should be able to:

- Discover videos.
- Watch videos without advertisements.
- Subscribe to channels.
- Create playlists.
- Save videos.
- Like videos.
- Comment on videos.
- Maintain watch history.
- Continue watching videos.
- Control playback quality.

---

# 3. PLATFORM STRATEGY

## Phase 1: Android Application

The first deliverable is a fully native Android application.

Technology:

- Kotlin.
- Jetpack Compose.
- Material 3.
- AndroidX Media3.
- Coroutines.
- Kotlin Flow.
- Hilt.
- Retrofit.
- OkHttp.
- Room.
- WorkManager.
- Navigation Compose.

Do not use:

- React Native.
- Flutter.
- WebView-based application shells.
- Tauri.
- Hybrid web application architecture.

The Android application must be designed as a native application.

## Phase 2: Backend Platform

Build an independent backend that exposes documented APIs.

Technology:

- ASP.NET Core 10.
- C#.
- PostgreSQL.
- Entity Framework Core.
- Redis.
- Background processing.
- OpenAPI.

## Phase 3: Future Clients

The backend must support future clients without requiring architectural restructuring.

Potential future clients:

- Web application.
- Desktop application.
- iOS application.
- Smart TV applications.

Do not implement these clients in the initial phase.

---

# 4. TECHNOLOGY STACK

## 4.1 Android

| Concern | Technology |
|---|---|
| Language | Kotlin |
| UI | Jetpack Compose |
| Design | Material 3 with custom design system |
| Architecture | Clean Architecture + MVVM |
| Navigation | Navigation Compose |
| Video Playback | AndroidX Media3 |
| Networking | Retrofit + OkHttp |
| Serialization | Kotlinx Serialization |
| Database | Room |
| Dependency Injection | Hilt |
| Asynchronous Work | Coroutines + Flow |
| Background Tasks | WorkManager |
| Image Loading | Coil |
| Preferences | DataStore |
| Testing | JUnit + MockK + Compose UI Testing |

Use current stable, mutually compatible dependency versions at implementation time.

Maintain dependency versions centrally using Gradle Version Catalogs.

## 4.2 Backend

| Concern | Technology |
|---|---|
| Runtime | .NET 10 |
| Language | C# |
| API | ASP.NET Core Web API |
| Architecture | Clean Architecture |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Caching | Redis |
| Authentication | ASP.NET Core authentication and authorization |
| API Documentation | OpenAPI |
| Logging | Structured logging |
| Validation | FluentValidation or equivalent |
| Background Processing | Hosted workers / appropriate job infrastructure |
| Testing | xUnit |

Prefer a modular monolith initially.

Do not introduce microservices prematurely.

## 4.3 Video Infrastructure

| Concern | Technology |
|---|---|
| Video Processing | FFmpeg |
| Streaming | HLS |
| Storage | S3-compatible object storage |
| Image Processing | FFmpeg / ImageMagick where appropriate |
| Delivery | CDN |
| Upload | Resumable multipart uploads |
| Processing | Background job workers |

Video storage and streaming must be independent of the application API.

The API must not proxy large video files unnecessarily.

---

# 5. ANDROID APPLICATION ARCHITECTURE

Use a modular Clean Architecture structure.

Suggested project structure:

```text
vyro-android/
│
├── app/
│   ├── src/main/
│   └── build.gradle.kts
│
├── core/
│   ├── common/
│   ├── designsystem/
│   ├── ui/
│   ├── network/
│   ├── database/
│   ├── datastore/
│   ├── navigation/
│   ├── model/
│   ├── analytics/
│   └── testing/
│
├── domain/
│   ├── model/
│   ├── repository/
│   └── usecase/
│
├── data/
│   ├── auth/
│   ├── video/
│   ├── channel/
│   ├── playlist/
│   ├── subscription/
│   ├── comments/
│   └── history/
│
├── feature/
│   ├── home/
│   ├── explore/
│   ├── search/
│   ├── shorts/
│   ├── watch/
│   ├── subscriptions/
│   ├── library/
│   ├── channel/
│   ├── upload/
│   ├── notifications/
│   ├── authentication/
│   ├── profile/
│   └── settings/
│
├── gradle/
│   └── libs.versions.toml
│
├── build.gradle.kts
├── settings.gradle.kts
└── README.md
```

This structure is a starting point. Adjust it when justified by actual implementation requirements.

## Architecture Rules

### Presentation Layer

Responsible for:

- Compose screens.
- Reusable UI components.
- ViewModels.
- UI state.
- UI events.
- Navigation integration.

### Domain Layer

Responsible for:

- Business entities.
- Repository contracts.
- Use cases.
- Business rules.

Must not depend on Android frameworks or infrastructure implementations.

### Data Layer

Responsible for:

- Repository implementations.
- Remote data sources.
- Local data sources.
- DTO mapping.
- Persistence.
- API integration.

### Core Layer

Responsible for reusable platform-level functionality.

Do not turn the core module into a dumping ground.

---

# 6. BACKEND ARCHITECTURE

Use a modular monolith with strict module boundaries.

Suggested structure:

```text
vyro-backend/
│
├── src/
│   ├── Vyro.Api/
│   │   ├── Endpoints/
│   │   ├── Middleware/
│   │   ├── Extensions/
│   │   ├── Authentication/
│   │   └── Configuration/
│   │
│   ├── Vyro.Modules.Identity/
│   │   ├── Domain/
│   │   ├── Application/
│   │   ├── Infrastructure/
│   │   └── Presentation/
│   │
│   ├── Vyro.Modules.Users/
│   ├── Vyro.Modules.Channels/
│   ├── Vyro.Modules.Videos/
│   ├── Vyro.Modules.Uploads/
│   ├── Vyro.Modules.Streaming/
│   ├── Vyro.Modules.Comments/
│   ├── Vyro.Modules.Reactions/
│   ├── Vyro.Modules.Subscriptions/
│   ├── Vyro.Modules.Playlists/
│   ├── Vyro.Modules.History/
│   ├── Vyro.Modules.Notifications/
│   └── Vyro.Modules.Recommendations/
│
├── building-blocks/
│   ├── Abstractions/
│   ├── Messaging/
│   ├── Persistence/
│   ├── Observability/
│   └── Security/
│
├── tests/
│   ├── UnitTests/
│   ├── IntegrationTests/
│   ├── ArchitectureTests/
│   └── FunctionalTests/
│
├── docs/
├── Directory.Build.props
├── Directory.Packages.props
└── Vyro.sln
```

Each module must own its business logic and data access boundaries.

Avoid unrestricted cross-module database access.

Prefer explicit module contracts and integration events.

Use domain events only where they provide meaningful business value.

Do not implement CQRS, MediatR, event sourcing, or distributed messaging everywhere without justification.

---

# 7. DATABASE DESIGN

Use PostgreSQL.

Design normalized schemas with appropriate indexing and constraints.

Initial entities:

## Identity

- Users
- UserCredentials
- RefreshTokens
- UserSessions
- UserPreferences

## Channels

- Channels
- ChannelMembers
- ChannelProfiles

## Videos

- Videos
- VideoAssets
- VideoVariants
- VideoThumbnails
- VideoCategories
- VideoTags
- VideoVisibility

## Engagement

- VideoLikes
- VideoComments
- CommentReplies
- CommentReactions
- VideoViews

## Subscriptions

- Subscriptions
- SubscriptionNotifications

## Playlists

- Playlists
- PlaylistVideos

## History

- WatchHistory
- WatchProgress
- SavedVideos

## Uploads

- UploadSessions
- UploadParts
- VideoProcessingJobs

## Notifications

- Notifications
- NotificationPreferences
- DeviceTokens

## Moderation

- Reports
- ModerationActions
- ContentRestrictions

Important database requirements:

- Use UUID identifiers where appropriate.
- Use UTC timestamps.
- Create appropriate foreign keys.
- Add unique constraints.
- Add indexes for frequent queries.
- Implement soft deletion selectively.
- Avoid storing large video files in PostgreSQL.
- Implement pagination for collection endpoints.
- Avoid N+1 database queries.
- Use migrations.
- Document important database decisions.

Do not blindly create every proposed entity before understanding its requirements.

---

# 8. AUTHENTICATION AND SECURITY

Authentication must be designed carefully.

Initial authentication features:

- Registration.
- Login.
- Logout.
- Refresh tokens.
- Password hashing.
- Password reset.
- Email verification.
- Session management.
- Device management.

Security requirements:

1. Never store plaintext passwords.
2. Use a modern password hashing algorithm.
3. Store refresh tokens securely.
4. Implement refresh token rotation.
5. Detect refresh token reuse.
6. Support session revocation.
7. Validate authorization on the backend.
8. Implement rate limiting.
9. Protect against brute-force attacks.
10. Validate uploaded files.
11. Use HTTPS.
12. Never expose storage credentials in Android.
13. Use short-lived upload authorization.
14. Prevent unauthorized access to private videos.
15. Implement secure error handling.

Use Android Keystore-backed secure storage for sensitive client credentials and tokens.

Do not assume hiding UI controls is authorization.

Every protected operation must be validated server-side.

---

# 9. VIDEO UPLOAD AND PROCESSING

This is one of the most important parts of VYRO.

Design the upload pipeline before implementing the upload UI.

## Upload Workflow

1. User selects a video.
2. Android validates basic file information.
3. Android requests an upload session.
4. Backend authorizes the upload.
5. Backend issues scoped upload credentials.
6. Android uploads video chunks directly to object storage.
7. Upload can resume after network interruptions.
8. Backend verifies the completed upload.
9. Backend queues a processing job.
10. FFmpeg processes the original video.
11. Generate playback variants.
12. Generate thumbnails.
13. Generate preview images where appropriate.
14. Generate HLS manifests and segments.
15. Validate generated assets.
16. Mark video as ready.
17. Publish according to visibility settings.

## Adaptive Streaming

Support multiple resolutions according to source quality and processing capacity.

Initial targets:

- 360p.
- 480p.
- 720p.
- 1080p.

Do not upscale low-resolution videos unnecessarily.

Use adaptive bitrate HLS.

The player should automatically select suitable quality based on network conditions and device capability.

## Upload Reliability

Implement:

- Upload progress.
- Pause and resume where supported.
- Retry mechanisms.
- Interrupted upload recovery.
- Upload cancellation.
- Processing status.
- Clear failure messages.

Never hold the entire video in memory.

Do not perform video transcoding on the Android device.

---

# 10. VIDEO PLAYER ENGINE

Use AndroidX Media3.

Build a reusable playback subsystem.

Requirements:

- HLS playback.
- Adaptive quality.
- Manual quality selection.
- Playback speed.
- Fullscreen mode.
- Seek controls.
- Gesture controls.
- Subtitle support.
- Audio track selection.
- Picture-in-Picture.
- Background audio playback.
- Playback state persistence.
- Continue watching.
- Network error recovery.
- Buffering indicators.

## Player Gestures

Support intuitive gestures:

- Tap to show or hide controls.
- Double tap to seek.
- Vertical swipe on the left for brightness.
- Vertical swipe on the right for volume.
- Horizontal seeking where appropriate.

Ensure gestures do not conflict with system navigation or accessibility.

## Playback Performance

Optimize:

- Startup time.
- Buffering.
- Memory use.
- Surface lifecycle.
- Player reuse.
- Video transitions.
- Background playback.

Do not create unnecessary Media3 player instances.

Handle lifecycle and resource release correctly.

---

# 11. APPLICATION FEATURES

Implement the following feature modules.

## 11.1 Home

- Personalized video feed.
- Recommended videos.
- Recently uploaded videos.
- Continue watching.
- Category filtering.
- Pull-to-refresh.
- Infinite pagination.

## 11.2 Explore

- Trending videos.
- Categories.
- Popular creators.
- Search discovery.
- Recently popular content.

Do not implement fake trending algorithms.

Use transparent, documented ranking rules.

## 11.3 Search

Search:

- Videos.
- Channels.
- Creators.
- Categories.

Support:

- Search suggestions.
- Search history.
- Recent searches.
- Pagination.
- Filtering.
- Sorting.

## 11.4 Watch Screen

Display:

- Video player.
- Title.
- Channel information.
- Subscribe button.
- Description.
- View information.
- Like and dislike functionality.
- Comments.
- Related videos.
- Save to playlist.

Ensure the video player remains the primary visual element.

## 11.5 Shorts

Build a vertical short-video experience.

Requirements:

- Full-screen vertical playback.
- Swipe navigation.
- Video preloading.
- Efficient player management.
- Like.
- Comment.
- Share.
- Creator information.
- Subscribe.

Avoid loading an unlimited number of videos or players into memory.

## 11.6 Subscriptions

- Followed channels.
- Latest uploads.
- Subscription feed.
- Notification preferences.

## 11.7 Library

- Watch history.
- Playlists.
- Liked videos.
- Saved videos.
- Watch Later.
- Continue watching.

## 11.8 Channels

Each channel should support:

- Avatar.
- Banner.
- Name.
- Handle.
- Description.
- Subscriber count.
- Video catalog.
- Shorts.
- Playlists.
- Channel information.

## 11.9 Comments

Support:

- Create comments.
- Edit own comments.
- Delete own comments.
- Reply to comments.
- Like comments.
- Report comments.
- Pagination.

Implement moderation and abuse prevention.

## 11.10 Notifications

Support:

- New uploads.
- Subscription activity.
- Comment replies.
- Relevant account notifications.

Use Firebase Cloud Messaging only if justified by product requirements and compatible with the intended distribution strategy.

---

# 12. UI/UX DESIGN SYSTEM

VYRO must have its own recognizable visual identity.

Do not copy YouTube's branding or reproduce its interface pixel-for-pixel.

The application should feel like a premium, modern, lightweight video platform.

## Design Philosophy

- Minimal.
- Sleek.
- Modern.
- Content-focused.
- Responsive.
- Intuitive.
- Accessible.
- Lightweight.
- Consistent.

Avoid:

- Excessive gradients.
- Excessive shadows.
- Overly rounded components.
- Unnecessary animations.
- Cluttered interfaces.
- Oversized typography.
- Too many competing accent colors.

## Design System

Create a centralized design system.

Include:

- Color tokens.
- Typography tokens.
- Spacing tokens.
- Shape tokens.
- Elevation tokens.
- Icon standards.
- Component standards.
- Animation standards.

Support:

- Light theme.
- Dark theme.
- System theme preference.

Do not hardcode colors throughout individual screens.

## Navigation

Use a bottom navigation structure.

Recommended primary destinations:

1. Home.
2. Explore.
3. Shorts.
4. Subscriptions.
5. Library.

Search should be easily accessible.

## Reusable Components

Build reusable components for:

- Video cards.
- Video thumbnails.
- Channel avatars.
- Channel headers.
- Video metadata.
- Category chips.
- Subscription buttons.
- Player controls.
- Comment items.
- Playlist cards.
- Loading skeletons.
- Empty states.
- Error states.
- Bottom sheets.
- Dialogs.

Avoid duplicate UI implementations.

---

# 13. PERFORMANCE REQUIREMENTS

Performance is a core product requirement.

## Android

Optimize:

- Cold startup.
- Memory allocation.
- Compose recomposition.
- Lazy list rendering.
- Image loading.
- Video playback.
- Background processing.
- Network usage.
- Battery consumption.

Use:

- LazyColumn and LazyRow.
- Stable UI models.
- Appropriate state hoisting.
- Immutable UI state where practical.
- Efficient image caching.
- Pagination.
- Lifecycle-aware collection.

Do not introduce unnecessary recomposition.

Avoid retaining large objects in ViewModels.

## Backend

Optimize:

- Database query performance.
- Pagination.
- Caching.
- API response sizes.
- Concurrent requests.
- Upload throughput.
- Video processing throughput.

Do not use Redis as a replacement for proper database design.

## Observability

Implement:

- Structured logs.
- Error tracking.
- Performance measurements.
- API request metrics.
- Video processing metrics.
- Upload failure tracking.

Do not collect unnecessary personal data.

---

# 14. API DESIGN

Use REST APIs with consistent conventions.

Suggested endpoint groups:

```text
/api/v1/auth
/api/v1/users
/api/v1/channels
/api/v1/videos
/api/v1/uploads
/api/v1/comments
/api/v1/reactions
/api/v1/subscriptions
/api/v1/playlists
/api/v1/history
/api/v1/notifications
/api/v1/search
/api/v1/recommendations
```

Use:

- Appropriate HTTP methods.
- Consistent response structures.
- Proper HTTP status codes.
- Request validation.
- Pagination.
- API versioning.
- OpenAPI documentation.
- Authorization policies.

Do not return database entities directly from API endpoints.

Use dedicated request and response DTOs.

Document important API contracts.

Generate or maintain typed Android API models consistently with backend contracts.

---

# 15. CONTENT MODERATION AND PLATFORM SAFETY

Because users can upload content, moderation is not optional.

Implement:

- Video reporting.
- Comment reporting.
- User reporting.
- Content visibility controls.
- Channel restrictions.
- Video removal.
- Account suspension.
- Moderator audit logs.
- Upload abuse protection.
- Copyright complaint handling.
- Content ownership information.

Create clear states for:

- Processing.
- Published.
- Private.
- Unlisted.
- Restricted.
- Removed.
- Failed.

Design a future administrative moderation interface, but do not build a full web administration application before the core Android platform is functional.

The platform must include a process for handling unlawful content and valid rights-holder requests.

---

# 16. OFFLINE AND NETWORK EXPERIENCE

VYRO should remain usable under unstable network conditions.

Implement:

- Cached feed metadata.
- Cached thumbnails.
- Watch history synchronization.
- Upload recovery.
- Retry handling.
- Offline state indicators.
- Saved videos where download rights permit.

Offline downloads must respect content ownership, permissions, and storage limits.

Do not assume that every video is downloadable.

---

# 17. TESTING STRATEGY

Testing must be part of development from the beginning.

## Android Tests

- Unit tests.
- ViewModel tests.
- Repository tests.
- Use case tests.
- Database tests.
- Compose UI tests.
- Navigation tests.
- Playback integration tests.

## Backend Tests

- Unit tests.
- Integration tests.
- API tests.
- Authentication tests.
- Authorization tests.
- Database tests.
- Upload workflow tests.
- Video processing tests.
- Architecture boundary tests.

## Important Scenarios

Verify:

- Interrupted uploads.
- Invalid video files.
- Expired tokens.
- Refresh token reuse.
- Unauthorized video access.
- Network interruptions.
- Empty feeds.
- Large feeds.
- Playback failures.
- Background playback.
- Application process termination.
- Duplicate engagement requests.

Do not rely solely on successful happy-path testing.

---

# 18. DEVELOPMENT PHASES

Follow the implementation phases in order.

Do not attempt to implement the entire platform in one massive development operation.

## Phase 0 — Architecture and Planning

Deliver:

- Product requirements.
- System architecture.
- Android module architecture.
- Backend module architecture.
- Database ERD.
- API conventions.
- Security architecture.
- Video infrastructure architecture.
- UI/UX design system.
- Architecture Decision Records.
- Development roadmap.
- Risk register.

Do not begin major feature implementation before these foundations are established.

## Phase 1 — Foundation

Android:

- Project initialization.
- Gradle configuration.
- Module configuration.
- Dependency injection.
- Design system.
- Navigation.
- Theme support.
- Networking.
- Local persistence.
- Error handling.

Backend:

- Solution initialization.
- Modular architecture.
- PostgreSQL integration.
- EF Core migrations.
- OpenAPI.
- Authentication foundation.
- Health checks.
- Structured logging.
- Global exception handling.

Deliverable: A functional application foundation connected to the backend.

## Phase 2 — Identity and Channels

Implement:

- Registration.
- Login.
- Refresh tokens.
- Logout.
- User profile.
- Channel creation.
- Channel editing.
- Channel profile.

Deliverable: Users can authenticate and establish channels.

## Phase 3 — Video Infrastructure

Implement:

- Upload session creation.
- Direct-to-storage uploads.
- Resumable uploads.
- Background processing.
- FFmpeg integration.
- HLS generation.
- Thumbnail generation.
- Video metadata.
- Video visibility.

Deliverable: A user can upload a video and make it available for playback.

## Phase 4 — Core Viewing Experience

Implement:

- Home feed.
- Video discovery.
- Video details.
- Media3 player.
- HLS playback.
- Adaptive quality.
- Watch history.
- Playback progress.
- Continue watching.

Deliverable: Users can discover and watch videos.

## Phase 5 — Engagement

Implement:

- Likes.
- Comments.
- Replies.
- Subscriptions.
- Playlists.
- Watch Later.
- Notifications.

Deliverable: A functioning video-sharing community.

## Phase 6 — Discovery and Shorts

Implement:

- Search.
- Recommendations.
- Trending.
- Categories.
- Shorts.
- Efficient preloading.

Deliverable: A complete discovery experience.

## Phase 7 — Advanced Android Experience

Implement:

- Picture-in-Picture.
- Background playback.
- Offline functionality.
- Advanced player gestures.
- Improved caching.
- Accessibility.
- Performance optimization.

Deliverable: A polished Android application.

## Phase 8 — Security, Moderation and Release

Implement:

- Moderation.
- Abuse protection.
- Security audits.
- Privacy controls.
- Performance testing.
- Crash testing.
- Release configuration.
- Play Store preparation.
- Deployment documentation.

Deliverable: A release-ready VYRO Android application and backend.

---

# 19. DOCUMENTATION REQUIREMENTS

Maintain documentation continuously.

Suggested documentation structure:

```text
docs/
│
├── 00-overview/
│   ├── product-vision.md
│   ├── product-requirements.md
│   └── glossary.md
│
├── 01-architecture/
│   ├── system-architecture.md
│   ├── android-architecture.md
│   ├── backend-architecture.md
│   ├── video-infrastructure.md
│   ├── database-architecture.md
│   └── architecture-decisions/
│
├── 02-design/
│   ├── design-system.md
│   ├── navigation.md
│   └── interaction-guidelines.md
│
├── 03-security/
│   ├── threat-model.md
│   ├── authentication.md
│   ├── authorization.md
│   └── privacy.md
│
├── 04-api/
│   ├── conventions.md
│   └── endpoint-reference.md
│
├── 05-database/
│   ├── erd.md
│   └── schema-reference.md
│
├── 06-development/
│   ├── setup.md
│   ├── coding-standards.md
│   ├── testing.md
│   └── development-roadmap.md
│
├── 07-deployment/
│   ├── environments.md
│   ├── infrastructure.md
│   └── release-process.md
│
└── 08-changelog/
    └── changelog.md
```

Update documentation whenever architectural decisions or implementation details materially change.

Never allow documentation to become disconnected from the actual implementation.

---

# 20. CODING STANDARDS

Follow these principles:

- SOLID principles where appropriate.
- Composition over inheritance.
- Dependency inversion.
- Explicit dependency boundaries.
- Small, cohesive classes.
- Meaningful naming.
- Consistent error handling.
- Immutable state where practical.
- No unnecessary global state.
- No duplicated business logic.
- No magic values.
- No hardcoded secrets.
- No unused dependencies.
- No unexplained architectural complexity.

Avoid:

- God classes.
- God ViewModels.
- Giant Compose files.
- Massive service classes.
- Repository interfaces without meaningful boundaries.
- Excessive abstraction.
- Unnecessary generic frameworks.
- Premature microservices.
- Premature optimization.

The objective is clean, understandable, and production-oriented engineering.

---

# 21. DEFINITION OF DONE

A feature is not complete simply because the UI exists.

Every feature must have:

1. Defined requirements.
2. Architectural placement.
3. Backend implementation where required.
4. Android implementation where required.
5. Input validation.
6. Error handling.
7. Loading states.
8. Empty states where applicable.
9. Authorization where required.
10. Appropriate tests.
11. Updated documentation.
12. Successful build verification.

For each completed phase, report:

- What was implemented.
- Files and modules affected.
- Architectural decisions.
- Tests executed.
- Build results.
- Known limitations.
- Outstanding issues.
- Next recommended implementation step.

Never claim that a test passed if it was not actually executed.

---

# 22. INITIAL EXECUTION INSTRUCTIONS

Before writing application code:

1. Inspect the existing workspace.
2. Determine whether the repository already contains code.
3. Preserve valid existing architecture and project conventions.
4. Identify available development tools.
5. Establish the project structure.
6. Review current stable dependencies.
7. Create the architecture documentation.
8. Create initial ADRs.
9. Define the database model.
10. Define the API contracts.
11. Define the Android navigation and design system.
12. Identify infrastructure dependencies and deployment requirements.
13. Present the Phase 0 architecture and implementation plan.

If the repository is empty, initialize it using the approved architecture.

If existing code is present, inspect it before changing anything.

Do not overwrite existing files blindly.

## Execution Model

Work incrementally.

After each meaningful implementation milestone:

- Build the affected projects.
- Run relevant tests.
- Inspect the implementation.
- Fix discovered issues.
- Update documentation.
- Record progress.

Do not move to the next phase when critical architectural or functional issues remain unresolved.

Ask questions only when a decision materially affects architecture, security, cost, or product behavior and cannot be reasonably determined from the established requirements.

Otherwise, make a sensible engineering decision, document it, and proceed.

---

# 23. FINAL PRODUCT EXPECTATION

VYRO should become a polished, independent, ad-free video platform.

Its defining qualities should be:

- No advertisements.
- Native Android experience.
- Lightweight and responsive.
- Reliable video streaming.
- Creator-friendly tools.
- Personalized discovery.
- Secure user accounts.
- Maintainable architecture.
- Independently controlled infrastructure.
- Extensible backend.

The quality of engineering matters as much as the visible product.

Do not sacrifice maintainability for development speed.

Do not sacrifice performance for unnecessary features.

Do not sacrifice security for convenience.

Do not build a complicated architecture simply to appear enterprise-grade.

Build only what is justified, but build it properly.

**Your first task is Phase 0: Architecture and Planning. Inspect the workspace, establish the technical foundation, document the architecture, and present the complete implementation plan before proceeding to major feature development.**

# END OF VYRO MASTER INSTRUCTION