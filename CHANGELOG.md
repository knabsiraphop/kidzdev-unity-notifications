# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-07-15

### Added
- `Notifications` static facade over `NotificationService` (`.Default`, house style) wrapping
  `com.unity.mobile.notifications` behind one cross-platform API.
- `NotificationId`: derives both the Android int id (FNV-1a hash) and the iOS string identifier
  from a single `string` key — one construction path, so the two identities can never be
  hand-mapped out of sync.
- `NotificationTrigger`: one closed union (`AfterDelay`, `At`, `EveryInterval`, `DailyAt`) with
  `IsRepeating` derived from the trigger kind, driving the idempotency policy below.
- `NotificationService`: all policy in one place — permission gating (typed `PermissionDenied`
  result, never a thrown exception or a hang), cancel-before-reschedule for one-shot triggers,
  keep-existing (`AlreadyScheduled`) for repeating triggers, channel-id resolution/validation.
- `INotificationScheduler` seam with `AndroidNotificationScheduler` / `IosNotificationScheduler`
  (real platform impls) and `InMemoryNotificationScheduler` (Editor, non-mobile players, and the
  EditMode test suite share one simulating fake — not a compiled-out hole).
- `RequestPermissionAsync`: awaits any terminal permission state, never a specific one — fixes a
  permission-hang class of bug present in the myworld reference implementation this package was
  designed against.
- `GetLaunchNotificationAsync`: cached (not consume-once) async lookup of the notification that
  launched the app, for deep-link routing. Payload round-trips through a shared JSON envelope so
  the semantic `NotificationId.Key` survives Android's one-way int-id hashing.
- `NotificationsConfig` / `NotificationChannel` / `NotificationChannelImportance`: channel
  registration (Android: real notification channel; iOS: stamped into `ThreadIdentifier` for
  Notification Center grouping) plus `ClearDeliveredOnAppFocus` (default `true`).
- `NotificationRequest.SmallIcon` / `LargeIcon` (with `NotificationsConfig.DefaultSmallIcon` /
  `DefaultLargeIcon` app-wide fallbacks) — Android only. iOS has no per-notification icon API at
  all (the OS always renders the app icon); the fields are silently ignored there rather than
  faking parity with a mismatched feature.
- `NotificationsConfigAsset`: optional `[CreateAssetMenu]` ScriptableObject mirror of
  `NotificationsConfig` (`.ToConfig()` converts it) with a custom inspector (package's first
  `Editor/` asmdef) that links to Unity's own Project Settings > Mobile Notifications > Notification
  Icons page — icon *registration* is internal to Unity's package with no public API, so this is a
  shortcut to it, not a replacement. The plain `NotificationsConfig` class remains the engine of
  truth; the asset is a purely optional authoring convenience.
- `Samples~/Demo`: schedule/cancel one-shot and daily notifications, run the permission flow, read
  back the launch notification.
- `Samples~/FirebaseMessagingAdapter`: optional FCM adapter — `FirebaseMessagingBootstrap` wires
  `TokenReceived`/`MessageReceived`, `FirebaseMessageMapper` converts a foreground FCM message into
  a `NotificationRequest` and schedules it via this package's own `Notifications.Schedule(...)`.
  Deliberately scoped to foreground-only: Firebase already auto-displays "notification"-type
  messages in the background/killed state with zero code, and background/killed delivery of
  data-only messages would require a native Android service, out of scope for this package. See
  the sample's own README for the full explanation and the data-payload key convention it reads.
  Also includes `SubscribeToTopicAsync`/`UnsubscribeFromTopicAsync` (broadcast pushes without
  per-token server-side fan-out, readiness-gated against the bootstrap's own init) and a raw
  `OnMessageReceived` pass-through event for silent data-sync/custom-analytics use cases this
  adapter doesn't otherwise cover — deliberately not integrated with `com.kidzdev.unity.analytics`
  (would violate the ecosystem's zero-coupling rule between packages; Firebase already auto-logs
  its own notification-receive/open events).

### Changed (production-grade review pass)
- Extracted `TriggerResolver` (`Runtime/Types/Internal/`, unguarded): the Android alarm-model date
  math (`ResolveFireTime`/`ResolveRepeatInterval`, including the DST-sensitive `DailyAt`
  roll-to-tomorrow logic) previously lived as private methods inside
  `AndroidNotificationScheduler`, which is `#if UNITY_ANDROID` guarded and never compiles in an
  Editor whose active build target isn't Android — meaning this logic shipped with zero test
  coverage despite being fully platform-agnostic. Now covered by 8 dedicated tests including a
  same-instant boundary case and a month/year rollover.
- `NotificationService.Schedule`'s catch-all now `Debug.LogException`s before returning
  `ScheduleResult.Failed` (message now includes the exception type name). Every *expected* failure
  (`NotSupported`, `PermissionDenied`, `AlreadyScheduled`) already returns earlier — anything
  reaching this catch is an unexpected bug, so silently swallowing it contradicted the package's
  own "typed results for expected failures" philosophy rather than expressing it.
- `NotificationService` now implements `IDisposable`: `Dispose()` unsubscribes
  `Application.focusChanged` if `ClearDeliveredOnAppFocus` was set. Harmless for the intended
  `Notifications.Default` singleton (process-lifetime, never disposed by design), but any
  directly-constructed `NotificationService` — including this package's own test suite, which had
  accumulated a `ClearDeliveredOnAppFocus = false` workaround across every test specifically to
  dodge this leak — previously had no way to detach and would leak a handler per instance.

### Verified (2026-07-16)
- **`AndroidNotificationScheduler.cs` and `IosNotificationScheduler.cs` now confirmed to compile
  cleanly** — installed the Android Build Support module and switched the Editor's active build
  target to `Android`, then to `iOS` (Xcode/macOS is only needed for the native build step, not for
  C# script compilation against the iOS platform module — both were verifiable from this Windows
  machine). Zero `error CS` in the console under either target; the full 624-test EditMode suite
  passed under both. This closes what had been the single largest unverified assumption in the
  package. Active build target restored to `StandaloneWindows64` (this host project's normal
  state) afterward.
- Two previously-open policy calls formally resolved by accepting the already-shipped default (no
  code changed): Android ships documented-inexact scheduling (no `SCHEDULE_EXACT_ALARM` usage,
  nothing exposed in the API); iOS requests standard prompted authorization only (no
  `AuthorizationOption.Provisional`). See `plans/notifications-plan.md` for the full rationale.

### Notes
- Device behavior (OS tray, permission dialogs, DST edge cases around `DailyAt`) can't be
  unit-tested even with a full compile pass — a real device is still required to verify manually
  via the Demo sample on both platforms before tagging v1.0.0. **This remains the only unclosed gap
  toward v1.0.0** — no code or config change can substitute for it.
- See `plans/notifications-plan.md` for the full design rationale and remaining open items (repo
  creation via `/release`, the foreground-received-notification-for-local-notifications gap, which
  is distinct from the FCM adapter's `OnMessageReceived`).
