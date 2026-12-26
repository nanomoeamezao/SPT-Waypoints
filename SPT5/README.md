# Waypoints on SPT 5

This source branch targets SPT 5.0 BE on EFT 1.3.5.1.48982. Install the .NET 10 SDK, then set the PowerShell environment variable `SPT_ROOT` to the absolute path of a matching SPT installation with generated interop assemblies. From the repository root, run:

```powershell
dotnet build SPT5/DrakiaXYZ-Waypoints.SPT5.csproj -c Release "-p:Spt5GameDir=$env:SPT_ROOT" -p:Spt5EftBuild=48982
```

The build writes `SPT5/bin/Release/net10.0/DrakiaXYZ-Waypoints.dll`. Install that DLL under `BepInEx/plugins/DrakiaXYZ-Waypoints/`. Copy the `navmesh` folder from [DrakiaXYZ's 1.9.0 release](https://github.com/DrakiaXYZ/SPT-Waypoints/releases/tag/1.9.0) beside it. Keep the SPT 5 DLL when extracting the bundles. Leave `EnableCustomNavmesh` enabled.

The plugin registers a replacement mesh only when it can remove a matching, active default-agent navigation surface. The original port reported fallback on Ground Zero. Mesh display and export require a Unity triangulation method that this client build omits.

## Navigation compatibility

OpenAI Codex based this branch on [NeoMindStd's SPT 5 port](https://github.com/NeoMindStd/SPT-Waypoints/commit/a49fd40e129cc1fe521b0b0521f1dee67a627612) of DrakiaXYZ's Waypoints. The SPT 5 [door patch](../Patches/DoorLinkPatch.cs) now checks which doors already have active links before processing obstacles and creating custom links. It keeps existing links and still runs the normal door state refresh.

The [navigation probe](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/driver/NavigationProbe.cs) recorded 705 stock links on Streets. The original port produced 791 links, including 20 doors with both a stock and a custom link. The patched port produced 771 links with zero duplicates, both alone and with the companion Pathing Fixes branch. These counts measure registration. The [comparison report](https://github.com/nanomoeamezao/ORBIT-for-SPT-5/blob/navigation-comparison/NAVIGATION-COMPARISON.md) covers path queries and movement separately.

When using both mods, use the [companion Pathing Fixes branch](https://github.com/nanomoeamezao/PathingFixes-SPT5/tree/navigation-comparison). It orders door registration after Waypoints and skips a competing fill when the default navigation surface has already been detached during initialization.

On Interchange and Woods, Waypoints found no matching default-agent surface. Its rejected bundle previously left an unused mesh in memory. Pathing Fixes selected that asset as the largest mesh and rejected its fill because the names differed. The [loader](../Patches/WaypointPatch.cs) now releases the rejected assets immediately. With both plugins enabled, each retest retained all 32 sampled original positions and found all 32 fill positions. The active fill on these maps came from Pathing Fixes. The Waypoints bundle remained inactive.
