using System.Collections.Generic;
using UnityEngine;
using WestRicochet.Gameplay.Obstacles;
using WestRicochet.Gameplay.Obstacles.Core;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    public sealed class EnvironmentBounceAnimator
    {
        private readonly List<Entry> _entries = new();
        private readonly List<ObstacleVisualFeedback> _obstacleVisuals = new();

        private EnvironmentBounceSettings _settings;
        private float _elapsedTime;
        private bool _isPlaying;

        private readonly struct Entry
        {
            public readonly Transform Transform;
            public readonly Vector3 BasePosition;
            public readonly Quaternion BaseRotation;
            public readonly Vector3 BaseScale;
            public readonly Vector3 BasePivot;

            public Entry(Transform transform, Bounds localBounds)
            {
                Transform = transform;

                BasePosition = transform.localPosition;
                BaseRotation = transform.localRotation;
                BaseScale = transform.localScale;

                BasePivot = new Vector3(
                    localBounds.center.x,
                    localBounds.min.y,
                    localBounds.center.z);
            }
        }

        public void Prepare(
            IReadOnlyList<EnvironmentPropPlacer.SpawnedProp> props,
            IReadOnlyList<Obstacle> obstacles,
            EnvironmentBounceSettings settings)
        {
            Stop();

            if (settings == null)
            {
                return;
            }

            _settings = settings;
            _elapsedTime = 0f;

            RegisterProps(props);
            RegisterObstacles(obstacles);

            _isPlaying = false;
        }

        public void Tick(float deltaTime)
        {
            if (_isPlaying == false)
            {
                return;
            }

            _elapsedTime += deltaTime;

            float timePhase =
                _elapsedTime *
                _settings.CyclesPerSecond *
                Mathf.PI *
                2f;

            float wave = Mathf.Sin(timePhase);

            float verticalScale =
                1f +
                wave *
                _settings.VerticalAmplitude;

            float horizontalScale =
                1f -
                wave *
                _settings.HorizontalAmplitude;

            UpdateProps(horizontalScale, verticalScale);

            UpdateObstacles(horizontalScale, verticalScale);
        }

        public void SetPlaying(bool isPlaying)
        {
            _isPlaying =
                isPlaying &&
                _settings != null &&
                _settings.CyclesPerSecond > 0f &&
                (_entries.Count > 0 ||
                 _obstacleVisuals.Count > 0);
        }

        public void Stop()
        {
            _isPlaying = false;

            foreach (Entry entry in _entries)
            {
                if (entry.Transform == null)
                {
                    continue;
                }

                entry.Transform.localPosition = entry.BasePosition;
                entry.Transform.localScale = entry.BaseScale;
            }

            foreach (ObstacleVisualFeedback visual in _obstacleVisuals)
            {
                if (visual != null)
                {
                    visual.ResetBounce();
                }
            }

            _entries.Clear();
            _obstacleVisuals.Clear();

            _settings = null;
            _elapsedTime = 0f;
        }

        private void RegisterProps(IReadOnlyList<EnvironmentPropPlacer.SpawnedProp> props)
        {
            if (props == null)
            {
                return;
            }

            foreach (EnvironmentPropPlacer.SpawnedProp prop in props)
            {
                if (prop.Transform == null)
                {
                    continue;
                }

                _entries.Add(
                    new Entry(
                        prop.Transform,
                        prop.LocalBounds));
            }
        }

        private void RegisterObstacles(IReadOnlyList<Obstacle> obstacles)
        {
            if (obstacles == null)
            {
                return;
            }

            foreach (Obstacle obstacle in obstacles)
            {
                if (obstacle == null)
                {
                    continue;
                }

                ObstacleVisualFeedback visual = obstacle.GetComponent<ObstacleVisualFeedback>();

                if (visual != null && visual.CanBounce)
                {
                    _obstacleVisuals.Add(visual);
                }
            }
        }

        private void UpdateProps(float horizontalScale, float verticalScale)
        {
            foreach (Entry entry in _entries)
            {
                Transform target = entry.Transform;

                if (target == null)
                {
                    continue;
                }

                Vector3 newScale = new(
                    entry.BaseScale.x * horizontalScale,
                    entry.BaseScale.y * verticalScale,
                    entry.BaseScale.z * horizontalScale);

                Vector3 scaleDelta = entry.BaseScale - newScale;

                Vector3 pivotCompensation =
                    entry.BaseRotation *
                    Vector3.Scale(
                        entry.BasePivot,
                        scaleDelta);

                target.localScale = newScale;
                target.localPosition = entry.BasePosition + pivotCompensation;
            }
        }

        private void UpdateObstacles(float horizontalScale, float verticalScale)
        {
            foreach (ObstacleVisualFeedback visual in _obstacleVisuals)
            {
                if (visual == null || visual.isActiveAndEnabled == false)
                {
                    continue;
                }

                visual.SetBounceScale(horizontalScale, verticalScale);
            }
        }
    }
}