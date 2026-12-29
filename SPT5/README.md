# Waypoints on SPT 5

This source branch targets SPT 5.0.1 on EFT 1.3.5.1.48982. Install the .NET 10 SDK, then set the PowerShell environment variable `SPT_ROOT` to the absolute path of a matching SPT installation with generated interop assemblies. From the repository root, run:

```powershell
dotnet build SPT5/DrakiaXYZ-Waypoints.SPT5.csproj -c Release "-p:Spt5GameDir=$env:SPT_ROOT" -p:Spt5EftBuild=48982
```

The build writes `SPT5/bin/Release/net10.0/DrakiaXYZ-Waypoints.dll`. Install that DLL under `BepInEx/plugins/DrakiaXYZ-Waypoints/`. Copy the `navmesh` folder from [DrakiaXYZ's 1.9.0 release](https://github.com/DrakiaXYZ/SPT-Waypoints/releases/tag/1.9.0) beside it. Keep the SPT 5 DLL when extracting the bundles. Leave `EnableCustomNavmesh` enabled.

The plugin requires a matching, active default-agent surface except on Customs and the two Ground Zero variants. Those maps need a local conversion for EFT 48982. Mesh display and export require a Unity triangulation method that this client build omits.

## Customs on EFT 48982

The original `bigmap-navmesh.bundle` targets agent 0. EFT 48982 uses agent 1479372276 on `NavMesh-Main_Customs`. Use the replacement in this repository's `navmesh` directory, or build it with `tools/navmesh/customs.py` from the companion Pathing Fixes project. It keeps stock navigation around spawn points, protected rooms and Mazuto. Bots dropped through the Mazuto stairs during movement tests even when Unity returned complete paths. The upper landing remains inaccessible.

Keep the original DLL and bundle outside the plugin directory for rollback. Replace only `navmesh/bigmap-navmesh.bundle` alongside this DLL. Leave the Pathing Fixes room package intact.

The [loader](../Patches/WaypointPatch.cs) checks the bundle hash before loading. The [replacement](../Components/RuntimeNavMeshReplacement.cs) requires a single matching stock surface in the expected position. After the swap, it checks three spawn points missing from the original Waypoints mesh and both directions between two eastern spawns. A failed check restores stock navigation. Missing or original bundles leave stock navigation active.

## Ground Zero on EFT 48982

The two Ground Zero scenes have separate navigation data. The shared Waypoints 1.9.0 file uses agent 0 and a different tile grid. It leaves the original game navigation active. The replacements in this repository's `navmesh` directory add the Kord stairs and upper floor to each scene's own mesh. They can also be generated with the [converter](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/tools/navmesh/README.md#ground-zero-on-eft-48982). Check the [raid results and limitations](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/GROUND-ZERO-48982.md) before use.

| Location | Local output under the plugin folder |
| --- | --- |
| Sandbox | `navmesh/sandbox-navmesh.bundle` |
| Sandbox_high | `navmesh/sandbox_high-navmesh.bundle` |

Keep the original shared bundle and DLL outside the plugin directory for rollback. The loader checks each file's hash, asset name, native grid, single active surface and transform. Before accepting the replacement it samples three spawn positions and checks the stair route both ways. A failed route check restores the game's navigation. The high-level map ignores the low-level file even when the high-level file is missing.

To revert, close the game, restore the original shared bundle and DLL, and remove the high-level conversion. Keep the Pathing Fixes room package unchanged.

## Event scenery and doors

This SPT 5 build adapts the [event scenery](https://github.com/rootdarkarchon/SPT-Waypoints/commit/2b4e43d2f9d5ee88b896516d80b51ad0c3768fa0) and [door changes](https://github.com/rootdarkarchon/SPT-Waypoints/commit/8d93ad1dd85dc23655e3a03b3779f80053d77649) from rootdarkarchon's unofficial 1.10.0 fork. It keeps the 1.9.0 plugin identity.

`General / CarveEventProps` defaults to enabled. At raid start, Waypoints uses the registered mesh's step and head heights to identify solid event props that block a walking bot. It skips triggers, interactive doors, switches and extraction gates. A rejected or missing Waypoints bundle leaves this feature inactive.

Waypoints disables idle obstacles for open and breached door leaves, switch gates and extraction gates. With ORBIT or Pathing Fixes installed, the closed-door obstacle stays enabled so their route and padlock logic can toggle carving independently.

### Pending raid checks

| Scenario | Expected behavior |
|---|---|
| Active Waypoints mesh with a solid event prop | A bot routes around the prop. Low decorations and overhead objects leave the path open. |
| Next raid on stock Customs | No Waypoints event obstacles remain. |
| Open, breach or shut a door | The active leaf cuts the path. Idle leaf obstacles disable again. |
| ORBIT opens and restores a route through a locked door | The route closes again while the physical door stays locked. Padlocks still enforce their allowed side. |
| Switch or extraction gate opens and closes | The obstacle clears the passage on opening and blocks it again on closing. |

## Navigation compatibility

OpenAI Codex based this branch on [NeoMindStd's SPT 5 port](https://github.com/NeoMindStd/SPT-Waypoints/commit/a49fd40e129cc1fe521b0b0521f1dee67a627612) of DrakiaXYZ's Waypoints. The SPT 5 [door patch](../Patches/DoorLinkPatch.cs) now checks which doors already have active links before processing obstacles and creating custom links. It keeps existing links and still runs the normal door state refresh.

The [navigation probe](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/driver/NavigationProbe.cs) recorded 705 stock links on Streets. The original port produced 791 links, including 20 doors with both a stock and a custom link. The patched port produced 771 links with zero duplicates, both alone and with the companion Pathing Fixes branch. These counts measure registration. The [comparison report](https://github.com/nanomoeamezao/ORBIT-for-SPT-5/blob/navigation-comparison/NAVIGATION-COMPARISON.md) covers path queries and movement separately.

When using both mods, use the [companion Pathing Fixes branch](https://github.com/nanomoeamezao/PathingFixes-SPT5/tree/navigation-comparison). It orders door registration after Waypoints and skips a competing fill when the default navigation surface has already been detached during initialization.

On Interchange and Woods, Waypoints found no matching default-agent surface. Its rejected bundle previously left an unused mesh in memory. Pathing Fixes selected that asset as the largest mesh and rejected its fill because the names differed. The [loader](../Patches/WaypointPatch.cs) now releases the rejected assets immediately. With both plugins enabled, each retest retained all 32 sampled original positions and found all 32 fill positions. The active fill on these maps came from Pathing Fixes. The Waypoints bundle remained inactive.
