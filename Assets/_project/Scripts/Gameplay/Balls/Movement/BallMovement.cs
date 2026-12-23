using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Balls.Collision;
using WestRicochet.Gameplay.Effects;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Balls.Movement
{
    public sealed class BallMovement
    {
        private readonly Ball _ball;
        private readonly Transform _transform;
        private readonly BallMovementSettings _settings;
        private readonly BallCollisionResolver _collisionResolver;
        private readonly BallGateInteraction _gateInteraction;
        private readonly BallExplosion _explosion;

        private readonly HashSet<IDamageable> _piercedTargets = new();
        private readonly HashSet<IDamageable> _comboHitTargets = new();

        private BallStats _stats;
        private Vector3 _direction;

        private float _launchSpeed;
        private float _effectiveSpeed;
        private float _pendingDistance;
        private float _planeY;

        private int _bounceCount;
        private int _remainingPiercingCount;
        private int _ricochetComboStep;

        private IDamageable _lastDamaged;

        public BallMovement(
            Ball ball,
            Transform ballTransform,
            BallMovementSettings settings,
            BallCollisionResolver collisionResolver)
        {
            _ball = ball;
            _transform = ballTransform;
            _settings = settings;
            _collisionResolver = collisionResolver;

            _gateInteraction = new BallGateInteraction(settings);
            _explosion = new BallExplosion(settings);
        }
        
        public event Action<Vector3> Ricocheted;
        public event Action BouncesExhausted;

        public Vector3 Direction => _direction;

        public void SetExplosionEffectPool(EffectPool effectPool)
        {
            _explosion.SetEffectPool(effectPool);
        }

        public void Launch(Vector3 velocity, BallStats stats)
        {
            _stats = stats;
            _planeY = _transform.position.y;

            if (_stats.RadiusMultiplier <= 0f)
            {
                _stats.RadiusMultiplier = 1f;
            }

            _stats.MaxBounces = Mathf.Clamp(_stats.MaxBounces, 0, _settings.MaxSupportedBounces);

            _launchSpeed = velocity.magnitude;
            _effectiveSpeed = _launchSpeed;
            _direction = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;

            _bounceCount = 0;
            _lastDamaged = null;
            _pendingDistance = 0f;
            _ricochetComboStep = 0;

            bool hasPiercing = (_stats.Behavior & BallBehavior.Piercing) != 0;

            _remainingPiercingCount = hasPiercing
                ? Mathf.Max(0, _stats.PiercingCount)
                : 0;

            _piercedTargets.Clear();
            _comboHitTargets.Clear();

            _collisionResolver.SetRadius(_settings.Radius * _stats.RadiusMultiplier);

            _collisionResolver.Reset();
        }

        public void Tick(float deltaTime)
        {
            float distance = _effectiveSpeed * deltaTime + _pendingDistance;

            _pendingDistance = 0f;

            Move(distance, deltaTime);

            Vector3 position = _transform.position;
            position.y = _planeY;
            _transform.position = position;
        }

        public void Stop()
        {
            _pendingDistance = 0f;
        }

        public void Reset()
        {
            _stats = default;
            _direction = Vector3.zero;

            _launchSpeed = 0f;
            _effectiveSpeed = 0f;
            _pendingDistance = 0f;

            _bounceCount = 0;
            _remainingPiercingCount = 0;
            _ricochetComboStep = 0;
            _lastDamaged = null;

            _piercedTargets.Clear();
            _comboHitTargets.Clear();
            _collisionResolver.Reset();
        }

        private void Move(float distance, float deltaTime)
        {
            bool hasPiercing = (_stats.Behavior & BallBehavior.Piercing) != 0;

            _collisionResolver.PrepareStep(hasPiercing && _remainingPiercingCount > 0);

            float remainingDistance = distance;
            int collisionCount = 0;

            while (remainingDistance > 0f && collisionCount < _settings.MaxCollisionsPerStep)
            {
                bool hasHit = _collisionResolver.TryGetCollision(
                    _direction,
                    remainingDistance,
                    out RaycastHit hit,
                    out Vector3 normal);

                if (hasHit == false)
                {
                    MoveWithoutCollision(remainingDistance);
                    return;
                }

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

                bool canPierce = CanPierce(damageable);

                bool hasNoMovementProgress = hit.distance <= BallCollisionQuery.ContactEpsilon;

                if (hasNoMovementProgress &&
                    collisionCount > 0 &&
                    canPierce == false)
                {
                    Stop();
                    return;
                }

                MoveToCollision(hit);

                remainingDistance -= Mathf.Max(
                    0f,
                    hit.distance);

                _collisionResolver.RegisterContact(hit.collider);

                if (canPierce)
                {
                    ApplyPiercingHit(damageable);
                    collisionCount++;
                    continue;
                }

                bool isExplosive = (_stats.Behavior & BallBehavior.Explosive) != 0;

                if (isExplosive)
                {
                    Explode();
                    BouncesExhausted?.Invoke();
                    return;
                }

                ApplyDamage(damageable);
                ApplyRicochet(normal);

                _bounceCount++;
                collisionCount++;

                Ricocheted?.Invoke(_transform.position);

                float separation = _collisionResolver.Separate(normal);

                remainingDistance = Mathf.Max(
                    0f,
                    remainingDistance - separation);

                if (_bounceCount > _stats.MaxBounces)
                {
                    BouncesExhausted?.Invoke();
                    return;
                }

                if (hasNoMovementProgress)
                {
                    Stop();
                    return;
                }
            }

            float maxPendingDistance = _effectiveSpeed * deltaTime;

            _pendingDistance = Mathf.Min(remainingDistance,maxPendingDistance);
        }

        private bool CanPierce(IDamageable damageable)
        {
            if ((_stats.Behavior & BallBehavior.Piercing) == 0 || damageable == null)
            {
                return false;
            }

            return _remainingPiercingCount > 0 || _piercedTargets.Contains(damageable);
        }

        private void ApplyPiercingHit(IDamageable damageable)
        {
            if (damageable == null || _piercedTargets.Add(damageable) == false)
            {
                return;
            }

            _remainingPiercingCount = Mathf.Max(
                0,
                _remainingPiercingCount - 1);

            DealDirectDamage(damageable);

            if ((_stats.Behavior & BallBehavior.Explosive) != 0)
            {
                Explode();
            }
        }

        private void Explode()
        {
            _explosion.Explode(
                _transform.position,
                _stats.ExplosionRadius,
                _stats.ExplosionDamage);
        }

        private void MoveWithoutCollision(float distance)
        {
            Vector3 startPosition = _transform.position;
            Vector3 endPosition = startPosition + _direction * distance;

            _gateInteraction.ChargeAlongSegment(_ball, startPosition, endPosition);

            _transform.position = endPosition;
        }

        private void MoveToCollision(RaycastHit hit)
        {
            float traveledDistance = Mathf.Max(0f, hit.distance);

            Vector3 hitCenter = _transform.position + _direction * traveledDistance;

            _gateInteraction.ChargeAlongSegment(_ball, _transform.position, hitCenter);

            _transform.position = hitCenter;
        }

        private void ApplyDamage(IDamageable damageable)
        {
            if (damageable == null)
            {
                _lastDamaged = null;
                return;
            }

            if (_comboHitTargets.Contains(damageable))
            {
                _ricochetComboStep = 0;
            }

            if (ReferenceEquals(damageable, _lastDamaged))
            {
                return;
            }

            DealDirectDamage(damageable);
            _lastDamaged = damageable;
        }

        private void DealDirectDamage(IDamageable damageable)
        {
            int damage = GetDirectDamage(damageable);
            damageable.TakeDamage(damage);
        }

        private int GetDirectDamage(IDamageable damageable)
        {
            bool isNewTarget = _comboHitTargets.Add(damageable);

            if (isNewTarget == false)
            {
                _ricochetComboStep = 0;
                return _stats.Damage;
            }

            int comboLevel = _stats.RicochetComboLevel;

            if (comboLevel <= 0)
            {
                return _stats.Damage;
            }

            long bonus =
                (long)_ricochetComboStep *
                comboLevel *
                Math.Max(
                    1,
                    _stats.RicochetComboDamagePerLevel);

            _ricochetComboStep = Mathf.Min(
                _ricochetComboStep + 1,
                Mathf.Max(
                    1,
                    _stats.MaxRicochetComboSteps));

            long result = _stats.Damage + bonus;

            if (result >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return (int)Math.Max(0, result);
        }

        private void ApplyRicochet(Vector3 normal)
        {
            _direction = BallRicochet.CalculateDirection(_direction, normal, _settings.MinBounceAngle);

            float maxSpeed = _launchSpeed * _settings.MaxSpeedMultiplierAfterRicochet;

            _effectiveSpeed = Mathf.Min(_effectiveSpeed * _settings.SpeedMultiplierAfterRicochet, maxSpeed);
        }
    }
}