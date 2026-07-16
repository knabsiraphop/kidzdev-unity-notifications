# Firebase Messaging Adapter Sample

Requires the **Firebase Messaging** Unity SDK installed separately — see the package README's
**"Firebase Cloud Messaging Setup"** section before importing this sample (project/app
registration, the SDK download, and — critically for iOS — the APNs Authentication Key, which is
created in the Apple Developer portal, not App Store Connect). Compile errors here are expected
until the SDK is present.

Add `FirebaseMessagingBootstrap` to a GameObject in your first-loaded scene, **after** you've
already called `Notifications.Initialize(...)` — messages arriving before that will be logged and
dropped (not silently lost without a trace, but not shown either).

```csharp
FirebaseMessagingBootstrap.OnTokenReceived += token => MyServer.RegisterDeviceToken(token);
```

## Read this before wiring up your server: "notification" vs. "data" messages

This is the single most important thing to understand about FCM on Android/iOS, and it decides
what actually happens when your game is backgrounded or killed.

- **Your server sends a `notification` block.** The OS shows a tray notification **automatically**
  — zero app code runs, on Android or iOS, background or killed. This adapter is irrelevant to
  that path; it already works with no integration at all.
- **Your server sends `data`-only (no `notification` block).** **Nothing shows automatically.**
  `FirebaseMessaging.MessageReceived` — the event this adapter hooks — only fires while the app is
  **already in the foreground**. This adapter converts that into a local notification via this
  package's own `Notifications.Schedule(...)`, so a foreground data message still shows something.
  Background or killed-app delivery of a data-only message is **not handled** — that requires a
  native Android background service (a custom `FirebaseMessagingService` subclass, Java/Kotlin) and
  matching iOS work, which is out of scope for this package.

If you need background/killed-app data messages to reliably produce a visible notification, either
have your server send `notification`-type messages, or build (or have built) the native service
yourself — this sample won't help with that path.

## Data payload convention this adapter reads

| Key | Meaning |
|---|---|
| `title` | Used only if the message has no `notification.title` (i.e. a pure data message). |
| `body` | Same, for body. |
| `channel_id` | Which registered channel to schedule on. Omit to use `NotificationsConfig.DefaultChannelId`. |
| `notification_key` | Becomes the `NotificationId` key. Omit to fall back to FCM's own `MessageId`. |
| `data` | Forwarded verbatim to `NotificationRequest.Data` — your own deep-link payload, readable later via `GetLaunchNotificationAsync()`. |

If a message has neither `notification.title` nor a `title` data key, it's dropped — there's
nothing sensible to display.

## Token lifecycle

`OnTokenReceived` can fire more than once per install (token rotation, app data cleared,
reinstall) — always send the latest token to your server, don't assume it's stable for the life of
the install.

## Topics — broadcast pushes without per-token server-side fan-out

```csharp
await FirebaseMessagingBootstrap.SubscribeToTopicAsync("all-players");
await FirebaseMessagingBootstrap.UnsubscribeFromTopicAsync("all-players");
```

Both wait for the bootstrap's Firebase init to finish before subscribing (they'll log an error and
return `false` if called before `FirebaseMessagingBootstrap` exists in the scene, or if init
failed) — safe to call right after `Notifications.Initialize(...)` without your own readiness
tracking. Subscriptions are stored server-side against this app install and persist across
launches and token rotation; there's nothing to save locally. Sending to a topic still goes through
the same "notification" vs. "data" message distinction above — topics don't change that.

## Raw message inspection

```csharp
FirebaseMessagingBootstrap.OnMessageReceived += message => {
    // fires for every foreground message, before it's converted to a local notification —
    // e.g. a pure data-sync push with no title never becomes a notification (see the drop rule
    // below), but you still see it here to act on silently.
};
```

Gives you the raw `FirebaseMessage` (`RawData`, `Priority`, `CollapseKey`, `MessageType`, etc.) for
anything this adapter doesn't otherwise surface — silent data sync, your own analytics, custom
routing. A throwing handler is caught and logged; it can't break local-notification scheduling for
the same message.

## Consent-sensitive apps (GDPR etc.)

Two Firebase-side levers you may need before initializing, not something this sample decides for
you: `FirebaseMessaging.TokenRegistrationOnInitEnabled = false` (set **before** the dependency
check completes, i.e. before this bootstrap's `Start` would normally register the token) to delay
token generation until consent is granted, and `FirebaseMessaging.DeleteTokenAsync()` to revoke a
previously-issued token if consent is withdrawn later.
