# Waypoints on SPT 5

This source branch targets SPT 5.0 BE on EFT 1.3.5.1.48982. Install the .NET 10 SDK, then set the PowerShell environment variable `SPT_ROOT` to the absolute path of a matching SPT installation with generated interop assemblies. From the repository root, run:

```powershell
dotnet build SPT5/DrakiaXYZ-Waypoints.SPT5.csproj -c Release "-p:Spt5GameDir=$env:SPT_ROOT" -p:Spt5EftBuild=48982
```

The build writes `SPT5/bin/Release/net10.0/DrakiaXYZ-Waypoints.dll`. Use the author's navmesh bundles in the plugin's original directory layout.

The plugin registers a replacement mesh only when it can remove a matching, active default-agent navigation surface. On Ground Zero, the tested scene had no such surface and bots used the game's navigation data. A successful custom mesh swap on other maps still needs in-game verification. Mesh display and export require a Unity triangulation method that this client build omits.
