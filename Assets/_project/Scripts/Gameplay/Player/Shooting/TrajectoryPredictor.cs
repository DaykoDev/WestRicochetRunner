using System;
using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Balls;
using WestRicochet.Gameplay.Balls.Collision;
using WestRicochet.Gameplay.Balls.Movement;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Player.Shooting
{
    public sealed class TrajectoryPredictor : MonoBehaviour
    {
        private const int PreviewBounceCount = 1;

        [Header("Settings")]
        [SerializeField] private BallMovementSettings _movementSettings;

        [Header("Trajectory")]
        [SerializeField, Min(0.1f)] private float _maxDistance = 30f;
        [SerializeField, Min(0)] private int _maxPreviewPiercingCount = 3;

        private readonly HashSet<Collider> _ignoredColliders = new();
        private readonly HashSet<IDamageable> _piercedTargets = new();

        private RaycastHit[] _raycastHits;
        private Vector3[] _trajectoryPoints;

        public int PointCount { get; private set; }

        public int MaxPointCount =>
            PreviewBounceCount +
            _maxPreviewPiercingCount +
            2;

        private void Awake()
        {
            if (_movementSettings == null)
            {
                Debug.LogError(
                    "TrajectoryPredictor: MovementSettings is not assigned.",
                    this);

                enabled = false;
                return;
            }

            _raycastHits = new RaycastHit[_movementSettings.CastBufferSize];

            _trajectoryPoints = new Vector3[MaxPointCount];
        }

        public int CalculateTrajectory(
            Vector3 origin,
            Vector3 velocity,
            BallStats stats)
        {
            PointCount = 0;

            float speed = velocity.magnitude;

            if (enabled == false || speed < Mathf.Epsilon)
            {
                return PointCount;
            }

            _ignoredColliders.Clear();
            _piercedTargets.Clear();

            bool isPiercing =
                (stats.Behavior & BallBehavior.Piercing) != 0 &&
                stats.PiercingCount > 0;

            bool isExplosive = (stats.Behavior & BallBehavior.Explosive) != 0;

            int remainingPiercingCount = Mathf.Max(0, stats.PiercingCount);

            int maxBounces = Mathf.Min(stats.MaxBounces, PreviewBounceCount);

            float radiusMultiplier =
                stats.RadiusMultiplier > 0f
                    ? stats.RadiusMultiplier
                    : 1f;

            float collisionRadius = _movementSettings.Radius * radiusMultiplier;

            Vector3 direction = velocity / speed;
            Vector3 simulationOrigin = origin;

            float remainingDistance = _maxDistance;
            int bounceCount = 0;

            _trajectoryPoints[PointCount++] = origin;

            while (remainingDistance > 0f && PointCount < _trajectoryPoints.Length)
            {
                bool hasHit = BallCollisionQuery.TrySphereCast(
                    simulationOrigin,
                    collisionRadius,
                    direction,
                    remainingDistance,
                    _raycastHits,
                    _movementSettings.CollisionMask,
                    out RaycastHit hit,
                    out Vector3 normal,
                    _ignoredColliders);

                if (hasHit == false)
                {
                    _trajectoryPoints[PointCount++] =
                        simulationOrigin +
                        direction * remainingDistance;

                    break;
                }

                float traveledDistance = Mathf.Max(0f, hit.distance);

                Vector3 hitCenter =
                    simulationOrigin +
                    direction * traveledDistance;

                _trajectoryPoints[PointCount++] = hitCenter;

                remainingDistance = Mathf.Max(
                    0f,
                    remainingDistance - traveledDistance);

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

                bool canPierce =
                    isPiercing &&
                    damageable != null &&
                    CanPiercePreview(
                        damageable,
                        remainingPiercingCount);

                if (canPierce)
                {
                    if (_piercedTargets.Add(damageable))
                    {
                        remainingPiercingCount = Mathf.Max(
                            0,
                            remainingPiercingCount - 1);
                    }

                    _ignoredColliders.Add(hit.collider);
                    simulationOrigin = hitCenter;

                    continue;
                }

                if (isExplosive || bounceCount >= maxBounces)
                {
                    break;
                }

                direction = BallRicochet.CalculateDirection(
                    direction,
                    normal,
                    _movementSettings.MinBounceAngle);

                float separation =
                    BallCollisionQuery.GetSeparationDistance(
                        _movementSettings);

                simulationOrigin = hitCenter + normal * separation;

                remainingDistance = Mathf.Max(
                    0f,
                    remainingDistance - separation);

                bounceCount++;

                if (hit.distance <= BallCollisionQuery.ContactEpsilon)
                {
                    break;
                }
            }

            return PointCount;
        }

        private bool CanPiercePreview(IDamageable damageable, int remainingPiercingCount)
        {
            return remainingPiercingCount > 0 || _piercedTargets.Contains(damageable);
        }

        public void GetTrajectoryPoints(Vector3[] destinationArray)
        {
            if (destinationArray == null)
            {
                throw new ArgumentNullException(nameof(destinationArray));
            }

            if (destinationArray.Length < PointCount)
            {
                throw new ArgumentException(
                    "Destination array is smaller than the trajectory point count.",
                    nameof(destinationArray));
            }

            Array.Copy(
                _trajectoryPoints,
                destinationArray,
                PointCount);
        }
    }
}