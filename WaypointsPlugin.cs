#if SPT5_IL2CPP
using SPTushonka.Reflection.Patching;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using DrakiaXYZ.Waypoints.Components;
#else
using SPT.Reflection.Patching;
using DrakiaXYZ.Helpers;
#endif
using BepInEx;
using DrakiaXYZ.Waypoints.Helpers;
using DrakiaXYZ.Waypoints.Patches;
using DrakiaXYZ.Waypoints.VersionChecker;
using EFT;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using HarmonyLib;
using BepInEx.Logging;
using BepInEx.Configuration;

namespace DrakiaXYZ.Waypoints
{
    [BepInPlugin("xyz.drakia.waypoints", "DrakiaXYZ-Waypoints", "1.9.0")]
#if SPT5_IL2CPP
    [BepInDependency("com.sptushonka.core", "5.0.1")]
    public class WaypointsPlugin : BasePlugin
#else
    [BepInDependency("com.SPT.core", "4.1.0")]
    public class WaypointsPlugin : BaseUnityPlugin
#endif
    {
        public static string PluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        public static string MeshFolder = Path.Combine(PluginFolder, "mesh");
        public static string PointsFolder = Path.Combine(PluginFolder, "points");
        public static string NavMeshFolder = Path.Combine(PluginFolder, "navmesh");

#if SPT5_IL2CPP
        public override void Load() => Initialize(Log, Config, null);
#else
        public void Awake() => Initialize(Logger, Config, Info);
#endif

        private void Initialize(ManualLogSource logger, ConfigFile config, PluginInfo info)
        {
            if (!TarkovVersion.CheckEftVersion(logger, info, config))
            {
                throw new Exception($"Invalid EFT Version");
            }

#if !SPT5_IL2CPP
            if (!DependencyChecker.ValidateDependencies(logger, info, this.GetType(), config))
            {
                throw new Exception($"Missing Dependencies");
            }
#endif

            Settings.Init(config);

            try
            {
#if SPT5_IL2CPP
                ClassInjector.RegisterTypeInIl2Cpp<BotZoneDebugComponent>();
                ClassInjector.RegisterTypeInIl2Cpp<RuntimeNavMeshReplacement>();
                logger.LogInfo("NavMesh display and export are unavailable on this EFT build because mesh triangulation is stripped.");
#endif
                new DebugPatch().Enable();
                new WaypointPatch().Enable();
                new DoorLinkPatch().Enable();
                new DoorLinkStateChangePatch().Enable();
                new SwitchDoorBlockerPatch().Enable();
                new ExfilDoorBlockerPatch().Enable();
                new FindPathPatch().Enable();
#if SPT5_IL2CPP
                new DoorLinkCarvePatch().Enable();
                new DoorLinkCarveOffPatch().Enable();
                new EventPropCarvePatch().Enable();
#endif

                // Debug perf timing output
                //new PerfTimingPatch().Enable();
            }
            catch (Exception ex)
            {
                logger.LogError($"{GetType().Name}: {ex}");
                throw;
            }
        }

        public class PerfTimingPatch
        {
            protected static ManualLogSource Logger = BepInEx.Logging.Logger.CreateLogSource(nameof(ModulePatch));

            public void Enable()
            {
                var harmony = new Harmony("xyz.drakia.waypoints");

                //var props = AccessTools.GetDeclaredProperties(typeof(BotOwner));
                //foreach (var prop in props)
                //{
                //    var method = prop.PropertyType.GetMethod("Activate");
                //    if (method != null && !method.IsAbstract)
                //    {
                //        Logger.LogDebug($"Adding timing to {prop.PropertyType.Name}::{method.Name}");
                //        var target = method;
                //        var prefix = new HarmonyMethod(typeof(PerfTimingPatch).GetMethod("PatchPrefix"));
                //        var postfix = new HarmonyMethod(typeof(PerfTimingPatch).GetMethod("PatchPostfix"));
                //        harmony.Patch(target, prefix, postfix);
                //    }
                //}

                // Time the overall activate method
                {
#if SPT5_IL2CPP
                    var target = AccessTools.Method(typeof(BotOwner), nameof(BotOwner.Activate), Type.EmptyTypes);
#else
                    var target = AccessTools.Method(typeof(BotOwner), nameof(BotOwner.method_10));
#endif
                    var prefix = new HarmonyMethod(typeof(PerfTimingPatch).GetMethod("PatchPrefix"));
                    var postfix = new HarmonyMethod(typeof(PerfTimingPatch).GetMethod("PatchPostfix"));
                    harmony.Patch(target, prefix, postfix);
                }
            }

            [PatchPrefix]
            public static void PatchPrefix(out Stopwatch __state)
            {
                __state = new Stopwatch();
                __state.Start();
            }

            [PatchPostfix]
            public static void PatchPostfix(object __instance, Stopwatch __state)
            {
                __state.Stop();
                Logger.LogDebug($"{__instance.GetType()} Activate took {__state.ElapsedMilliseconds}ms");
            }
        }
    }
}
