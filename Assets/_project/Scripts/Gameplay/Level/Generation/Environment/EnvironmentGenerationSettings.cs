using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [CreateAssetMenu(
        fileName = nameof(EnvironmentGenerationSettings),
        menuName = "Game/Level Generation/Environment Generation Settings")]
    public sealed class EnvironmentGenerationSettings : ScriptableObject
    {
        [Header("Biomes")]
        [SerializeField] private EnvironmentBiomeDefinition[] _biomes;
        [SerializeField, Min(1)] private int _randomBiomeFromLevel = 30;

        [Header("Floor")]
        [SerializeField] private Mesh _floorMesh;
        [SerializeField, Min(1f)] private float _trackWidth = 6f;
        [SerializeField] private float _floorSurfaceOffset = 0.02f;
        [SerializeField, Min(0f)] private float _floorLengthOverlap = 0.1f;
        [SerializeField, Min(0f)] private float _floorStartPadding = 10f;

        [Header("Random Effects")]
        [SerializeField, Min(0)] private int _noEffectWeight = 3;

        [SerializeField] private EnvironmentEffectDefinition[] _effects;

        public Mesh FloorMesh => _floorMesh;
        public float TrackWidth => _trackWidth;
        public float FloorSurfaceOffset => _floorSurfaceOffset;
        public float FloorLengthOverlap => _floorLengthOverlap;
        public float FloorStartPadding => _floorStartPadding;

        public EnvironmentBiomeDefinition SelectBiome(
            int level,
            Random random)
        {
            List<EnvironmentBiomeDefinition> unlocked = new();

            if (_biomes != null)
            {
                foreach (EnvironmentBiomeDefinition biome in _biomes)
                {
                    if (biome != null && biome.IsUnlocked(level))
                    {
                        unlocked.Add(biome);
                    }
                }
            }

            if (unlocked.Count == 0)
            {
                return null;
            }

            if (level >= _randomBiomeFromLevel)
            {
                return unlocked[random.Next(unlocked.Count)];
            }

            EnvironmentBiomeDefinition selected = unlocked[0];

            for (int i = 1; i < unlocked.Count; i++)
            {
                if (unlocked[i].MinLevel > selected.MinLevel)
                {
                    selected = unlocked[i];
                }
            }

            return selected;
        }

        public EnvironmentEffectDefinition SelectEffect(int level, Random random)
        {
            if (_effects == null)
            {
                return null;
            }

            int totalWeight = _noEffectWeight;

            foreach (EnvironmentEffectDefinition effect in _effects)
            {
                if (effect != null && effect.IsAvailable(level))
                {
                    totalWeight += effect.SelectionWeight;
                }
            }

            if (totalWeight <= 0)
            {
                return null;
            }

            int roll = random.Next(totalWeight);

            if (roll < _noEffectWeight)
            {
                return null;
            }

            roll -= _noEffectWeight;

            foreach (EnvironmentEffectDefinition effect in _effects)
            {
                if (effect == null || effect.IsAvailable(level) == false)
                {
                    continue;
                }

                roll -= effect.SelectionWeight;

                if (roll < 0)
                {
                    return effect;
                }
            }

            return null;
        }

        private void OnValidate()
        {
            const float MinTrackWidth = 0.01f;

            _trackWidth = Mathf.Max(MinTrackWidth, _trackWidth);
            _floorLengthOverlap = Mathf.Max(0f, _floorLengthOverlap);
            _floorStartPadding = Mathf.Max(0f, _floorStartPadding);
            _noEffectWeight = Mathf.Max(0, _noEffectWeight);
            _randomBiomeFromLevel = Mathf.Max(1, _randomBiomeFromLevel);

            if (_biomes != null)
            {
                foreach (EnvironmentBiomeDefinition biome in _biomes)
                {
                    biome?.ClampAndBake();
                }
            }

            if (_effects != null)
            {
                foreach (EnvironmentEffectDefinition effect in _effects)
                {
                    effect?.ClampValues();
                }
            }
        }
    }
}