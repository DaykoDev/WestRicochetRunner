using UnityEngine;

namespace WestRicochet.Gameplay.Level.Sections
{
    public sealed class TrackSectionVisuals : MonoBehaviour
    {
        [Header("Track")]
        [SerializeField] private Renderer _trackRenderer;

        [Header("Curbs")]
        [SerializeField] private Renderer[] _curbRenderers;

        public void ApplyMaterials(Material trackMaterial, Material curbMaterial)
        {
            SetMaterial(_trackRenderer, trackMaterial);

            if (_curbRenderers == null)
            {
                return;
            }

            foreach (Renderer curbRenderer in _curbRenderers)
            {
                SetMaterial(curbRenderer, curbMaterial);
            }
        }

        private static void SetMaterial(Renderer target, Material material)
        {
            if (target == null || material == null)
            {
                return;
            }

            target.sharedMaterial = material;
        }
    }
}