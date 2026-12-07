# Milestone 5: Android build

## What's new

- **Timber Haven > Android > Apply Android Settings** sets up the project for phones and shows what it changed:
  - name "Timber Haven", package `com.timberhaven.game` (only if Unity's default is still there; **change it to your own before the first Google Play upload, it can never change afterwards**), version 0.5.0, version code 1;
  - IL2CPP, ARM64 only (Google Play requires 64-bit), managed stripping Low;
  - minimum Android 7.1 (API 25), target Android 16 (API 36, required by Google Play for new apps and updates since 31 Aug 2026);
  - Vulkan with OpenGL ES 3 as fallback, optimized frame pacing;
  - portrait only, full screen, drawing behind the notch;
  - no internet permission (the game is offline);
  - the Android URP asset: HDR off, shadow distance 50 m, no extra-light shadows.
- **Timber Haven > Android > Build Development APK** builds `Builds/Android/TimberHaven-dev.apk` to install on your phone (development build, with the Unity profiler connection).
- **Timber Haven > Android > Build Release App Bundle (Google Play)** builds `Builds/Android/TimberHaven-<version>.aab`. It refuses to start until a signing key (keystore) is set.
- **On the phone** (`Scripts/Core/MobileRuntimeSettings.cs`): 60 fps (Android runs at 30 unless asked), the screen does not dim while you watch helpers, portrait lock.
- **Safe area**: coins, backpack count and the II button stay clear of notches, camera holes and rounded corners (`Scripts/UI/SafeAreaFitter.cs`).
- **Back button**: closes Settings; during play it opens Settings (and pauses); on the title screen it quits the app (progress is saved first).

## Not included (on purpose, not faked)

- No app icon yet: the build uses Unity's default icon. A real icon should be drawn; a screenshot of the scene does not read well at icon size.
- No store listing, screenshots, privacy policy or Play Console setup; those happen in the Play Console.
- iOS comes later.

## Setup

1. Unity Hub > Installs > your Unity 6.3 > Add modules > **Android Build Support** (with OpenJDK and Android SDK & NDK Tools).
2. File > Build Profiles: switch to **Android**.
3. Run **Timber Haven > Build Camp Scene** (if you have not since pulling).
4. Run **Timber Haven > Android > Apply Android Settings**. Change the package name in Project Settings > Player if you want your own.
5. Phone: turn on Developer options and USB debugging, connect it by USB.
6. Run **Timber Haven > Android > Build Development APK**, then install the APK (drag it onto the phone, or `adb install -r Builds/Android/TimberHaven-dev.apk`). Or use File > Build And Run.

For Google Play: Project Settings > Player > Android > Publishing Settings > Keystore Manager, create a keystore (keep the file and passwords safe and **outside the repository**), tick Custom Keystore, then **Build Release App Bundle**.

## Checklist on a phone

- [ ] The app installs and opens in portrait, full screen, with the title screen.
- [ ] Coins, backpack count and II are fully visible on a phone with a notch or camera hole.
- [ ] Movement and the camera feel smooth (about 60 fps; the development build can show this in the Unity Profiler).
- [ ] The screen does not turn off while you stand still for a few minutes.
- [ ] Back button: opens Settings in play, closes it again, quits from the title screen.
- [ ] Leave the app (home button) and kill it: coins and upgrades are still there on return.
- [ ] Sound plays; Sound OFF stays off after restarting.
- [ ] The island scene looks right: water, cliffs, sky, shadows (if it runs slowly, try lowering shadow quality first).
- [ ] The phone does not get hot within 10 minutes of play.

## Verified and not verified

- Verified in the cloud: all code compiles (the Android menu was compiled against an older editor library with two names mapped to their older equivalents; both names exist in Unity 6.3's scripting reference). 22 logic tests, 5 route tests and 53 geometry tests pass.
- Not verified: nothing has run in Unity or on a phone yet (Milestones 1 to 5). No APK was built here: building needs Unity with Android Build Support.
