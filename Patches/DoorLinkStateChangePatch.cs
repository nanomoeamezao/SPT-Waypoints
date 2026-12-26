#if SPT5_IL2CPP
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif
using EFT.Interactive;
using HarmonyLib;
using System.Reflection;

namespace DrakiaXYZ.Waypoints.Patches
{
    internal class DoorLinkStateChangePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(NavMeshDoorLink), nameof(NavMeshDoorLink.OnDoorStateChanged));
        }

        [PatchPrefix]
        public static void PatchPrefix(NavMeshDoorLink __instance, EDoorState prevstate, EDoorState nextstate)
        {
            if (!__instance.ShallTryInteract || prevstate == nextstate) return;

            if (prevstate == EDoorState.Locked || nextstate == EDoorState.Locked)
                DoorCarvers.SetClosed(__instance, nextstate == EDoorState.Locked);
        }

#if SPT5_IL2CPP
        [PatchPostfix]
        public static void PatchPostfix(NavMeshDoorLink __instance) => DoorCarvers.Sync(__instance);
#endif
    }
}
