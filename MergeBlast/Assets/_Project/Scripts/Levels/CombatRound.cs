using D_Dev.CurrencySystem;
using D_Dev.CustomEventManager;
using D_Dev.EntityPool;
using D_Dev.PolymorphicValueSystem;
using D_Dev.ScriptableVariables;
using D_Dev.TimerSystem;
using MergeBlast.Currency;
using MergeBlast.Enemies.Merging;
using MergeBlast.Enemies.Spawning;
using MergeBlast.UI.Menus;
using Sirenix.OdinInspector;
using UnityEngine;

namespace MergeBlast.Levels
{
    public sealed class CombatRound : MonoBehaviour
    {
        #region Fields

        [Title("Combat")]
        [SerializeReference] private PolymorphicValue<float> _duration = new FloatConstantValue { Value = 90f };
        [SerializeField] private EnemyBallSpawner _spawner;
        [SerializeField] private MergeBallArena _arena;
        [SerializeField] private CoinDropQueue _coinDrops;
        [SerializeField] private GameObjectGlobalPoolList _projectilePool;
        [SerializeField] private TransformScriptableVariable _player;
        [SerializeField] private Transform _playerSpawn;
        [SerializeField] private IntScriptableVariable _secondsRemaining;
        [SerializeField] private IntScriptableVariable _score;
        [SerializeField] private EventInvoker _restartEvent;
        [SerializeField] private EventInvoker _winEvent;

        [Title("Results and upgrades")]
        [SerializeField] private RoundResultsMenu _resultsPrefab;
        [SerializeField] private RoundUpgradesMenu _upgradesPrefab;
        [SerializeField] private CurrencyInfo _coins;
        [SerializeField] private FloatScriptableVariable _rateOfFire;
        [SerializeReference] private PolymorphicValue<int> _upgradeCost = new IntConstantValue { Value = 5 };
        [SerializeReference] private PolymorphicValue<float> _rateUpgradeStep = new FloatConstantValue { Value = 0.25f };
        [SerializeReference] private PolymorphicValue<float> _maxRate = new FloatConstantValue { Value = 2f };

        private readonly CountdownTimer _timer = new(0f);
        private RoundResultsMenu _results;
        private RoundUpgradesMenu _upgrades;
        private long _startingCoins;
        private bool _isFighting;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            EventManager.AddListener(nameof(EventNameConstants.GameplayStart), Begin);
            EventManager.AddListener(nameof(EventNameConstants.GameOver), Lose);
            _timer.OnTimerEnd += Win;
        }

        private void Update()
        {
            if (!_isFighting)
                return;

            _timer.Tick(Time.deltaTime);
            var seconds = Mathf.CeilToInt(_timer.RemainingTime);
            if (_secondsRemaining.Value != seconds)
                _secondsRemaining.Value = seconds;
        }

        private void OnDisable()
        {
            _isFighting = false;
            _timer.Stop();
            _timer.OnTimerEnd -= Win;
            EventManager.RemoveListener(nameof(EventNameConstants.GameplayStart), Begin);
            EventManager.RemoveListener(nameof(EventNameConstants.GameOver), Lose);
        }

        #endregion

        #region Private

        private void Begin()
        {
            if (_isFighting)
                return;

            _isFighting = true;
            _startingCoins = _coins.Currency.Value;
            _score.ResetValue();
            if (_player.Value)
                _player.Value.position = _playerSpawn.position;

            var duration = Mathf.Max(1f, _duration.Value);
            _secondsRemaining.Value = Mathf.CeilToInt(duration);
            _timer.Reset(duration);
            _timer.Start();
            _coinDrops.BeginRound();
        }

        private void Win() => Finish(true);

        private void Lose() => Finish(false);

        private void Finish(bool won)
        {
            if (!_isFighting)
                return;

            _isFighting = false;
            _timer.Stop();
            _spawner.StopSpawn();
            _arena.Clear();
            _coinDrops.EndRound();
            if (_projectilePool.Pools != null)
            {
                foreach (var pool in _projectilePool.Pools.Values)
                {
                    foreach (var projectile in pool.PoolableEntities)
                    {
                        if (projectile && projectile.gameObject.activeSelf)
                            projectile.Release();
                    }
                }
            }

            if (won)
                _winEvent.Raise();

            if (!_results)
            {
                _results = Instantiate(_resultsPrefab, transform);
                _results.Initialize(Restart, OpenUpgrades);
            }

            _results.Show(won, _score.Value, System.Math.Max(0L, _coins.Currency.Value - _startingCoins));
        }

        private void Restart()
        {
            if (_results)
                _results.Hide();
            if (_upgrades)
                _upgrades.Hide();

            _restartEvent.Raise();
        }

        private void OpenUpgrades()
        {
            if (!_upgrades)
            {
                _upgrades = Instantiate(_upgradesPrefab, transform);
                _upgrades.Initialize(BuyUpgrade, Restart);
            }

            _results.Hide();
            RefreshUpgrades();
            _upgrades.Show();
        }

        private void BuyUpgrade()
        {
            var nextRate = GetNextRate();
            if (nextRate > _rateOfFire.Value && _coins.Currency.TryWithdraw(Mathf.Max(1, _upgradeCost.Value)))
                _rateOfFire.Value = nextRate;

            RefreshUpgrades();
        }

        private void RefreshUpgrades() =>
            _upgrades.Refresh(_coins.Currency.Value, _rateOfFire.Value, Mathf.Max(1, _upgradeCost.Value), GetNextRate() > _rateOfFire.Value);

        private float GetNextRate() => Mathf.Min(_rateOfFire.Value + _rateUpgradeStep.Value, _maxRate.Value);

        #endregion
    }
}
