#if SPT5_IL2CPP
using System;
using System.Collections.Generic;
using EFT;
using Il2CppInterop.Runtime.Attributes;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DrakiaXYZ.Waypoints.Components
{
    // Unity 6 strips RemoveAllNavMeshData in EFT. Replace registered surfaces
    // through their retained lifecycle API, and own the new handle until exit.
    public sealed class RuntimeNavMeshReplacement : MonoBehaviour
    {
        private const int CustomsAgent = 1479372276;
        private const int GroundZeroAgent = -1923039037;
        private readonly List<NavMeshSurface> removed = new List<NavMeshSurface>();
        private NavMeshDataInstance instance;
        private NavMeshData pendingEventMesh;
        internal readonly List<GameObject> EventBlockers = new List<GameObject>();

        public RuntimeNavMeshReplacement(IntPtr pointer) : base(pointer) { }

        [HideFromIl2Cpp]
        public bool Apply(NavMeshData data)
        {
            if (instance.valid) return false;
            var world = GetComponent<GameWorld>();
            var map = world == null ? null : world.LocationId?.ToLowerInvariant();
            bool customs = map == "bigmap";
            bool groundZero = map is "sandbox" or "sandbox_high";
            int agent = customs ? CustomsAgent : groundZero ? GroundZeroAgent : 0;
            if (data.buildSettings.agentTypeID != agent || customs && data.name != "Waypoints-Customs-48982"
                || groundZero && (data.name != $"Waypoints-{map}-48982" || !GroundZeroGrid(data)))
                return false;
            var surfaces = NavMeshSurface.activeSurfaces;
            for (int i = 0; i < surfaces.Count; i++)
            {
                var surface = surfaces[i];
                if (surface == null || !surface.navMeshDataInstance.valid) continue;
                if ((customs || groundZero) && (surface.agentTypeID != agent || surface.navMeshData == null
                    || surface.navMeshData.name != (customs ? "NavMesh-Main_Customs" : "NavMesh-Global")
                    || groundZero && !GroundZeroGrid(surface.navMeshData) || removed.Count != 0
                    || surface.m_LastPosition != Vector3.zero || surface.m_LastRotation != Quaternion.identity))
                {
                    removed.Clear();
                    return false;
                }
                if (surface.agentTypeID == agent) removed.Add(surface);
            }
            if (removed.Count == 0) return false;

            try
            {
                // Add first: a rejected asset must never leave the map without navigation.
                instance = NavMesh.AddNavMeshData(data, Vector3.zero, Quaternion.identity);
                if (!instance.valid) throw new InvalidOperationException("Custom navmesh registration failed");
                foreach (var surface in removed) surface.RemoveData();
                if ((customs || groundZero) && (removed[0].navMeshDataInstance.valid
                    || !(customs ? CustomsRoutesReady() : GroundZeroRoutesReady())))
                {
                    Restore();
                    return false;
                }
                pendingEventMesh = data;
                return true;
            }
            catch
            {
                Restore();
                throw;
            }
        }

        [HideFromIl2Cpp]
        private static bool GroundZeroGrid(NavMeshData data)
        {
            var settings = data.buildSettings;
            return settings.agentTypeID == GroundZeroAgent && settings.tileSize == 256
                && Mathf.Abs(settings.voxelSize - .07f) < .00001f;
        }

        [HideFromIl2Cpp]
        private static bool GroundZeroRoutesReady()
        {
            return NavMesh.SamplePosition(new Vector3(72.81f, 14.18f, 5.446f), out _, 1.25f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(new Vector3(57.487f, 23.474f, 229.566f), out _, 1.25f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(new Vector3(38.7f, 23.48f, 147.19f), out _, 1.25f, NavMesh.AllAreas)
                && RoundTrip(new Vector3(50.84f, 23.37f, 151.53f), new Vector3(45.2f, 30.92f, 147.2f));
        }

        [HideFromIl2Cpp]
        private static bool CustomsRoutesReady()
        {
            return NavMesh.SamplePosition(new Vector3(-216.552f, -1.462f, -2.106f), out _, 1.25f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(new Vector3(587.85f, 8.89f, 141.95f), out _, 1.25f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(new Vector3(363.248f, 12.698f, 155.594f), out _, 1.25f, NavMesh.AllAreas)
                && RoundTrip(new Vector3(654.804f, 1.128f, -164.44f), new Vector3(614.44f, -.44f, -102.62f));
        }

        [HideFromIl2Cpp]
        private static bool RoundTrip(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(from, out var start, .4f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out var end, .4f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete
                && NavMesh.CalculatePath(end.position, start.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        [HideFromIl2Cpp]
        internal NavMeshData TakeEventMesh()
        {
            var data = pendingEventMesh;
            pendingEventMesh = null;
            return instance.valid ? data : null;
        }

        [HideFromIl2Cpp]
        internal void ClearEventBlockers()
        {
            foreach (var blocker in EventBlockers)
            {
                if (blocker == null) continue;
                blocker.SetActive(false);
                Destroy(blocker);
            }
            EventBlockers.Clear();
        }

        private void OnDestroy() => Restore();

        [HideFromIl2Cpp]
        private void Restore()
        {
            pendingEventMesh = null;
            if (instance.valid) instance.Remove();
            foreach (var surface in removed)
                if (surface != null && surface.isActiveAndEnabled && !surface.navMeshDataInstance.valid) surface.AddData();
            removed.Clear();
            ClearEventBlockers();
        }
    }
}
#endif
