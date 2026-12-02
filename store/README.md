# Microsoft Store package

This folder turns Taskbar Meter into an MSIX package for the Microsoft Store.

- `AppxManifest.xml`: a full-trust desktop app (`runFullTrust`) with a `windows.startupTask`, so it starts with Windows after the user has opened it once. Users can turn this off in **Settings > Apps > Startup** or in Task Manager. Windows 11 only (`MinVersion 10.0.22000.0`).
- `package.ps1`: builds `TaskbarMeter.exe`, draws the logos, writes the manifest with your Partner Center identity, and packs `out\TaskbarMeter_<version>_x64.msix`.

The script needs no install and no admin. On first run it downloads the pinned `Microsoft.Windows.SDK.BuildTools` NuGet package (about 21 MB) into `out\` and uses its `makepri.exe` and `makeappx.exe`. Microsoft signs the package when the Store publishes it, so you do not need a code-signing certificate.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File store\package.ps1 `
  -Name '<Package/Identity/Name>' `
  -Publisher '<Package/Identity/Publisher>' `
  -PublisherDisplayName '<Package/Properties/PublisherDisplayName>' `
  -Version 1.0.0.0
```

Without parameters it builds a test package with placeholder identity values. The last part of the version must be 0. Raise the version for every update you submit, for example `1.0.1.0`.

Output in `store\out\`:

- `TaskbarMeter_<version>_x64.msix`: upload this.
- `layout\`: the unpacked package.
- `StoreListingLogo-300x300.png`: the optional 1:1 app tile icon for the listing.

## Try it locally

This needs Developer Mode, which you turn on in the **For developers** page of Settings.

```powershell
Get-Process TaskbarMeter -ErrorAction SilentlyContinue | Stop-Process
Add-AppxPackage -Register store\out\layout\AppxManifest.xml
```

Open **Taskbar Meter** from Start. It should then be listed in **Settings > Apps > Startup**. To remove it:

```powershell
Get-AppxPackage *TaskbarMeter* | Remove-AppxPackage
```

If you also installed the script version (`install.ps1`), only one copy runs at a time. Run `uninstall.ps1` before switching to the Store version so the Startup-folder shortcut goes away.

## Partner Center checklist

1. **Developer account.** Sign up as an individual at https://storedeveloper.microsoft.com. Individual accounts are free. You need a personal Microsoft account, a government ID and a selfie. The publisher name you pick appears publicly on the listing. An individual account cannot later become a company account.
2. **Reserve the name.** In Partner Center, go to **Apps and games > New product > MSIX or PWA app** and reserve `Taskbar Meter`. If it is taken, the name in the manifest's `DisplayName` must change to match what you reserve.
3. **Copy the identity.** Open the app, then **Product management > Product identity**. Copy these three values exactly (they are case-sensitive) into the `package.ps1` command above:
   - `Package/Identity/Name` → `-Name`
   - `Package/Identity/Publisher` (`CN=...`) → `-Publisher`
   - `Package/Properties/PublisherDisplayName` → `-PublisherDisplayName`
4. **Build** the package with those values (see above).
5. **Start a submission** and fill in each section:
   - **Pricing and availability:** Free. All markets, or the ones you want.
   - **Properties:** Category **Utilities & tools**. Privacy policy URL: `https://github.com/oleg-kuibar/taskbar-meter/blob/main/PRIVACY.md` (a privacy policy is required for every Win32 app, even one that collects nothing). Website: `https://github.com/oleg-kuibar/taskbar-meter`. Support contact: `https://github.com/oleg-kuibar/taskbar-meter/issues`.
   - **Age ratings:** fill in the IARC questionnaire. Pick the category for apps that are not games, social or browsers, and answer **No** to every content question (no user interaction, no shared location, no purchases, no unrestricted web access). Expect the lowest rating (3+ / Everyone).
   - **Packages:** upload `TaskbarMeter_<version>_x64.msix`. Device family: Desktop only.
   - **Submission options:** Partner Center asks why the app needs `runFullTrust`. Use the text below. Paste the certification notes below too.
   - **Store listing (English):** use the draft below. Upload the screenshots in `store/screenshots/` (see below; PNG, at least 1366 x 768, up to 10). Optionally upload `StoreListingLogo-300x300.png` as the 1:1 app tile icon.
6. **Submit.** Certification usually takes a few days. Restricted capabilities such as `runFullTrust` can add review time.

### runFullTrust justification

> Taskbar Meter is a Win32 desktop app (.NET Framework, Windows Forms) packaged as MSIX. It runs as a full-trust process to read system-wide CPU, GPU and memory load and to show a small always-on-top window. It makes no network connections and collects no data.

### Notes for certification

> After launch, a small meter (CPU, GPU and RAM bars) appears on the left side of the taskbar, or just left of the system tray if that space is taken. It has no main window and no taskbar button. Drag it with the left mouse button to move it. Right-click it and choose Exit to close it. It starts with Windows after the first launch; turn this off in Settings > Apps > Startup. It is designed for Windows 11 with the taskbar at the top or bottom, follows the taskbar when its icons or layout change, and hides while a fullscreen app has focus or an auto-hidden taskbar is hidden.

### Screenshots

`store/screenshots/` holds three 2560 x 1440 PNGs, captured from a real Windows 11 taskbar at 100% display scale. The area above the taskbar is a plain gradient, and the system tray and one app's notification badge are blurred.

1. `1-taskbar.png`: the meter at the left end of the taskbar at normal load.
2. `2-under-load.png`: the same with the CPU at 100% and a red CPU bar.
3. `3-close-up.png`: both states magnified 3x, with the taskbar below.

Microsoft recommends 4 or more screenshots. A fourth could show the meter just left of the tray, where it goes when the left side of the taskbar is taken.

### Listing draft

**Product name:** Taskbar Meter

**Short description:**
> CPU, GPU and RAM load at a glance, right on your Windows 11 taskbar.

**Description:**
> Taskbar Meter shows your CPU, GPU and memory load in a tiny meter that sits on the Windows 11 taskbar, so you can see what your PC is doing without opening Task Manager.
>
> - CPU, GPU and RAM, updated once a second.
> - GPU load is the busiest engine across all GPUs, the figure Task Manager shows.
> - Bars turn yellow and red as load rises.
> - Crisp at any display scale.
> - Light: about 50 MB of RAM and well under 1% CPU.
> - Hides while a fullscreen game or video has focus.
> - Starts with Windows. Turn that off in Settings > Apps > Startup.
> - No ads, no accounts, no data collection, no network access. Open source under the MIT license.
>
> Drag the meter to move it. Right-click it and choose Exit to close it.
>
> Designed for Windows 11 with the taskbar at the top or bottom of the main monitor. The colours suit a dark taskbar.

**Features (one per line):**
> CPU, GPU and RAM load on the taskbar
> Updates once a second
> Colour-coded load bars
> Hides during fullscreen apps
> Starts with Windows
> No data collection

**Search terms:** CPU meter, RAM usage, GPU monitor, taskbar, system monitor

## Policy notes

Checked against Microsoft Store Policies 7.20 (September 2026):

- **Privacy policy (10.5.1):** required for all Desktop Bridge and Win32 products. `PRIVACY.md` covers it.
- **Changing the Windows experience (10.2.8):** apps must use supported methods and get user consent to change the user's Windows experience. The meter is an ordinary topmost window placed with documented Win32 calls. It does not parent into or inject into Explorer, and it stays clear of taskbar buttons. Nothing in the policy names overlays, but a reviewer could still query it. The certification notes explain what it does and how to exit.
- **Startup:** the startup task uses `Enabled="true"`. For packaged desktop apps, Windows enables it only after the user opens the app once, and the user can turn it off in Settings. The package does not use `ImmediateRegistration` or a non-configurable startup task.
- **Clean behaviour (10.4.1, 10.4.2):** the meter follows top, bottom and auto-hide taskbars, and hides on a taskbar docked to the left or right (see the main README). With no free space wide enough on the taskbar, it covers the leftmost icons, which a reviewer could notice.

Sources:

- Store Policies: https://learn.microsoft.com/en-us/windows/apps/publish/store-policies
- Free individual accounts: https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-individual-developer
- Opening an account: https://learn.microsoft.com/en-us/windows/apps/publish/partner-center/open-a-developer-account
- Package requirements (re-signing, version rules): https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements
- Startup task behaviour: https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.startuptask
- Restricted capabilities: https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations
- Submission options: https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/manage-submission-options
- Screenshots and images: https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images
- Age ratings: https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/age-ratings
- Product identity: https://learn.microsoft.com/en-us/windows/apps/publish/view-app-identity-details
