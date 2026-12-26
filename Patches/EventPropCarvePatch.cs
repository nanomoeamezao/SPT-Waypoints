#if SPT5_IL2CPP
using DrakiaXYZ.Waypoints.Components;
using DrakiaXYZ.Waypoints.Helpers;
using EFT;
using EFT.Interactive;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace DrakiaXYZ.Waypoints.Patches
{
    internal class EventPropCarvePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            typeof(GameWorld).GetMethod(nameof(GameWorld.OnGameStarted));

        [PatchPrefix]
        public static void PatchPrefix(GameWorld __instance)
        {
            var replacement = __instance.GetComponent<RuntimeNavMeshReplacement>();
            if (replacement == null) return;
            var mesh = replacement.TakeEventMesh();
            if (mesh == null || !Settings.CarveEventProps.Value) return;

            try
            {
                var agent = mesh.buildSettings;
                bool filtered = IL2CPP.il2cpp_resolve_icall("UnityEngine.AI.NavMesh::SamplePositionFilter_Injected") != IntPtr.Zero;
                if (!filtered && agent.agentTypeID != 0)
                {
                    Logger.LogWarning("Skipping event props because this game build cannot sample the injected agent.");
                    return;
                }
                int layers = LayersMaskController.PlayerStaticCollisionsMask;
                var seen = new HashSet<int>();
                Collect<EventEnvironment>();
                Collect<EFT.EventObject>();
                Collect<EFT.Utilities.EventObject>();
                Logger.LogDebug($"Event props blocked on Waypoints mesh: {replacement.EventBlockers.Count}");

                void Collect<T>() where T : Component
                {
                    foreach (var root in UnityEngine.Object.FindObjectsOfType<T>())
                    foreach (var part in root.GetComponentsInChildren<Collider>())
                    {
                        if (part == null || !part.enabled || part.isTrigger || !seen.Add(part.GetInstanceID())
                            || (layers & (1 << part.gameObject.layer)) == 0
                            || part.GetComponentInParent<WorldInteractiveObject>() != null
                            || part.GetComponentInParent<ExfiltrationDoor>() != null) continue;

                        var bounds = part.bounds;
                        var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                        bool found = filtered
                            ? NavMesh.SamplePositionFilter(bottom, out var hit, agent.agentHeight, agent.agentTypeID, NavMesh.AllAreas)
                            : NavMesh.SamplePosition(bottom, out hit, agent.agentHeight, NavMesh.AllAreas);
                        if (!found || bounds.max.y <= hit.position.y + agent.agentClimb
                            || bounds.min.y >= hit.position.y + agent.agentHeight
                            || !TryLocalBox(part, out var center, out var size)) continue;

                        var child = new GameObject("WaypointsEventPropCarver");
                        replacement.EventBlockers.Add(child);
                        child.transform.SetParent(part.transform, false);
                        var obstacle = child.AddComponent<NavMeshObstacle>();
                        obstacle.shape = NavMeshObstacleShape.Box;
                        obstacle.center = center;
                        obstacle.size = size;
                        obstacle.carveOnlyStationary = true;
                        obstacle.carvingTimeToStationary = 0f;
                        obstacle.carving = true;
                        if (!obstacle.isActiveAndEnabled || !obstacle.carving)
                            throw new InvalidOperationException($"Inactive event obstacle on {part.name}");
                    }
                }
            }
            catch (Exception ex)
            {
                replacement.ClearEventBlockers();
                Logger.LogError($"Event obstacle setup failed: {ex}");
            }
        }

        private static bool TryLocalBox(Collider part, out Vector3 center, out Vector3 size)
        {
            var box = part.TryCast<BoxCollider>();
            if (box != null)
            {
                center = box.center;
                size = box.size;
                return true;
            }
            var sphere = part.TryCast<SphereCollider>();
            if (sphere != null)
            {
                center = sphere.center;
                size = Vector3.one * (2f * sphere.radius);
                return true;
            }
            var capsule = part.TryCast<CapsuleCollider>();
            if (capsule != null)
            {
                center = capsule.center;
                size = Vector3.one * (2f * capsule.radius);
                size[capsule.direction] = Mathf.Max(capsule.height, size.x);
                return true;
            }
            var mesh = part.TryCast<MeshCollider>()?.sharedMesh;
            if (mesh != null)
            {
                center = mesh.bounds.center;
                size = mesh.bounds.size;
                return true;
            }
            center = size = default;
            return false;
        }
    }
}
#endif
