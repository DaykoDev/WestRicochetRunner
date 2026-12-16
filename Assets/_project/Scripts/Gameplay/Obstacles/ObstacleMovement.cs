using UnityEngine;

namespace WestRicochet.Gameplay.Obstacles
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class ObstacleMovement : MonoBehaviour
    {
        [Header("Corridor")]
        [SerializeField] private Vector2Int _movementSize = new(3, 1);

        [Header("Motion")]
        [SerializeField, Min(0.01f)] private float _cellsPerSecond = 1.5f;
        [SerializeField] private bool _randomizePhase = true;
        [SerializeField, Range(0f, 1f)] private float _startPhase;

        private Transform _transform;
        private Vector3 _origin;
        private Vector3 _travel;
        private float _maxDistance;
        private float _speed;
        private float _phaseOffset;
        private float _elapsed;
        private bool _isPlaying;

        public Vector2Int MovementSize => _movementSize;
        public bool RandomizePhase => _randomizePhase;
        public float StartPhase => _startPhase;

        private void Awake()
        {
            _transform = transform;
        }

        private void OnValidate()
        {
            _movementSize.x = Mathf.Max(1, _movementSize.x);
            _movementSize.y = Mathf.Max(1, _movementSize.y);
        }

        private void OnDisable()
        {
            _isPlaying = false;
        }

        private void FixedUpdate()
        {
            if (_isPlaying == false)
            {
                return;
            }

            _elapsed += Time.fixedDeltaTime;
            ApplyOffset(_phaseOffset + _elapsed * _speed);
        }

        public Vector2Int GetTravelCells(Vector2Int footprint)
        {
            return new Vector2Int(
                Mathf.Max(0, _movementSize.x - footprint.x),
                Mathf.Max(0, _movementSize.y - footprint.y));
        }

        public Vector2Int GetReservedSize(Vector2Int footprint)
        {
            return new Vector2Int(
                Mathf.Max(_movementSize.x, footprint.x),
                Mathf.Max(_movementSize.y, footprint.y));
        }

        public void Play(Vector2Int travelCells, float cellSize, float phase)
        {
            _origin = _transform.localPosition;
            _travel = new Vector3(
                travelCells.x * cellSize,
                0f,
                travelCells.y * cellSize);

            _maxDistance = Mathf.Max(_travel.x, _travel.z);
            _speed = _cellsPerSecond * cellSize;
            _phaseOffset = Mathf.Repeat(phase, 1f) * 2f * _maxDistance;
            _elapsed = 0f;
            _isPlaying = _maxDistance > 0f;

            ApplyOffset(_phaseOffset);
        }

        private void ApplyOffset(float distance)
        {
            if (_maxDistance <= 0f)
            {
                return;
            }

            float progress = Mathf.PingPong(distance, _maxDistance) / _maxDistance;
            _transform.localPosition = _origin + _travel * progress;
        }
    }
}