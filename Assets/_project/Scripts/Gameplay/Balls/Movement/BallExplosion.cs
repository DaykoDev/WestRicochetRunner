using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Effects;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Balls.Movement
{
    public sealed class BallExplosion
    {
        private readonly LayerMask _damageMask;
        private readonly Collider[] _hits;
        private readonly HashSet<IDamageable> _damagedTargets = new();

        private EffectPool _effectPool;

        public BallExplosion(BallMovementSettings settings)
        {
            _damageMask = settings.CollisionMask;
            _hits = new Collider[settings.CastBufferSize];
        }

        public void SetEffectPool(EffectPool effectPool)
        {
            _effectPool = effectPool;
        }

        public void Explode(
            Vector3 position,
            float radius,
            int damage)
        {
            PlayEffect(position);

            if (radius <= 0f || damage <= 0)
            {
                return;
            }

            int hitCount = Physics.OverlapSphereNonAlloc(
                position,
                radius,
                _hits,
                _damageMask,
                QueryTriggerInteraction.Ignore);

            _damagedTargets.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _hits[i];

                if (hit == null)
                {
                    continue;
                }

                IDamageable target =
                    hit.GetComponentInParent<IDamageable>();

                if (target == null ||
                    _damagedTargets.Add(target) == false)
                {
                    continue;
                }

                target.TakeDamage(damage);
            }
        }

        private void PlayEffect(Vector3 position)
        {
            if (_effectPool == null)
            {
                return;
            }

            PooledEffect effect = _effectPool.Get();

            if (effect != null)
            {
                effect.PlayAt(position);
            }
        }
    }
}