#if SPT5_IL2CPP
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif
using DrakiaXYZ.Waypoints.Components;
using EFT;
using System.Reflection;

namespace DrakiaXYZ.Waypoints.Patches
{
    public class DebugPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(GameWorld).GetMethod(nameof(GameWorld.OnGameStarted));
        }

        [PatchPrefix]
        public static void PatchPrefix()
        {
            BotZoneDebugComponent.Enable();
#if !SPT5_IL2CPP
            NavMeshDebugComponent.Enable();
#endif
        }
    }
}
