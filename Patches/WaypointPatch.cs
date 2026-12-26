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
            string mapName = gameWorld.LocationId.ToLower();

            // Standardize Factory
            if (mapName.StartsWith("factory4"))
            {
                mapName = "factory4";
            }
            // Standardize Ground Zero
            if (mapName.StartsWith("sandbox"))
            {
                mapName = "sandbox";
            }

            string navMeshFilename = mapName + "-navmesh.bundle";
            string navMeshPath = Path.Combine(new string[] { WaypointsPlugin.NavMeshFolder, navMeshFilename });
            if (!File.Exists(navMeshPath))
            {
                return;
            }

#if SPT5_IL2CPP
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

            bool discardAssets = false;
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
                    discardAssets = true;
                    Logger.LogWarning($"No replaceable default-agent NavMeshSurface found for {mapName}; keeping the game's navigation data.");
                    return;
                }
#else
                NavMesh.RemoveAllNavMeshData();
                NavMesh.AddNavMeshData(navMeshData);
#endif
                Logger.LogDebug($"Injected custom navmesh: {navMeshPath}");
            }
            finally
            {
                bundle.Unload(discardAssets);
            }
        }
    }
}
