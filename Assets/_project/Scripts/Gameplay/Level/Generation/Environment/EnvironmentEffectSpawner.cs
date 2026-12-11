using System.Collections.Generic;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public sealed class EnvironmentEffectSpawner
    {
        private readonly Transform _owner;
        private readonly Transform _effectAnchor;
        private readonly SunLightingController _lightingController;
        private readonly List<ParticleSystem> _particles = new();

        public EnvironmentEffectSpawner(
            Transform owner,
            Transform effectAnchor,
            SunLightingController lightingController)
        {
            _owner = owner;
            _effectAnchor = effectAnchor;
            _lightingController = lightingController;
        }

        public GameObject Spawn(EnvironmentEffectDefinition effect)
        {
            if (effect == null)
            {
                return null;
            }

            if (effect.OverrideLighting)
            {
                _lightingController?.Apply(effect.Lighting);
            }

            if (effect.Prefab == null)
            {
                return null;
            }

            Transform anchor =
                effect.FollowTarget &&
                _effectAnchor != null
                    ? _effectAnchor
                    : _owner;

            GameObject instance = Object.Instantiate(effect.Prefab, anchor);

            Transform effectTransform = instance.transform;

            effectTransform.localPosition = effect.TargetOffset;

            effectTransform.localRotation = effect.Prefab.transform.localRotation;

            _particles.Clear();

            instance.GetComponentsInChildren(true, _particles);

            foreach (ParticleSystem particle in _particles)
            {
                particle.Play(true);
            }

            _particles.Clear();

            return instance;
        }
    }
}