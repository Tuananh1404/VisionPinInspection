# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

`AGENTS.md` holds the full repository guidelines (layer rules, style, commit format). This file summarises them and adds the cross-file knowledge needed to work on the code.

## What this is

A Windows-only .NET Framework 4.8 WPF station app for a vision check machine. The PC sits between a Mitsubishi PLC (via MX Component COM), a Keyence IV vision sensor (TCP port 8500 plus images dropped by FTP into a folder), an Innovan robot (stub only) and a GMES host (raw TCP). All builds are **x64** (MX Component 64-bit COM).

## Build and run

From the repository root (Developer PowerShell, Visual Studio 2022 / MSBuild):

```powershell
msbuild HKTMVisionMachine.sln /restore /t:Build /p:Configuration=Debug
# If the running app locks bin\, build to a scratch folder instead:
msbuild HKTMVisionMachine.sln /restore /t:Build /p:Configuration=Debug /p:OutDir=build-check\
```

Run `HKTMVisionMachine.UI` from Visual Studio or `HKTMVisionMachine.UI\bin\Debug\HKTMVisionMachine.UI.exe`. Building `Infrastructure` needs MX Component installed (COM references `ActProgType64Lib`, `ActUtlType64Lib`).

There is **no test project**. Verification is: the solution builds, then on the machine test connect/disconnect and timeout paths, then manual trigger and Auto trigger separately, watching the on-screen log. Do not commit `bin/`, `obj/` or `build-*` output.

## Project files: two styles

- `HKTMVisionMachine.UI` is an SDK-style csproj (globs files, `LangVersion` 7.3).
- `Domain`, `Application` and `Infrastructure` are **old-style csproj with explicit `<Compile Include=...>` lists**. A new `.cs` file in those projects must also be added to its `.csproj`, or it silently will not compile.
- All projects are C# 7.3: no nullable reference types, records, switch expressions, `using` declarations, etc.

## Architecture

Clean Architecture, references point inward only:

```
UI  ->  Application  ->  Domain
  \->  Infrastructure  ->  Application, Domain
```

- **Domain**: plain models/enums and the inspection rule (`InspectionResult` is OK only when every `ToolResult` is OK). References only `System`/`System.Core`: no WPF, `System.Drawing`, Microsoft.Extensions or config.
- **Application**: `Abstractions/` are ports that Infrastructure implements (`IPlcGateway`, `IVisionSensor`, `IRobotGateway`, `IGmesGateway`, `ISettingsStore`, `IAppLogger`). `Interfaces/` + `Services/` are the use cases the UI calls. `Options/PlcSignalMap` is the PLC handshake address map. Registered by `AddApplication(PlcSignalMap)`.
- **Infrastructure**: the only place with hardware, SDK or file I/O. Each device binds an options class from an `appsettings.json` section in `AddInfrastructure()` (`System`, `Plc`, `Robot`, `Vision`, `Gmes`).
- **UI**: MVVM. `App.xaml.cs` is the composition root (builds the DI container, splash, then `MainWindow`). `MainViewModel.CurrentPage` holds a page ViewModel and `MainWindow.xaml` DataTemplates map each ViewModel type to its `Pages/*Page.xaml`. `PageFactory` resolves page ViewModels from DI. ViewModels call Application interfaces only, never Infrastructure; code-behind is for pure view behaviour.

Adding a device = port in `Application/Abstractions` + implementation in Infrastructure + registration in `AddInfrastructure` (+ options class and appsettings section).

Adding a page = ViewModel registered in `App.ConfigureServices`, a `Page` view, a DataTemplate in `MainWindow.xaml`, and navigation in `MainViewModel`.

### DI lifetimes matter

All Application services and Infrastructure gateways are singletons. In the UI, `HomeViewModel`, `GmesViewModel`, `CycleViewModel`, `MainViewModel` and `CurrentModelState` are singletons because they subscribe to service events from app start and must keep recording while another page is shown; PLC/Vision/Robot/Model/Settings ViewModels are transient (recreated each time the page opens).

### Threading

Service events (`IAutoRunService.CycleStepChanged`, `IVisionService.ModelChanged`, `IMachineService.StatusChanged`) fire on background threads. ViewModels marshal them with `ObservableObject.OnUiThread(...)`; `MainViewModel` also polls status with a 500 ms `DispatcherTimer`. Gateways serialise device access internally: `MxComponentPlcGateway` with a `lock`, `KeyenceVisionSensor` with an async `SemaphoreSlim` gate so a trigger and a model change never interleave on the socket.

## PLC handshake (the core runtime flow)

Addresses come from `PlcAddresses` in `appsettings.json` → `PlcSignalMap`. Bit addresses use the form `D2401.3` (bit 3 of word D2401); `MxComponentPlcGateway` reads/modifies/writes the whole word for these. An empty address in the map means "not configured" and is skipped rather than erroring.

`AutoRunService` polls every 100 ms:
- **Trigger** (`TriggerCapture` rising): clear `TriggerComplete`, set `VisionTriggerAck`, run `IVisionService.InspectAsync`, write `Result` word (`1` OK / `2` NG). If `PlcConfirm` is configured: wait (no timeout) for PLC confirm ON → set `TriggerComplete` → wait confirm OFF → clear it. The PLC may drop the trigger any time after Ack, which clears Ack. Without `PlcConfirm`, Complete is set immediately and cleared on trigger falling edge.
- **Model change** (`LoadModel` rising): read `ModelNumber` word as the Keyence program number, send `PW, <n>`; on success set `LoadModelComplete` (on failure leave it off so the PLC times out). `MachineService` writes the running model to `CurrentModel`.

`MachineService` owns connection supervision: PLC monitor every 2 s with backoff reconnect (3 s → 30 s), checks the PLC alive bit toggles (stale > 10 s = PLC stopped/hung, Ready drops), toggles Vision Alive and drives Vision Ready (`D2450`), and on `Shutdown()` (window close, `OnSessionEnding`, `OnExit`) writes Alive/Ready = 0 before disconnecting. MX device/address errors (`0x018020xx`) are treated as "PLC still reachable", not disconnects.

`VisionService` similarly keeps the camera connected (check every 2 s, backoff reconnect) and retries one reconnect before an inspection fails, so Auto does not report NG forever after a timeout. Keyence images are not returned over TCP: `KeyenceVisionSensor` watches `Vision:ImageFolder` with a `FileSystemWatcher` and only accepts files that appear after the `T2` trigger was sent and whose size has stabilised.

GMES (`TcpGmesGateway`/`GmesService`) only sends and logs raw strings; the message formats are not specified yet.

## VisionPro pin check (offline, images from disk)

The `VisionPro` page runs a Cognex VisionPro 9.0 job on image files; it is not connected to the camera, the PLC or the Auto cycle yet. `IVisionJobEngine` (port) is implemented by `VisionProJobEngine`, the only code that touches Cognex types. Building `Infrastructure` needs VisionPro 9.0 x64 (`VPRO_ROOT`).

- A `.vpp` may hold a `CogToolBlock`, `CogJob` or `CogJobManager`; the first ToolBlock inside is run and edited, and the original object type is saved back so QuickBuild can still open it.
- Judgement: every `bool` output must be true; numeric outputs are display only; a job without a bool output is NG.
- `PinJobTemplate` builds the default job (one row of pins, limits in pixels). Its script only compiles on deserialization, hence the `DeepCopyObject`.
- The editor and result display are WinForms/ActiveX controls owned by the engine; `VisionProPage` attaches them on load and must detach them on unload. Call the engine on the UI thread.

## Configuration

`HKTMVisionMachine.UI/appsettings.json` holds every IP, port, PLC address, camera setting and path; keep such values there, not in code. It is copied to the output folder, and the Settings page (`JsonSettingsStore`) writes to that **output copy** in `bin\`, not the source file, and updates the live option objects so the next connect uses the new values. Confirm `appsettings.json` before connecting to a live PLC or camera, and never commit real production credentials or undocumented machine addresses.

## Conventions

- Code comments and XML docs are written in Vietnamese without diacritics; log messages and UI strings are English. Follow the same.
- Four-space indent, braces on their own lines, `_camelCase` private fields, `Async` suffix on `Task` methods, null checks around hardware objects.
- Commits: short imperative subject with an optional scope, e.g. `feat: add Keyence model switching`, `fix: update PLC status indicator`. PRs describe the affected layer, config changes, hardware assumptions, build results, and include UI screenshots for visual changes.
- Trước khi sửa code: trình bày diff dự kiến và chờ tôi gõ "OK" rồi mới áp dụng.