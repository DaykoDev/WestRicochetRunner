using System;
using UnityEngine;

namespace WestRicochet.Gameplay.Level.Generation.Environment
{
    [Serializable]
    public sealed class EnvironmentPropDefinition
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(1)] private int _minLevel = 1;
        [SerializeField, Min(1)] private int _selectionWeight = 1;

        public GameObject Prefab => _prefab;
        public int SelectionWeight => _selectionWeight;

        public bool IsAvailable(int level)
        {
            return _prefab != null &&
                level >= _minLevel &&
                _selectionWeight > 0;
        }
    }
}