using System;
using DG.Tweening;

namespace WestRicochet.Infrastructure.Persistence
{
    public sealed class SaveService : IDisposable
    {
        private const float DefaultFlushDelay = 1f;

        private readonly IProgressStorage _storage;
        private readonly float _flushDelay;

        private Tween _scheduledFlush;
        private bool _isDisposed;

        public SaveService(IProgressStorage storage, float flushDelay = DefaultFlushDelay)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));

            if (float.IsNaN(flushDelay) ||
                float.IsInfinity(flushDelay) ||
                flushDelay <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(flushDelay));
            }

            _flushDelay = flushDelay;
        }

        public void Load(Action<PlayerSaveData> onCompleted)
        {
            if (_isDisposed)
            {
                return;
            }

            _storage.Load(onCompleted);
        }

        public void Save(PlayerSaveData data)
        {
            if (_isDisposed)
            {
                return;
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _storage.Save(data);
        }

        public void Flush()
        {
            if (_isDisposed)
            {
                return;
            }

            CancelScheduledFlush();

            _storage.Flush();
        }

        public void ScheduleFlush()
        {
            if (_isDisposed)
            {
                return;
            }

            CancelScheduledFlush();

            _scheduledFlush = DOVirtual.DelayedCall(
                _flushDelay,
                FlushScheduled,
                ignoreTimeScale: true);
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            bool hasPendingFlush = _scheduledFlush != null;

            CancelScheduledFlush();

            if (hasPendingFlush)
            {
                _storage.Flush();
            }

            _isDisposed = true;

            if (_storage is IDisposable disposableStorage)
            {
                disposableStorage.Dispose();
            }
        }

        private void FlushScheduled()
        {
            _scheduledFlush = null;

            if (_isDisposed == false)
            {
                _storage.Flush();
            }
        }

        private void CancelScheduledFlush()
        {
            _scheduledFlush?.Kill();
            _scheduledFlush = null;
        }
    }
}