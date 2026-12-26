using UnityEngine.AI;
#if SPT5_IL2CPP
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Collections.Generic;
using System.Reflection;
#endif

namespace DrakiaXYZ.Waypoints.Patches
{
    internal static class DoorCarvers
    {
        private static bool keepClosedEnabled = true;

        internal static void SetClosed(NavMeshDoorLink link, bool locked)
        {
            var obstacle = link.Carver_Closed;
            if (obstacle == null) return;
            obstacle.carving = locked;
            obstacle.enabled = locked || keepClosedEnabled;
        }

        internal static void SetBlocker(NavMeshObstacle obstacle, bool blocked)
        {
            if (obstacle == null) return;
            obstacle.carving = blocked;
#if SPT5_IL2CPP
            obstacle.enabled = blocked;
#endif
        }

#if SPT5_IL2CPP
        private static readonly HashSet<int> tracked = new HashSet<int>();
        private static int controllerId;

        internal static void Begin(BotDoorsController controller)
        {
            if (controllerId == controller.GetInstanceID()) return;
            controllerId = controller.GetInstanceID();
            tracked.Clear();
            var plugins = IL2CPPChainloader.Instance?.Plugins;
            keepClosedEnabled = plugins == null || plugins.ContainsKey("com.chazut.orbit")
                || plugins.ContainsKey("com.fums.pathingfixes");
        }

        internal static void Track(NavMeshDoorLink link)
        {
            var opened = link.Carver_Opened;
            var breached = link.Carver_Breached;
            if (opened == null || breached == null || !opened.enabled || !breached.enabled) return;
            tracked.Add(link.GetInstanceID());
            Sync(link);
        }

        internal static void Sync(NavMeshDoorLink link, bool starting = false)
        {
            if (link == null || !tracked.Contains(link.GetInstanceID())) return;
            var opened = link.Carver_Opened;
            var breached = link.Carver_Breached;
            if (opened != null) opened.enabled = starting || opened.carving;
            if (breached != null) breached.enabled = starting || breached.carving;
        }
#endif
    }

#if SPT5_IL2CPP
    internal class DoorLinkCarvePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(NavMeshDoorLink), nameof(NavMeshDoorLink.Carve));

        [PatchPostfix]
        public static void PatchPostfix(NavMeshDoorLink __instance) => DoorCarvers.Sync(__instance, true);
    }

    internal class DoorLinkCarveOffPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(NavMeshDoorLink), nameof(NavMeshDoorLink.CarveOff));

        [PatchPostfix]
        public static void PatchPostfix(NavMeshDoorLink __instance) => DoorCarvers.Sync(__instance);
    }
#endif
}
