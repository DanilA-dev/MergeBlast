using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using D_Dev.EntitySpawner;
using D_Dev.PolymorphicValueSystem;
using D_Dev.TimerSystem;
using MergeBlast.Enemies.Merging;
using Sirenix.OdinInspector;
using UnityEngine;

namespace MergeBlast.Enemies.Spawning
{
    public sealed class EnemyBallSpawner : MonoBehaviour
    {
        #region Fields

        [Title("Spawn")]
        [SerializeField] private EntitiesSpawner _spawner;
        [SerializeField] private MergeBallArena _arena;
        [SerializeField] private Transform _topEntry;
        [SerializeField] private Transform _leftEntry;
        [SerializeField] private Transform _rightEntry;
        [SerializeReference] private PolymorphicValue<float> _interval = new FloatConstantValue { Value = 1.5f };
        [SerializeReference] private PolymorphicValue<int> _maxActive = new IntConstantValue { Value = 12 };

        [Title("Launch")]
        [SerializeReference] private PolymorphicValue<float> _horizontalSpeed = new FloatConstantValue { Value = 4f };
        [SerializeReference] private PolymorphicValue<float> _downwardSpeed = new FloatConstantValue { Value = 2f };

        [Title("Split")]
        [SerializeReference] private PolymorphicValue<float> _splitSpreadSpeed = new FloatConstantValue { Value = 1.5f };

        private readonly List<GameObject> _active = new();
        private readonly CountdownTimer _spawnTimer = new(0f);
        private double _spawnStartedAt;
        private int _nextEntry;
        private int _spawnVersion;
        private bool _spawnPending;

        private bool _canSpawn;
        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            if (_arena != null)
                _arena.SplitRequested += HandleSplitRequested;
        }

        private void OnDisable()
        {
            if (_arena != null)
                _arena.SplitRequested -= HandleSplitRequested;
            StopSpawn();
        }

        private void Update()
        {
            _spawnTimer.Tick(Time.deltaTime);
            if (!_canSpawn || _spawnPending || _spawnTimer.IsRunning || Time.deltaTime <= 0f || !_spawner || !_arena)
                return;

            _active.RemoveAll(ball => !ball || !ball.activeInHierarchy);
            if (_active.Count >= (_maxActive?.Value ?? 0))
                return;

            var entry = _nextEntry switch
            {
                0 => _topEntry,
                1 => _leftEntry,
                _ => _rightEntry
            };
            if (!entry)
                return;

            var horizontalSpeed = Mathf.Max(0f, _horizontalSpeed?.Value ?? 0f);
            var direction = _nextEntry == 2 ? -1f : 1f;
            var velocity = new Vector3(direction * horizontalSpeed, -Mathf.Max(0f, _downwardSpeed?.Value ?? 0f), 0f);
            _nextEntry = (_nextEntry + 1) % 3;
            _spawnTimer.Reset(Mathf.Max(0.05f, _interval?.Value ?? 1.5f));
            _spawnTimer.Start();
            var nominal = PickSpawnNominal(Time.timeAsDouble - _spawnStartedAt);
            Spawn(entry.position, velocity, nominal, _spawnVersion).Forget(Debug.LogException);
        }

        #endregion

        #region Public

        public void StartSpawn()
        {
            if (_canSpawn)
                return;

            _spawnStartedAt = Time.timeAsDouble;
            _canSpawn = true;
        }

        public void StopSpawn()
        {
            _canSpawn = false;
            _spawnVersion++;
            _nextEntry = 0;
            _spawnTimer.Stop();
            _active.Clear();
        }

        #endregion

        #region Private

        private static int PickSpawnNominal(double elapsed)
        {
            if (elapsed < 20d)
                return 1;

            var roll = Random.Range(0, 100);
            if (roll < 25)
                return 2;
            if (elapsed >= 45d && roll < 40)
                return 4;
            if (elapsed >= 70d && roll < 48)
                return 8;

            return 1;
        }

        private async UniTask Spawn(Vector3 position, Vector3 velocity, int nominal, int spawnVersion)
        {
            _spawnPending = true;
            try
            {
                var balls = await _spawner.GetEntitiesAsync(0);
                foreach (var ball in balls)
                {
                    if (!ball)
                        continue;

                    if (!CanConfigure(spawnVersion))
                    {
                        Release(ball);
                        continue;
                    }

                    Configure(ball, position, velocity, nominal, 0f);
                }
            }
            finally
            {
                _spawnPending = false;
            }
        }

        private void HandleSplitRequested(SplitRequest request) => SplitAsync(request, _spawnVersion).Forget(Debug.LogException);

        private async UniTask SplitAsync(SplitRequest request, int spawnVersion)
        {
            for (var i = -1; i <= 1 && _spawner && CanConfigure(spawnVersion); i += 2)
            {
                var balls = await _spawner.GetEntitiesAsync(0);
                foreach (var ball in balls)
                {
                    if (!ball)
                        continue;

                    if (!CanConfigure(spawnVersion))
                    {
                        Release(ball);
                        continue;
                    }

                    var position = request.Position + request.Axis * (request.Separation * i);
                    var velocity = request.Velocity + request.Axis * ((_splitSpreadSpeed?.Value ?? 0f) * i);
                    var nominal = request.Nominal / 2L + (i > 0 ? request.Nominal % 2L : 0L);
                    Configure(ball, position, velocity, nominal, _arena.SplitMergeCooldown);
                }
            }
        }

        private bool CanConfigure(int spawnVersion) =>
            this && isActiveAndEnabled && _canSpawn && spawnVersion == _spawnVersion;

        private void Release(GameObject ball)
        {
            if (ball.TryGetComponent<MergeBall>(out var mergeBall))
                mergeBall.Release();
            else
                Destroy(ball);
        }

        private void Configure(GameObject ball, Vector3 position, Vector3 velocity, long nominal, float mergeCooldown)
        {
            if (!ball.TryGetComponent(out MergeBall mergeBall))
            {
                Destroy(ball);
                return;
            }

            ball.transform.SetParent(transform, true);
            mergeBall.Initialize(_arena, nominal, position, velocity, mergeCooldown);

            if (!_active.Contains(ball))
                _active.Add(ball);
        }

        #endregion
    }
}
