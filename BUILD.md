# Building ShiftLab AB9

Run `BUILD_WINDOWS.cmd` from an extracted source checkout on 64-bit Windows. It prepares an x86 toolchain, runs the tests and produces a ZIP under `Release`. It does not copy anything into SimHub or open the base.

## Requirements

- Visual Studio 2022 with Desktop development with C++, x86 tools and a Windows SDK
- .NET 8 SDK, .NET Framework 4.8 targeting pack and Windows PowerShell
- 32-bit SimHub 9.13.15 or newer. The plugin needs four reference assemblies from the same installation. Keep them out of source control.

The build checks both Program Files locations and then `Plugin/refs` for `SimHub.Plugins.dll`, `GameReaderCommon.dll`, `BA63Driver.dll` and `HidSharp.dll`. To override discovery, set the environment variable in the same PowerShell session.

```powershell
$env:SimHubDir = 'D:\SimHub'
.\BUILD_WINDOWS.cmd
```

The first restore may need NuGet access. A missing assembly error usually indicates an incomplete or older SimHub installation. Use all four assemblies from the same version.

## Run tests separately

These two projects target .NET 8 and use local substitutes for hardware and SimHub. No controller, Windows registry writes or installation privileges are needed.

```sh
dotnet run --project Tests/Managed/Core -c Release
dotnet run --project Tests/Managed/Lifecycle -c Release
```

Each C++ file under `Tests/Native` is a standalone C++17 program. Keep assertions enabled. For example, run this from the checkout root with GCC.

```sh
g++ -std=c++17 -O2 -INative/Physics -INative/DirectInput -INative/Visibility -ITests/Native Tests/Native/DriverTest.cpp -o driver-test
./driver-test
```

The Windows build runs all of them and writes their output to `Rebuilt-x86/checks`. CrossColumn, ReferenceRail and FastDownshift generate trajectories for comparison across builds. Compare logs using the same compiler and settings. They model imposed paths and cannot predict a driver's miss rate.

The Windows build also runs `Tests/Recovery.ps1`. It simulates slot checks, cancellation, removal and restart results without launching a setup utility.

## Versioning and packaging

1. Set the release version in [ShiftLab.csproj](Plugin/ShiftLab.csproj) and record the user-facing changes in [CHANGELOG.md](CHANGELOG.md). The project version supplies the DLL metadata, ZIP name, quick-start header and verification check.
2. Build from a clean checkout. `Build.ps1` compiles the managed DLL and links Engine.cpp and Visibility.cpp into one x86 native DLL. Only the two shipping DLLs are staged from the build output.
3. `Verify.ps1` uses 32-bit Windows PowerShell to check the managed identity, version and native ABI. ABI 204 is a compatibility contract independent of release numbering. When changing the interop layout, update both sides and their checks together.
4. `Package.ps1` adds the dashboard, quick-start guide, recovery script, licences and a fresh SHA-256 manifest. The manifest covers every other file in the ZIP. Run `sha256sum -c SHA256SUMS.txt` in an extracted release with GNU coreutils to verify.
5. Complete the [Windows checks](Diagnostics/TEST-PLAN.md) before publishing. Include corresponding source for redistribution under the project licence.

The packaged Windows binaries can also be cross-compiled using the .NET SDK with the same SimHub references and MinGW-w64 i686. MSVC and MinGW builds can differ byte-for-byte.
