using UnityEngine;
using UnityEngine.Rendering;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public static class EnvironmentFloorBuilder
    {
        public static void Create(
            EnvironmentGenerationSettings settings,
            EnvironmentBiomeDefinition biome,
            Transform parent,
            float trackLength)
        {
            GameObject floor = new(
                "Environment Floor",
                typeof(MeshFilter),
                typeof(MeshRenderer));

            MeshFilter meshFilter = floor.GetComponent<MeshFilter>();

            meshFilter.sharedMesh = settings.FloorMesh;

            MeshRenderer floorRenderer = floor.GetComponent<MeshRenderer>();

            floorRenderer.sharedMaterial = biome.FloorMaterial;

            float totalWidth =
                settings.TrackWidth +
                biome.Layout.SideGroundWidth * 2f;

            Transform floorTransform = floor.transform;

            floorTransform.SetParent(parent, false);

            floorTransform.localPosition =
                new Vector3(
                    0f,
                    settings.FloorSurfaceOffset,
                    -settings.FloorStartPadding * 0.5f);

            floorTransform.localRotation =
                Quaternion.Euler(
                    90f,
                    0f,
                    0f);

            floorTransform.localScale =
                new Vector3(
                    totalWidth,
                    trackLength +
                    settings.FloorStartPadding +
                    settings.FloorLengthOverlap * 2f,
                    1f);

            floorRenderer.shadowCastingMode =
                ShadowCastingMode.Off;
        }
    }
}