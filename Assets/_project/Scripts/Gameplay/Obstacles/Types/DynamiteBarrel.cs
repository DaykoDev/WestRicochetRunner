using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Effects;
using WestRicochet.Gameplay.Obstacles.Calculations;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Obstacles.Types
{
    public class DynamiteBarrel : Obstacle
    {
        [Header("Explosion")]
        [SerializeField, Min(0f)] private float _explosionRadius = 2.5f;
        [SerializeField, Min(1)] private int _explosionDamage = 6;
        [SerializeField] private LayerMask _obstacleMask;
        [SerializeField, Min(4)] private int _hitBufferSize = 16;

        private readonly HashSet<Obstacle> _damagedObstacles = new();

        private EffectPool _explosionPool;
        private Collider[] _hitBuffer;
        private int _currentExplosionDamage;

        private void Awake()
        {
            _hitBuffer = new Collider[_hitBufferSize];
        }

        public void SetExplosionPool(EffectPool explosionPool)
        {
            _explosionPool = explosionPool;
        }

        protected override void OnConfiguredForLevel(
            int level,
            ObstacleSection section,
            ObstacleHealthCalculator healthCalculator,
            float playerPower)
        {
            _currentExplosionDamage = healthCalculator.Calculate(
                _explosionDamage,
                level,
                section,
                playerPower);
        }

        protected override void OnDied()
        {
            if (_explosionPool != null)
            {
                _explosionPool.Get().PlayAt(transform.position);
            }

            Physics.SyncTransforms();

            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                _explosionRadius,
                _hitBuffer,
                _obstacleMask,
                QueryTriggerInteraction.Ignore);

            _damagedObstacles.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Obstacle other = _hitBuffer[i].GetComponentInParent<Obstacle>();

                if (other == null || other == this || other.IsDestroyed || _damagedObstacles.Add(other) == false)
                {
                    continue;
                }

                other.TakeDamage(_currentExplosionDamage);
            }
        }
    }
}