using BepInEx.Configuration;
using Comfort.Common;
using DrakiaXYZ.Waypoints.Components;
using System;

namespace DrakiaXYZ.Waypoints.Helpers
{
    internal class Settings
    {
        private const string GeneralSectionTitle = "General";
        private const string DebugSectionTitle = "Debug";
#if !SPT5_IL2CPP
        private const string ExportSectionTitle = "Export (Requires Debug)";
#endif

        public static ConfigEntry<bool> EnableCustomNavmesh;
#if SPT5_IL2CPP
        public static ConfigEntry<bool> CarveEventProps;
#endif

        public static ConfigEntry<bool> DebugEnabled;
#if !SPT5_IL2CPP
        public static ConfigEntry<bool> ShowNavMesh;
        public static ConfigEntry<float> NavMeshOffset;

        public static ConfigEntry<bool> ExportNavMesh;
#endif

        public static void Init(ConfigFile Config)
        {
            EnableCustomNavmesh = Config.Bind(
                GeneralSectionTitle,
                "EnableCustomNavmesh",
                true,
                "Whether to use custom nav meshes when available"
                );

#if SPT5_IL2CPP
            CarveEventProps = Config.Bind(
                GeneralSectionTitle,
                "CarveEventProps",
                true,
                "Route bots around solid event props on Waypoints meshes. Takes effect next raid.");
#endif

            DebugEnabled = Config.Bind(
                DebugSectionTitle,
                "Debug",
                false,
                "Whether to draw debug objects in-world");
            DebugEnabled.SettingChanged += DebugEnabled_SettingChanged;

#if !SPT5_IL2CPP
            ShowNavMesh = Config.Bind(
                DebugSectionTitle,
                "ShowNavMesh",
                false,
                "Whether to show the navigation mesh");
            ShowNavMesh.SettingChanged += ShowNavMesh_SettingChanged;

            NavMeshOffset = Config.Bind(
                DebugSectionTitle,
                "NavMeshOffset",
                0.02f,
                new ConfigDescription(
                    "The amount to offset the nav mesh so it's more visible over the terrain",
                    new AcceptableValueRange<float>(0f, 2f)
                ));
            NavMeshOffset.SettingChanged += NavMeshOffset_SettingChanged;

            ExportNavMesh = Config.Bind(
                ExportSectionTitle,
                "ExportNavMesh",
                false,
                "Whether to export the nav mesh on map load");
#endif
        }

        private static void DebugEnabled_SettingChanged(object sender, EventArgs e)
        {
            // If no game, do nothing
            if (!Singleton<IBotGame>.Instantiated)
            {
                return;
            }

            if (DebugEnabled.Value)
            {
                BotZoneDebugComponent.Enable();
            }
            else
            {
                BotZoneDebugComponent.Disable();
            }
        }

#if !SPT5_IL2CPP
        private static void ShowNavMesh_SettingChanged(object sender, EventArgs e)
        {
            // If no game, do nothing
            if (!Singleton<IBotGame>.Instantiated)
            {
                return;
            }

            if (ShowNavMesh.Value)
            {
                NavMeshDebugComponent.Enable();
            }
            else
            {
                NavMeshDebugComponent.Disable();
            }
        }

        private static void NavMeshOffset_SettingChanged(object sender, EventArgs e)
        {
            if (ShowNavMesh.Value)
            {
                NavMeshDebugComponent.Disable();
                NavMeshDebugComponent.Enable();
            }
        }
#endif
    }
}
