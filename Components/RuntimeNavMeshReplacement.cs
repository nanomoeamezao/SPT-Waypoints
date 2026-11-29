#if SPT5_IL2CPP
using System;
using System.Collections.Generic;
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
        private readonly List<NavMeshSurface> removed = new List<NavMeshSurface>();
        private NavMeshDataInstance instance;

        public RuntimeNavMeshReplacement(IntPtr pointer) : base(pointer) { }

        [HideFromIl2Cpp]
        public bool Apply(NavMeshData data)
        {
            var surfaces = NavMeshSurface.activeSurfaces;
            for (int i = 0; i < surfaces.Count; i++)
            {
                var surface = surfaces[i];
                if (surface != null && surface.agentTypeID == 0 && surface.navMeshDataInstance.valid)
                    removed.Add(surface);
            }
            if (removed.Count == 0) return false;

            try
            {
                // Add first: a rejected asset must never leave the map without navigation.
                instance = NavMesh.AddNavMeshData(data, Vector3.zero, Quaternion.identity);
                if (!instance.valid) throw new InvalidOperationException("Custom navmesh registration failed");
                foreach (var surface in removed) surface.RemoveData();
                return true;
            }
            catch
            {
                Restore();
                throw;
            }
        }

        private void OnDestroy() => Restore();

        [HideFromIl2Cpp]
        private void Restore()
        {
            if (instance.valid) instance.Remove();
            foreach (var surface in removed)
                if (surface != null && surface.isActiveAndEnabled) surface.AddData();
            removed.Clear();
        }
    }
}
#endif
