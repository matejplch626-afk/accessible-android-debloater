# Accessible Android Debloater (AAD) 1.5.0

**Download the latest stable release from GitHub**

[English for Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-EN.zip) · [Czech for Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-CS.zip)

Created by **Matej Plch and Codex**.

[Česká dokumentace](README.md) · [English guide](data/help.en.txt) · [Česká příručka](data/navod.txt)

## Getting started with AAD 1.5.0

After building with tests, use `build/en/Demo.exe` to try the interface on a simulated Android 16 phone. The demo has its own test folder and starts over on each launch. The app in `dist` works with real phones. We tested scanning and filtering over USB in both languages on a realme 16 5G running Android 16. Wi-Fi support is experimental and has been tested in simulations only. Automated interface checks cannot verify spoken feedback from NVDA.

Alt+N scans. Browse with arrows and check apps with Space. Alt+V processes checked apps only. Alt+D includes unchecked recommendations, excluding individual review and the phone inventory. Escape cancels the eight-second countdown. Alt+Y chooses disable only if removal is available. AAD still only disables apps on Android 17 and later.

Alt+A lists all installed packages for the primary user. Search by label or package ID and Tab to the filter. F2 explains the decision. Enter locates eligible rows in recommendations, individual review or recovery, keeping your previous checks. Changes outside AAD have no recovery record.

Alt+W opens the connection options. For an existing installation select adb.exe from Google Platform-Tools 37.0.3 for Windows. AAD verifies three files against its built-in hashes and works from a local copy. For [wireless debugging](https://developer.android.com/tools/adb#wireless) on Android 11 and later, compare both pairing and connection endpoints with the phone. The code is passed to ADB through standard input. Missing identity or TLS port, changed connections and concurrent devices stop processing. See F1 for details.

AAD runs on Windows 10 and 11 with .NET Framework 4.8 and supports phones running Android 9 or later. Run AAD.exe under your normal Windows account. Press F1 for the user guide. For the first test on a real phone, press Alt+N to scan, review the recommendations and press F2 to see why an app is listed. Try changing and restoring one nonessential app before processing a full batch.

## Database updates

Open Databases with Alt+B and choose Check for updates. AAD compares six data files and both licences from two public sources. Weekly checks at launch are optional. A check alone never changes recommendations. AAD reads repository metadata from api.github.com and changed files from raw.githubusercontent.com over HTTPS. No phone information is sent.

AAD checks data against the relevant GitHub revisions, sizes, schema and compatibility for all six files. A licence change stops the update. A stricter assessment can block a recommendation. New data cannot widen the set of permitted actions. Additional labels may be shown in All apps. Earlier changes remain in Recovery, which rechecks safety before acting.

A confirmed switch requires a new scan with Alt+N. It cannot change a running batch. AAD stores the data in databases-v1 under its current profile. At startup it compares the SHA-256 of cached data with a reference protected by Windows for the current user. The previous set and the built-in data are available for rollback. One update covers both editions.

## Czech and English editions

Choose one edition in your preferred language. Both share the same features, keyboard shortcuts, safety rules and recovery format. Each includes its own help, app names, accessible labels for NVDA and notifications. Diagnostic messages supplied directly by Windows or the phone may appear in the system language. Licences are included in their original wording.

AAD is free of charge. Extract the Czech or English ZIP and run AAD.exe. Each archive contains a quick start guide, an offline browser guide and a folder with licences and complete source code for both editions. The executable is unsigned. Google tools are downloaded separately with the user's consent.

## Cross-manufacturer assessment

In a second test on a realme RMX5171, AAD 1.4.0 identified 18 target packages. The package manager removed 15 for the primary user and AAD disabled two. The phone declined ADB changes to Theme Store. Its own Settings allowed deactivation after owner verification. Undo that external change through Settings. This measurement did not include listening to speech.

- AAD uses app and file evidence across brands. For apps without the system flag, AAD checks metadata, paths, read-only mounts and first-launch state. For copies in user storage, the SHA-256 digest must also match a recognised original. Verification stays local. Some devices restrict the evidence that AAD can read.
- Manual review with Alt+R includes individually assessed recorders, video players and some theme stores. F2 explains side effects. AAD distinguishes speech recognition queries from actual providers, preserves screen readers and speech engines even if disabled, and leaves uncertain notification access alone.
- F6 opens system App info for the highlighted app on supported devices. Only the owner makes changes on the phone. Alt+N refreshes the state. Disabled buttons remain unavailable. F4 checks for the system InstantWeb management activity regardless of brand.
- Nine simulated configurations exercise path and partition variants across manufacturers. One device has been tested physically. A match on that model cannot confirm compatibility with all firmware versions.

## Games and quick apps in AAD 1.3.2

On realme, six known games can ship on the `/my_preload/del-app/` partition. AAD verifies the specific folder and APK, provenance, a single base APK, version and never-launched state. It checks the version again at per-user removal. Android may lack a system copy for recovery. Android 17 and later retain the disable-only mode. Five of these IDs are new, restricted to verified factory preloads. One was already in the catalogue.

On supported realme devices F4 opens InstantWeb management on the phone. Turning it off deletes associated quick app data and requires the user's own choice. AAD neither confirms the choice nor infers the service state from the package status. F3 also explains why the lock screen magazine with a HOME activity stays.

## realme preloads in AAD 1.3.1

On a realme RMX5171 running Android 16, the Czech 1.3 edition disabled Calculator and recovered it after an AAD restart. Installed, enabled and disabled package lists and screen reader and speech engine settings matched the initial state. Checking controls and keyboard focus does not verify audible speech.

Preinstalled Facebook and Instagram stubs on this device lacked a system flag. Version 1.3.1 also checks the manufacturer's read-only partition, exact APK path, package metadata and launch history. Alt+D can only disable those two verified stubs. Other matches detected this way are limited to manual review with Alt+R.

## What's new in AAD 1.3

Scan with Alt+N, then press F3 for a report on App Market, Meta apps, browsers and assistants. It explains the results of the last scan, including reasons for keeping apps. Press F2 in a list for details about the selected app. Neither the scan nor either report changes any apps.

- **Main list** covers reviewed preinstalled apps. Alt+D processes all recommendations, including unchecked items. To keep some apps, press Ctrl+A, uncheck exceptions with Space and use Alt+V. If you use Facebook or Instagram, consider keeping Meta services too. App Market on realme and OPPO provides some manufacturer updates. When both are selected, partner apps are processed before their store.
- **Internet** and other supported browsers are offered only if the same different active browser handles both HTTP and HTTPS and AAD can identify the current WebView provider. AAD keeps the default browser and WebView. Back up your bookmarks first.
- **Review more apps** with Alt+R to see other positively rated apps with launcher icons and individually verified assistants. Select each app with Space and disable the selection with Alt+V. Bulk selection and Alt+D are unavailable here. Press Alt+R again to return. The two lists retain separate selections until you rescan. Alt+O opens recovery.
- **Voice assistants** such as Breeno, Bixby or Mi AI may appear in the review list when a different active assistant is configured. Protection of screen readers, speech engines, voice data and default services takes priority. Ambiguous results prevent changes. AAD does not change defaults or switch assistants.

Both local databases are evaluated in full. Their 5,399 and 4,801 entries produce 5,440 distinct identifiers, or 5,485 with supplementary titles. Ratings, dependencies and safeguards allow further checks on 2,301 candidates, 366 for the main list and 1,935 for individual review. These are upper limits across manufacturers. Actual eligibility depends on the device, installation source, current roles and services. A name on the home screen alone is insufficient.

## What’s new in version 1.2

### Ads on Xiaomi, Redmi and POCO devices

Scan your phone and press **Alt+X, Xiaomi ads** from the recommendations view. Review the services and press Tab to reach “Disable available ad services”. If no service is eligible, you can still read the guide. Opening the window makes no changes. Confirmation starts an eight-second countdown that you can cancel with Escape. This action only targets available ad services and ignores the main list selection. To disable one service, check just that service in the main list and press Alt+V. Alt+D includes other recommended apps as well.

- AAD checks the exact manufacturer reported by the phone and verifies that the package is a system app. It recognises `com.miui.msa.global` and `com.miui.systemAdSolution`. Both packages must pass the shared database, service and permission checks. Model names and partial matches alone are insufficient.
- For both services AAD always uses [Android's disable command](https://developer.android.com/tools/adb#pm) `pm disable-user --user 0`, even in batches on Android 9 to 16. It verifies the result and records it in the Alt+P report. If Android refuses, AAD respects the restriction and does not attempt removal or change device protections. Alt+O opens Recovery, which can also restore MSA removed by version 1.1.1 when a system copy remains.
- Disabling an ad service may reduce some ads. AAD cannot measure ads inside individual apps. [Xiaomi explains that turning off personalisation does not reduce ad volume](https://www.mi.com/global/support/article/KA-12885/). Apps such as Security and Cleaner have [separate recommendation settings](https://www.mi.com/global/support/faq/details/KA-492666/).
- Where the corresponding apps are installed, Alt+X also provides guidance for Themes, Music, Downloads and Mi Browser. Some firmware versions allow you to revoke msa authorisation on the phone. This [overview of HyperOS settings, including POCO](https://www.notebookcheck.net/How-to-turn-off-ads-on-Xiaomi-phones-quickly.1227806.0.html) also covers in-app options. Manual changes are outside AAD Recovery. Labels and availability vary by firmware.

### Safety for blind users

AAD excludes recognised screen readers, speech engines and voice data even during bulk operations. In addition to package name and capability checks, AAD explicitly protects [Huawei ScreenReader](https://consumer.huawei.com/en/sustainability/information-accessibility/) under `com.bjbyhd.screenreader_huawei`, even when the device omits that service from its response. AAD rechecks package declarations and protected services before each recovery command. If the app cannot be verified, it skips the app and keeps the entry. Failure of a required safety check stops further changes.

AAD was developed for broad coverage across manufacturers, from vendor apps to partner games, advertising services and preinstalled office tools. An entry in a database is insufficient on its own. Simulations include Huawei Android devices and the Xiaomi family. Testing with those manufacturers’ devices and voices is still pending.

## Fixes in version 1.1.1

- AAD rechecks protected services and default apps before removing or disabling each app. It detects a change of speech engine during a batch. It checks the entire user 0 status line, including flags after the enabled field.
- Scanning cross-checks the installed, enabled and disabled app lists. After each change, AAD verifies the affected app against all three lists and checks the phone connection. If the results disagree, AAD stops and preserves the pending recovery entry. Scan again after any concurrent updates have finished.
- Duplicate recovery entries block changes. The previous selection is preserved if Recovery fails to load.
- Pressing Escape during the countdown preserves the current row and checkboxes. Alt+D warns when unchecked apps are included. F5 leaves focus in place. The report includes the AAD version and localised app names.
- When building with tests, the output executables are replaced only after both editions pass.

## Changes in version 1.1

AAD reads `ro.build.version.sdk` to choose the action. It checks the connection, user and Android version again before changes. If the OS version changes, press Alt+N to scan again. The recovery key excludes the version number so AAD can read version 1.0 records after an Android update.

- On [Android 17, API 37](https://developer.android.com/about/versions/17/setup-sdk) and later, AAD goes directly to `pm disable-user --user 0` to respect [Android 17 restrictions on per-user system app removal](https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r1/services/core/java/com/android/server/pm/PackageManagerShellCommand.java#2291). If the manufacturer refuses to disable an app and AAD can verify it remains enabled, AAD records the result and moves on.
- On Android 9 to 16, API 28 to 36, AAD requests per-user removal of system apps with `pm uninstall -k --user 0`. After a refusal, AAD can try disabling the app after another safety check if device policy permits. Most partner apps without a system copy are disabled only. AAD may remove verified, never-launched factory APKs after checking the exact version.
- F1 covers both modes. Button labels, the accessible list name, NVDA notifications, F2 details and the summary reflect the action. Alt+V processes checked apps, Alt+D processes all recommended apps, and Alt+O opens Recovery.

## Building and testing

From the source archive root on Windows, run `./build.ps1 -Test` in PowerShell. The offline build uses the .NET Framework C# compiler and system libraries. The Czech edition is written to `dist/cs/AAD.exe` and the English edition to `dist/en/AAD.exe`. Each corresponding folder in `build` contains the test program and a keyboard demo called `Demo.exe` with a simulated phone.

- Each edition has 362 checks that run without internet access or a phone. The demo simulates Android 16. UI tests exercise the form and inspect its state. Actual screen reader speech requires listening.
- To run all 365 checks for each edition, obtain the matching Google archive separately and run `./build.ps1 -Test -ToolsZip C:\path\platform-tools_r37.0.3-win.zip`. Three extra checks verify local installation, the actual ADB version and rejection of a modified copy in isolated test folders.
- With permission, AAD downloads Google SDK Platform-Tools into the current user's local profile on first use. Neither adb.exe nor fastboot.exe is redistributed. The pinned release, HTTPS source, archive SHA-256 and individual file hashes are in src/Tools.cs and data/google.hash. AAD verifies the archive before extraction. Licence text comes from the Android SDK repository. See [Google downloads and terms](https://developer.android.com/tools/releases/platform-tools).
- Running the build with `-Test` saves the results in `build/cs/tests.txt` and `build/en/tests.txt`. The build also compares eligible packages across editions and tests recovery in both directions. Tests cover commands, verified state changes, version 1.0 recovery, labels and notifications. The main list simulation on API 37 includes 361 candidates. Three stand in for a screen reader, a speech engine and speech data. The remaining 358 are disabled and restored in the simulation. A separate simulation checks all 1,935 review candidates, including a scenario where three provide protected services or voice data. Installing a physical USB driver and listening to NVDA remain pending.

## Databases

The source archive contains unmodified copies from the revisions below. They have a common origin and overlap, so their counts cannot be added.

- [UAD-ng](https://github.com/Universal-Debloater-Alliance/universal-android-debloater-next-generation/tree/61fda8ba7b07aff0fb1351e705455ae3961fb868) by Universal Debloater Alliance and contributors. The file resources/assets/uad_lists.json is included as data/uad_lists.json. GNU GPL v3 is included in LICENSE.
- [Android Debloat List](https://github.com/MuntashirAkon/android-debloat-list/tree/10c82498154523d29ba0f268e4ab8316ab19c16b) by Muntashir Al-Islam and contributors. Five lists are included in data/adl. GNU AGPL v3 or later is included in data/adl/COPYING.
- The complete database union supplies candidates. Specific labels and reviewed defaults are in `data/rules.txt`. Labels are in `lang/cs/names.txt` and `lang/en/names.txt`, with controls and messages in each folder's `Ui.cs`. A plus sign permits supplementary Google Play titles missing from UAD. For a store listing, substitute the ID into https://play.google.com/store/apps/details?id=PACKAGE_ID. An explicit veto in either database takes precedence. Rules are updated in a new build. A downloaded list alone cannot add an app to a batch.
- Source checks use [INSTALL_REASON_DEVICE_SETUP](https://developer.android.com/reference/android/content/pm/PackageManager#INSTALL_REASON_DEVICE_SETUP). Installer reason and manufacturer flags may be unavailable on some firmware. The store name or part of an app's name is insufficient on its own.
- AAD is provided under GPL v3. Android Debloat List has the separate licence described above. Include the complete corresponding source archive when redistributing AAD.

## Safety and recovery

AAD checks accessibility services, speech engines and speech data activities through Android's package manager. It also checks default roles, secure settings, UIDs and individual package declarations. If required information is unavailable, AAD stops making changes. It operates on one verified phone via USB or Wi-Fi and user 0 only. Checks are repeated before writing. Commands only use explicitly allowed package identifiers. AAD does not unlock the bootloader, change security settings or initiate restarts.

Each change is recorded before it starts under `%LOCALAPPDATA%\AAD\obnova`. If the older `%LOCALAPPDATA%\AndroidCisticka` folder exists, both editions continue using its tools and its `obnova` subfolder. AAD reads the app state again to verify changes. Recovery uses `cmd package install-existing --user 0` for a system copy and either `pm default-state --user 0` or `pm enable --user 0` to restore the previous enabled state. The record contains no APK or app data backup. Do not reuse records after a factory reset.

The driver assistant uses Windows Update for one missing USB interface with error code 28, an exact hardware ID match and user consent. Driver availability depends on the manufacturer and Windows Update. See the [OEM USB driver guide](https://developer.android.com/studio/run/oem-usb).
