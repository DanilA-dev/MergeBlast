using System;
using System.Collections.Generic;
using D_Dev.CurrencySystem.Extensions;
using D_Dev.Entity;
using D_Dev.EntityPool;
using UnityEngine;

namespace MergeBlast.Currency
{
    public sealed class CoinDropQueue : MonoBehaviour
    {
        #region Fields

        [SerializeField] private CurrencyEntitySpawner _spawner;
        [SerializeField] private GameObjectGlobalPoolList _pool;
        [SerializeField] private EntityInfo _coinEntity;
        [SerializeField] private Transform _dropPoint;

        private readonly Queue<(Vector3 Position, int Amount)> _drops = new();
        private bool _spawning;
        private bool _roundActive;
        private bool _discardSpawn;

        #endregion

        #region Monobehaviour

        private void OnEnable() => _spawner.OnCurrencySpawned.AddListener(OnSpawned);

        private void OnDisable()
        {
            _spawner.OnCurrencySpawned.RemoveListener(OnSpawned);
            _spawning = false;
            _drops.Clear();
        }

        private void Update()
        {
            if (!_roundActive || _spawning || _drops.Count == 0 || _pool.Pools == null || !_pool.HasPool(_coinEntity))
                return;

            var drop = _drops.Dequeue();
            _dropPoint.position = drop.Position;
            _spawning = true;
            _spawner.SpawnCurrencies(drop.Amount);
        }

        #endregion

        #region Public

        public void BeginRound() => _roundActive = true;

        public void EndRound()
        {
            _roundActive = false;
            _drops.Clear();
            _discardSpawn = _spawning;
            ReleaseCoins();
        }

        public void Drop(Vector3 position, double amount)
        {
            if (_roundActive && amount > 0d)
                _drops.Enqueue((position, (int)Math.Min(int.MaxValue, amount)));
        }

        #endregion

        #region Private

        private void OnSpawned(int amount)
        {
            _spawning = false;
            if (!_discardSpawn)
                return;

            _discardSpawn = false;
            ReleaseCoins();
        }

        private void ReleaseCoins()
        {
            if (_pool.Pools == null || !_pool.Pools.TryGetValue(_coinEntity, out var pool))
                return;

            foreach (var coin in pool.PoolableEntities)
            {
                if (coin && coin.gameObject.activeSelf)
                    coin.Release();
            }
        }

        #endregion
    }
}
