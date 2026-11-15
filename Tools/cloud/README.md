# Cloud builds (APK and IPA)

The same arrangement as Save the Dates. The PC only exports the projects, which is light work. GitHub-hosted machines
do the compiling: that is the heavy, memory-hungry part (thousands of C++ files from IL2CPP, then Gradle or Xcode).
Both workflows run only when started by hand, so nothing builds on a push.

They need the project on GitHub first: the transport script pushes to the project's `origin` remote, and the
workflows in `.github/workflows` run there.

| Step | Android APK | iOS IPA |
| --- | --- | --- |
| 1. Export on the PC | **Maeda → Build → Android Gradle project (build in the cloud)** → `Builds/Android/Gradle` | **Maeda → Build → iOS Xcode project** → `Builds/iOS/Xcode` |
| 2. Send it to GitHub | `powershell -File Tools/cloud/transport.ps1 -Kind android -Build N` → branch `android-gradle-N` | `powershell -File Tools/cloud/transport.ps1 -Kind ios -Build N` → branch `ios-xcode-N` |
| 3. Build in the cloud | Actions → **Android APK (manual)** → Run workflow, build N. A Windows machine, because Unity's export carries the Windows build of its IL2CPP compiler. Result: branch `android-apk-N` | Actions → **iOS IPA (unsigned, manual)** → Run workflow, build N. A Mac. Result: `Ma2edat3mIbrahim.ipa` on the pre-release `ios-build-N` |
| 4. Finish | `powershell -File Tools/cloud/sign_apk.ps1 -Build N` re-signs the APK with the upload key → `Builds/Android/Ma2edat3mIbrahim-<version>.apk` (and the branch `android-apk-N-signed`) | Download the .ipa as `Ma2edat3mIbrahim-<version>.ipa` and install it with Sideloadly and your Apple ID |

Use the build number as N (the build number in **Maeda → Apply Project Settings**; 0.1.0 is at build 1). The transport
branches can be deleted once a build is done.

**Why the APK is signed on the PC.** The cloud signs the APK with a throwaway debug key. `sign_apk.ps1` replaces that
signature with the Google Play upload key from `Tools/_signing`, so the key and its password never leave this PC,
and the APK installs over earlier ones (Android only updates an app signed with the same key).

**The upload key is not here yet.** `Tools/_signing` is kept out of git and was not copied from Save the Dates.
Either copy that folder here to sign with the same key, or make a new one with **Maeda → Build → Create Upload Key**.

**Costs.** A private repository gets about 2,000 free Actions minutes a month. Windows minutes count double and
macOS minutes ten times, so one Android build costs roughly 60-120 of them and one iOS build 30-400, depending on
how long the compile takes.

**File names.** Builds are named `Ma2edat3mIbrahim-<version>` with no build number at the end (Ahmed's choice), so raise the
version in **Maeda → Apply Project Settings** to keep an earlier build from being overwritten.
