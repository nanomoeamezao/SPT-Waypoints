#if SPT5_IL2CPP
using SPTushonka.Reflection.Patching;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#else
using SPT.Reflection.Patching;
#endif
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace DrakiaXYZ.Waypoints.Patches
{
    internal class FindPathPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(BotPathFinderCorePoints).GetMethod(nameof(BotPathFinderCorePoints.FindPath));
        }

        [PatchPrefix]
#if SPT5_IL2CPP
        public static bool PatchPrefix(Vector3 f, Vector3 t, out Il2CppStructArray<Vector3> corners, ref bool __result)
#else
        public static bool PatchPrefix(Vector3 f, Vector3 t, out Vector3[] corners, ref bool __result)
#endif
        {
            NavMeshPath navMeshPath = new NavMeshPath();
            if (NavMesh.CalculatePath(f, t, -1, navMeshPath) && navMeshPath.status != NavMeshPathStatus.PathInvalid)
            {
                corners = navMeshPath.corners;
                __result = true;
            }
            else
            {
                corners = null;
                __result = false;
            }

            return false;
        }
    }
}
