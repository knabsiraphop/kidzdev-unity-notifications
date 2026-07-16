# KidzDev Unity Notifications

A cross-platform local notification scheduler over `com.unity.mobile.notifications`. One facade +
`INotificationScheduler` seam replaces per-platform `#if` branching, and `NotificationId` derives
both the Android int id and the iOS string identifier from a single key — so the two can never be
hand-mapped out of sync (the exact bug class this package was designed to make impossible).

```
"com.kidzdev.unity.notifications": "https://github.com/knabsiraphop/kidzdev-unity-notifications.git#v0.1.0"
```

## Why not just use `com.unity.mobile.notifications` directly?

You still can — this package doesn't hide it, it wraps it. What it adds on top:

- **Typed results, not exceptions.** `Schedule(...)` returns a `ScheduleResult` — `PermissionDenied`
  and `NotSupported` are ordinary values you check, not surprises you catch.
- **No permission-wait hangs.** `RequestPermissionAsync` resolves on *any* terminal permission
  state. The Android notification SDK's own `PermissionRequest` only resolves once you match it
  against a specific status — awaiting only `Allowed` (an easy mistake) leaves the call stuck
  forever if the user taps Deny.
- **Facade-level idempotency.** One-shot requests cancel-before-reschedule; repeating requests
  keep whatever's already scheduled instead of resetting its cadence. You call `Schedule` freely
  without hand-rolling "is this already pending?" checks.
- **One id, both platforms.** `NotificationId(string key)` derives the Android int id and the iOS
  string identifier from the same key — there's no separate per-platform id table to keep in sync
  (and no way to accidentally swap two entries in it).
- **Deep-link-ready launch inspection.** `GetLaunchNotificationAsync()` is cached and UniTask-async,
  and recovers your semantic key even from Android's one-way integer notification id.

## Usage

### Initialize

```csharp
Notifications.Initialize(new NotificationsConfig
{
    Channels = new[]
    {
        new NotificationChannel("reminders", "Reminders", "Daily and one-off reminders", NotificationChannelImportance.Default),
    },
    DefaultChannelId = "reminders",
});
```

### Configure via asset (optional)

Prefer editing channels/icons in the Inspector instead of code? Create a
`KidzDev/Notifications/Config` asset and convert it at init time:

```csharp
[SerializeField] NotificationsConfigAsset configAsset;

void Start() => Notifications.Initialize(configAsset.ToConfig());
```

The asset's custom inspector has a shortcut button to Unity's own
**Project Settings > Mobile Notifications > Notification Icons** page — that's the only place icon
*registration* can happen (see below); the asset only holds the ids that reference what's
registered there. `NotificationsConfig` (the plain class above) stays the engine of truth — the
asset is purely an optional authoring convenience, not a requirement.

### Request permission

```csharp
var permission = await Notifications.RequestPermissionAsync();
if (permission != NotificationPermission.Granted)
{
    // Denied / DeniedDontAskAgain / NotDetermined — route to your own "enable in Settings" UI.
    return;
}
```

### Schedule

```csharp
static readonly NotificationId DailyReward = new NotificationId("daily-reward");

var result = Notifications.Schedule(new NotificationRequest(
    DailyReward,
    title: "Your reward is ready!",
    body: "Come back and collect it.",
    trigger: NotificationTrigger.DailyAt(hour: 9, minute: 0),
    channelId: "reminders",
    data: "screen=rewards"));

// result.Outcome is one of: Scheduled, AlreadyScheduled, PermissionDenied, NotSupported, Failed
```

One-shot triggers cancel any previous notification with the same `NotificationId` before
scheduling; repeating triggers (`EveryInterval`, `DailyAt`) leave an already-scheduled notification
untouched — call `Cancel(id)` first if you want to force a reschedule with new parameters.

```csharp
Notifications.Schedule(new NotificationRequest(WorkComplete, "...", "...", NotificationTrigger.AfterDelay(TimeSpan.FromMinutes(30)), "reminders"));
Notifications.Cancel(WorkComplete);
Notifications.CancelAll();
```

### Read the notification that launched the app

```csharp
var launch = await Notifications.GetLaunchNotificationAsync();
if (launch.HasValue && launch.Value.Matches(DailyReward))
{
    // route to the rewards screen using launch.Value.Data
}
```

Safe to call from multiple places — the first real answer is cached and returned on every
subsequent call.

### Notification icons (Android only)

```csharp
Notifications.Initialize(new NotificationsConfig
{
    Channels = new[] { new NotificationChannel("reminders", "Reminders", "...") },
    DefaultChannelId = "reminders",
    DefaultSmallIcon = "ic_stat_reminder", // app-wide default; a request can override per-call
});

Notifications.Schedule(new NotificationRequest(
    DailyReward, "title", "body", NotificationTrigger.DailyAt(9, 0), "reminders",
    smallIcon: "ic_stat_daily_reward")); // overrides DefaultSmallIcon for this one notification
```

`SmallIcon`/`LargeIcon` must be registered in **Project Settings → Mobile Notifications →
Notification Icons** (or dropped as a PNG under the Android plugin's `res/drawable`, referenced by
name without the extension) — this is a build-time asset step nothing at runtime validates; an
unregistered name silently falls back to the plugin's default icon. This registration step lives
entirely inside Unity's own package (`Unity.Notifications.NotificationSettingsManager` is
`internal`, with no public API), so there's no way for this package — or any package — to automate
it; the `NotificationsConfigAsset` inspector's "Open Mobile Notifications Settings" button just
jumps you to that page, it doesn't replace it.

**iOS has no equivalent.** There is no per-notification icon API of any kind on iOS — the OS
always renders the app's own home-screen icon next to every notification, and that's not
configurable short of writing a native iOS Notification Service Extension (outside what this
package, or `com.unity.mobile.notifications` itself, can do from C#). `SmallIcon`/`LargeIcon` are
simply ignored on iOS rather than pretending there's a matching feature.

## API surface

- `Notifications` — static facade (`.Default` exposes the underlying `NotificationService`).
- `NotificationService` — `Initialize`, `Schedule`, `Cancel`/`CancelAll`, `IsScheduled`,
  `ClearDelivered`, `SetBadge`, `RequestPermissionAsync`, `GetLaunchNotificationAsync`.
- `NotificationId(string key)` — one construction path; `Key` is the only thing you ever compare.
- `NotificationTrigger` — `AfterDelay`, `At`, `EveryInterval` (60s floor, iOS-imposed), `DailyAt`.
- `NotificationRequest` — id, title, body, trigger, channel id, free-form `Data` payload, optional
  badge, optional `SmallIcon`/`LargeIcon` (Android only, see above).
- `NotificationChannel` / `NotificationChannelImportance` / `NotificationsConfig` (including
  `DefaultSmallIcon`/`DefaultLargeIcon`).
- `NotificationsConfigAsset` — optional `[CreateAssetMenu]` ScriptableObject mirror of
  `NotificationsConfig` with a custom inspector; `.ToConfig()` converts it. Editor-tooling class
  itself (`NotificationsConfigAssetEditor`) lives in the package's `Editor/` asmdef.
- `NotificationPermission` — `NotDetermined`, `Granted`, `Denied`, `DeniedDontAskAgain`.
- `ScheduleResult` / `ScheduleOutcome` — typed result of `Schedule(...)`.
- `LaunchNotification` — `Key`, `ChannelId`, `Data`, `Title`, `Body`, `Matches(NotificationId)`.
- `INotificationScheduler` — the seam, if you need a fake for your own tests (the package's own
  `InMemoryNotificationScheduler` is `internal`; write your own against this interface).

## Known trade-offs

- `EveryInterval` triggers fire first at `now + interval` on both platforms — there's no
  independent "initial delay, then repeat" shape (aligned to iOS's weaker trigger model).
- `DailyAt` drifts across DST transitions on Android (implemented as a fixed 24h alarm); iOS's
  calendar trigger does not drift.
- No action buttons / custom categories — iOS's `CategoryIdentifier` is reserved internally for
  envelope routing; channel ids are surfaced via `ThreadIdentifier` (visual grouping) instead.
- Remote/push notifications (FCM) are out of core — the facade only schedules local, device-side
  notifications. An optional `Samples~/FirebaseMessagingAdapter` covers foreground push routing;
  see its README for exactly what it does and does not handle (background/killed-app data messages
  are a real gap, not silently glossed over).

## Samples

- **Demo** — schedule/cancel one-shot and daily notifications, run the permission flow, and read
  back the launch notification that opened the app. Also the closest thing to a manual device-test
  checklist this package has — OS tray behavior, permission dialogs, and DST edge cases can't be
  unit-tested.
- **Firebase Messaging Adapter** (optional) — token retrieval and routing a foreground FCM data
  message into a local notification via `Notifications.Schedule(...)`. Requires the Firebase
  Messaging Unity SDK installed separately; not bundled. Read its README before wiring up your
  server — the "notification" vs. "data" message distinction determines what actually reaches the
  player when the app isn't in the foreground, and this adapter only covers one of those two cases.

## Firebase Cloud Messaging Setup

You only need this if you're importing the **Firebase Messaging Adapter** sample for push. Local
notifications (everything else in this README) need none of this.

### 1. Create/reuse the Firebase project and register your app(s)

Same Firebase project as Firebase Analytics if you already have one — messaging doesn't need a
separate project. [console.firebase.google.com](https://console.firebase.google.com/) → **Add
project** → **Add app** for Android (package name must exactly match Unity's Player Settings →
Application Identifier → download `google-services.json`) and/or iOS (bundle ID → download
`GoogleService-Info.plist`). Either file goes anywhere under `Assets/`.

### 2. Install the Firebase Messaging Unity SDK

Download from [firebase.google.com/download/unity](https://firebase.google.com/download/unity) and
import `FirebaseMessaging.unitypackage` — **a separate download from `FirebaseAnalytics.unitypackage`**,
even though both live in the same SDK zip and share the same config files. Let the External
Dependency Manager's resolver run to completion.

### 3. Android — nothing extra

FCM works on Android as soon as `google-services.json` is present and the SDK is installed. No
manifest edits, no console configuration beyond the project/app registration above.

### 4. iOS — you need an APNs key, and it's **not** in App Store Connect

This is the step people misremember the location of (easy to — Apple's developer sites cross-link
constantly). The push credential itself is created in the **Apple Developer portal**
([developer.apple.com/account](https://developer.apple.com/account) → **Certificates, Identifiers &
Profiles**), not in App Store Connect. App Store Connect is for app metadata/TestFlight/submission;
it doesn't issue push credentials.

1. **Enable Push Notifications on the App ID.** Certificates, Identifiers & Profiles → **Identifiers**
   → select your app's identifier → check **Push Notifications** capability → Save.
2. **Create an APNs Authentication Key** (the modern, recommended path — one key covers every app
   under your team, for both development and production, and never expires; the older
   per-app/per-environment APNs *certificate* route still exists but has no advantage over the key
   unless you have a specific reason). Certificates, Identifiers & Profiles → **Keys** → **+** →
   name it → check **Apple Push Notifications service (APNs)** → **Continue** → **Register**.
3. **Download the `.p8` file immediately — Apple only lets you download it once.** Losing it means
   revoking the key and creating a new one. Also note down the **Key ID** (shown right after
   creation) and your **Team ID** (top-right of the developer account, or the Membership page).
4. **Upload the key to Firebase.** Firebase console → your iOS app → ⚙️ **Project settings** →
   **Cloud Messaging** tab → **Apple app configuration** → **APNs Authentication Key** → **Upload**
   → provide the `.p8` file, Key ID, and Team ID.
5. **Confirm the Xcode capability survives your build.** Unity regenerates the Xcode project on
   every iOS build, and Firebase's own Xcode postprocessor usually re-adds the **Push
   Notifications** capability automatically — but verify it's actually present (Xcode → your target
   → **Signing & Capabilities** → look for **Push Notifications** in the list) before assuming a
   failed push delivery is a server-side problem. If it's missing, add it manually with **+
   Capability**.

### 5. Verify

Send a test message from the Firebase console (your app → **Engage** → **Messaging** → **New
campaign**, or **Cloud Messaging** → **Send test message**) using a token captured from
`FirebaseMessagingBootstrap.OnTokenReceived` on a real device — the Editor is not a useful place to
test push. A **notification**-type test message should appear even with the app killed; that's the
quickest way to confirm the APNs key/config is actually correct before writing any server-side send
code.

### Are the config files secret?

Same answer as Analytics: `google-services.json`/`GoogleService-Info.plist` hold client
identifiers, not server secrets — safe to commit, or gitignore and have each teammate re-download
their own from **Project settings → Your apps**. The APNs `.p8` key is a different matter — that
one **is** sensitive (it can be used to send push to any app under your team) and should never be
committed; it only ever needs to exist in the Firebase console upload and (ideally) a password
manager backup, not in the repo.

## Authorship

Built with [Claude Code](https://claude.com/claude-code), Anthropic's AI coding agent: the design, direction, and review are human ([@knabsiraphop](https://github.com/knabsiraphop)); most of the implementation code was written by Claude under that direction. All code is original — nothing copied from or bundled with third-party sources.

## License

MIT — see `LICENSE.md`.
