using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public static class EnvironmentBoundsUtility
    {
        public static bool TryGetPrefabLocalBounds(GameObject prefab, out Bounds combinedBounds)
        {
            combinedBounds = default;

            if (prefab == null)
            {
                return false;
            }

            MeshFilter[] meshFilters = prefab.GetComponentsInChildren<MeshFilter>(true);

            Transform root = prefab.transform;
            bool isInitialized = false;

            foreach (MeshFilter meshFilter in meshFilters)
            {
                if (meshFilter == null ||
                    meshFilter.sharedMesh == null ||
                    meshFilter.GetComponent<MeshRenderer>() == null)
                {
                    continue;
                }

                Matrix4x4 meshToRoot =
                    root.worldToLocalMatrix *
                    meshFilter.transform.localToWorldMatrix;

                Bounds meshBounds = TransformBounds(meshFilter.sharedMesh.bounds, meshToRoot);

                if (isInitialized == false)
                {
                    combinedBounds = meshBounds;
                    isInitialized = true;
                }
                else
                {
                    combinedBounds.Encapsulate(meshBounds.min);
                    combinedBounds.Encapsulate(meshBounds.max);
                }
            }

            return isInitialized;
        }

        public static Bounds TransformBounds(
            Bounds bounds,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale)
        {
            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

            return TransformBounds(bounds, matrix);
        }

        public static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
        {
            Vector3 center = matrix.MultiplyPoint3x4(bounds.center);

            Vector3 extents = bounds.extents;

            Vector3 newExtents = new(
                Mathf.Abs(matrix.m00) * extents.x +
                Mathf.Abs(matrix.m01) * extents.y +
                Mathf.Abs(matrix.m02) * extents.z,

                Mathf.Abs(matrix.m10) * extents.x +
                Mathf.Abs(matrix.m11) * extents.y +
                Mathf.Abs(matrix.m12) * extents.z,

                Mathf.Abs(matrix.m20) * extents.x +
                Mathf.Abs(matrix.m21) * extents.y +
                Mathf.Abs(matrix.m22) * extents.z);

            return new Bounds(center, newExtents * 2f);
        }
    }
}