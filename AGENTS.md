# Repository Guidelines

## Project Structure & Module Organization

This is a .NET Framework 4.8 WPF solution for a vision machine, organised as Clean Architecture. References point inward only:

```
HKTMVisionMachine.UI  ->  Application  ->  Domain
        \->  Infrastructure  ->  Application, Domain
```

- `HKTMVisionMachine.Domain/` holds business rules with no framework or device code: `Inspection/` (`InspectionResult`, `ToolResult`, `Judgement`; OK only when every tool is OK), `Enums/`, and `Models/` (plain data classes shared by all layers: `InspectionOutcome`, `ImageFrame`, `MachineStatus`, `StationSettings`, `LogEntry`, `CycleStepEvent`, `GmesMessage`, `OperationResult`). References only `System`/`System.Core`: no `System.Drawing`, no WPF, no Microsoft.Extensions, no config, never Application.
- `HKTMVisionMachine.Application/` holds use cases and the ports they need:
  - `Abstractions/`: ports implemented by Infrastructure (`IPlcGateway`, `IVisionSensor`, `IRobotGateway`, `ISettingsStore`, `IAppLogger`).
  - `Interfaces/` + `Services/`: what the UI calls (`IMachineService` start/stop Auto and PLC connect, `IVisionService` inspections, `IAutoRunService` PLC handshake loop, `IPlcDiagnosticsService`, `IRobotService`, `ISettingsService`).
  - `Options/PlcSignalMap` (PLC addresses), `DependencyInjection.AddApplication()`.
- `HKTMVisionMachine.Infrastructure/` is the only place with hardware/SDK/file code: `Plc/MxComponentPlcGateway` (MX Component COM), `Vision/KeyenceVisionSensor` + internal `KeyenceResponseParser`, `VisionPro/VisionProJobEngine` + `PinJobTemplate` (Cognex VisionPro 9.0 pin check on image files), `Robot/InnovanRobotGateway` (stub), `Persistence/JsonSettingsStore`, `Logging/FileAppLogger` (daily file in `System:LogPath`), option classes per appsettings section, `DependencyInjection.AddInfrastructure()`.
- `HKTMVisionMachine.UI/` is MVVM: `App.xaml.cs` is the composition root; `ViewModels/` hold all screen logic; `Pages/` are views selected by DataTemplates in `MainWindow.xaml`; `Mvvm/` (ObservableObject, RelayCommand, AsyncRelayCommand), `Converters/`, `Dialogs/` (`IDialogService`/`DialogService`: WPF message boxes and file dialogs), `State/` (`CurrentModelState`: app-wide UI state shared by ViewModels).

Rules: ViewModels call Application interfaces only, never Infrastructure. Code-behind is for pure view behaviour (scrolling, overlay drawing). A new device means a port in `Application/Abstractions`, an implementation in Infrastructure, and a registration in `AddInfrastructure`.

## Build, Test, and Development Commands

Build the solution from the repository root:

```powershell
msbuild HKTMVisionMachine.sln /restore /t:Build /p:Configuration=Debug
```

When the running application locks the normal output, build to a temporary directory:

```powershell
msbuild HKTMVisionMachine.sln /restore /t:Build /p:Configuration=Debug /p:OutDir=build-check\
```

Run `HKTMVisionMachine.UI` from Visual Studio or its generated Debug output. No automated test project is currently present; verify hardware changes with the configured PLC/camera and the UI log.

## Coding Style & Naming Conventions

Use four spaces, braces on their own lines, PascalCase for public types and methods, and `_camelCase` for private fields. Use `Async` suffixes for `Task` methods, nullable checks around hardware objects, and interfaces prefixed with `I`. Keep IP addresses, ports, PLC addresses, camera settings, and job paths in `HKTMVisionMachine.UI/appsettings.json`.

## Testing Guidelines

There is no test framework or coverage requirement yet. For changes, build the solution, test connect/disconnect and timeout paths, then test manual trigger and auto trigger separately. Record useful failures in the on-screen log.

## Commit & Pull Request Guidelines

Use short imperative commit subjects with a scope when useful, for example `feat: add Keyence model switching` or `fix: update PLC status indicator`. Pull requests should describe the affected layer, configuration changes, hardware assumptions, build results, and include UI screenshots for visual changes.

## Configuration & Hardware Safety

Never commit real production credentials or undocumented machine addresses. Confirm `appsettings.json` before connecting to live PLCs or cameras. Do not commit generated `bin/`, `obj/`, or temporary `build-*` output.
