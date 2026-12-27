#if SPT5_IL2CPP
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif
using Comfort.Common;
using DrakiaXYZ.Waypoints.Helpers;
using EFT;
using HarmonyLib;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
#if SPT5_IL2CPP
using DrakiaXYZ.Waypoints.Components;
using System.Security.Cryptography;
#endif

namespace DrakiaXYZ.Waypoints.Patches
{
    public class WaypointPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotsController), nameof(BotsController.Init));
        }

        /// <summary>
        /// 
        /// </summary>
        [PatchPrefix]
        private static void PatchPrefix()
        {
            var gameWorld = Singleton<GameWorld>.Instance;
            if (gameWorld == null)
            {
                Logger.LogError("BotController::Init called, but GameWorld doesn't exist");
                return;
            }

            if (Settings.EnableCustomNavmesh.Value)
            {
                InjectNavmesh(gameWorld);
            }
        }

        private static void InjectNavmesh(GameWorld gameWorld)
        {
            // First we load the asset from the bundle
            string mapName = gameWorld.LocationId.ToLowerInvariant();

            // Standardize Factory
            if (mapName.StartsWith("factory4"))
            {
                mapName = "factory4";
            }
#if !SPT5_IL2CPP
            // Standardize Ground Zero
            if (mapName.StartsWith("sandbox"))
            {
                mapName = "sandbox";
            }
#endif

            string navMeshFilename = mapName + "-navmesh.bundle";
            string navMeshPath = Path.Combine(new string[] { WaypointsPlugin.NavMeshFolder, navMeshFilename });
            if (!File.Exists(navMeshPath))
            {
#if SPT5_IL2CPP
                if (mapName == "sandbox_high" && File.Exists(Path.Combine(WaypointsPlugin.NavMeshFolder, "sandbox-navmesh.bundle")))
                    Logger.LogWarning("Rejected Ground Zero bundle sandbox-navmesh.bundle for Sandbox_high. Keeping stock navigation.");
#endif
                return;
            }

#if SPT5_IL2CPP
            string expected = mapName switch
            {
                "bigmap" => "BF1F07535573F558043B0219D6114EE3E631192338AEC763E672E01041A74968",
                "sandbox" => "4475D8B9D1033799B17E8109FCADAC9E529CB2A5623D2C891D5E5C3E81CB2FDD",
                "sandbox_high" => "F1FD6A1FFE9D59C91EA616BFB924E65F7681D8F88AC62D54907716FF3D619F85",
                _ => null
            };
            if (expected != null)
            {
                using var input = File.OpenRead(navMeshPath);
                if (VersionChecker.TarkovVersion.BuildVersion != 48982 || System.Convert.ToHexString(SHA256.HashData(input)) != expected)
                {
                    string location = mapName == "bigmap" ? "Customs" : "Ground Zero";
                    Logger.LogWarning($"Rejected {location} bundle {navMeshFilename} for EFT 48982. Keeping stock navigation.");
                    return;
                }
            }
            // LoadFromFile is stripped. The retained getter calls Unity's
            // GetAssetBundleBlocking, so bots still see the navmesh before Init.
            var request = AssetBundle.LoadFromFileAsync(navMeshPath);
            var bundle = request?.assetBundle;
#else
            var bundle = AssetBundle.LoadFromFile(navMeshPath);
#endif
            if (bundle == null)
            {
                Logger.LogError($"Error loading navMeshBundle: {navMeshPath}");
                return;
            }

            bool discardAssets = true;
            try
            {
                var assets = bundle.LoadAllAssets(typeof(NavMeshData));
                if (assets == null || assets.Length == 0)
                {
                    Logger.LogError($"Bundle did not contain a NavMeshData asset: {navMeshPath}");
                    return;
                }

#if SPT5_IL2CPP
                var navMeshData = assets[0]?.TryCast<NavMeshData>();
#else
                var navMeshData = assets[0] as NavMeshData;
#endif
                if (navMeshData == null)
                {
                    Logger.LogError($"Bundle did not contain a NavMeshData asset as first export: {navMeshPath}");
                    return;
                }

#if SPT5_IL2CPP
                var replacement = gameWorld.GetComponent<RuntimeNavMeshReplacement>();
                if (replacement != null) return;
                replacement = gameWorld.gameObject.AddComponent<RuntimeNavMeshReplacement>();
                if (!replacement.Apply(navMeshData))
                {
                    Logger.LogWarning($"No compatible replacement for {mapName}. Keeping stock navigation.");
                    return;
                }
#else
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(navMeshData);
#endif
                discardAssets = false;
                Logger.LogDebug($"Injected custom navmesh: {navMeshPath}");
            }
            finally
            {
                bundle.Unload(discardAssets);
            }
        }
    }
}
