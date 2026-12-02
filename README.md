# Taskbar Meter

A tiny CPU, GPU and RAM meter that sits on the Windows 11 taskbar.

![Taskbar Meter on a dark taskbar](docs/screenshot.png)

- One C# file. The install script compiles it on your machine with the .NET Framework compiler that ships with Windows, so there is nothing else to install and no prebuilt binary to trust.
- About 50 MB of RAM and well under 1% CPU. It updates once a second.
- Crisp text with per-pixel transparency, at any display scale.
- GPU load is the busiest engine across all GPUs, which is the figure Task Manager shows.
- It sits in the free space at the left of the taskbar. If that space is taken, it sits just left of the tray. It moves when the taskbar's icons, alignment, edge or size change.
- It hides while a fullscreen app (for example a game) has focus, and while an auto-hidden taskbar is hidden.

Where it sits on the taskbar:

![Taskbar Meter at the left end of a Windows 11 taskbar, with the Start button and app icons further right](docs/taskbar.png)

The bars turn yellow at 60% and red at 85%:

![Taskbar Meter with the CPU at 100% and a red CPU bar](docs/screenshot-load.png)

## Install

Open PowerShell and run:

```powershell
irm https://raw.githubusercontent.com/oleg-kuibar/taskbar-meter/main/install.ps1 | iex
```

This downloads the source to `%LOCALAPPDATA%\TaskbarMeter`, builds it, adds it to your Startup folder and starts it. Run the same line again to update.

## Download

If you prefer a prebuilt binary, download `TaskbarMeter.exe` from the [latest release](https://github.com/oleg-kuibar/taskbar-meter/releases/latest) and run it. The release notes list its SHA256. It does not add itself to your Startup folder.

The exe is not signed, so Windows SmartScreen warns the first time you run it. Choose **More info**, then **Run anyway**.

## Use

- Drag the meter with the left mouse button to move it.
- Right-click it and choose **Exit** to close it.

## Uninstall

```powershell
irm https://raw.githubusercontent.com/oleg-kuibar/taskbar-meter/main/uninstall.ps1 | iex
```

## Build from source

```cmd
git clone https://github.com/oleg-kuibar/taskbar-meter
cd taskbar-meter
build.cmd
TaskbarMeter.exe
```

## Limitations

- Built for Windows 11 with the taskbar at the top or bottom of the primary monitor. It hides if the taskbar is docked to the left or right.
- If no free space on the taskbar is wide enough, it covers the leftmost icons.
- Once you drag it, it stays where you put it until it restarts. A dragged position is not remembered across restarts.
- The colours suit a dark taskbar.
- Fullscreen detection only looks at the focused window. If a fullscreen video plays on one monitor while you work on another, the meter stays visible.
- CPU % is time-based. Task Manager's "utility" figure accounts for turbo clocks, so it can read higher.
- The first launch can take a few seconds while Windows loads the GPU performance counters.

## Microsoft Store package

See [store/README.md](store/README.md) to build the MSIX package and submit it to the Store.

## License

[MIT](LICENSE)
