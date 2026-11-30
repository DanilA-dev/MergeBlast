using Cysharp.Threading.Tasks;
using D_Dev.CustomEventManager;
using D_Dev.DamageableSystem;
using D_Dev.Entity;
using D_Dev.EntityPool;
using D_Dev.PolymorphicValueSystem;
using D_Dev.ProjectileSystem;
using D_Dev.TimerSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace MergeBlast.Player.Shooting
{
    public sealed class PlayerProjectileShooter : MonoBehaviour
    {
        #region Fields

        [Title("Projectile")]
        [SerializeField] private Transform _shootPoint;
        [SerializeField] private GameObjectGlobalPoolList _projectilePool;
        [SerializeField] private EntityInfo _projectile;

        [Title("Shooting")]
        [SerializeField] private bool _automaticFire = true;
        [SerializeReference] private PolymorphicValue<float> _rateOfFire = new FloatScriptableVariableValue();
        [SerializeReference] private PolymorphicValue<float> _damage = new FloatConstantValue { Value = 1f };

        private readonly CountdownTimer _cooldown = new(0f);
        private bool _isPressed;
        private bool _isGettingProjectile;
        private int _pressVersion;

        #endregion

        #region Events

        [SerializeField, FoldoutGroup("Events")] private UnityEvent _onShot = new();

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            EventManager.AddListener(nameof(EventNameConstants.GameplayStart), BeginAutomaticFire);
            EventManager.AddListener(nameof(EventNameConstants.GameFinish), EndAutomaticFire);
            EventManager.AddListener(nameof(EventNameConstants.GameOver), EndAutomaticFire);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            _cooldown.Tick(deltaTime);
            if (!_isPressed || _isGettingProjectile || _cooldown.IsRunning || deltaTime <= 0f)
                return;

            var rate = _rateOfFire?.Value ?? 0f;
            if (rate <= 0f || !_shootPoint || !_projectile || !_projectilePool ||
                _projectilePool.Pools == null || !_projectilePool.HasPool(_projectile))
                return;

            _cooldown.Reset(1f / rate);
            _cooldown.Start();
            Shoot(_pressVersion).Forget(Debug.LogException);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(nameof(EventNameConstants.GameplayStart), BeginAutomaticFire);
            EventManager.RemoveListener(nameof(EventNameConstants.GameFinish), EndAutomaticFire);
            EventManager.RemoveListener(nameof(EventNameConstants.GameOver), EndAutomaticFire);
            EndAutomaticFire();
        }

        #endregion

        #region Public

        public void StartFiring()
        {
            if (!_automaticFire)
                _isPressed = isActiveAndEnabled;
        }

        public void StopFiring()
        {
            if (!_automaticFire)
                EndAutomaticFire();
        }

        #endregion

        #region Private

        private void BeginAutomaticFire()
        {
            if (_automaticFire)
                _isPressed = true;
        }

        private void EndAutomaticFire()
        {
            _isPressed = false;
            _pressVersion++;
        }

        private async UniTask Shoot(int pressVersion)
        {
            _isGettingProjectile = true;
            try
            {
                var instance = await _projectilePool.Get(_projectile);
                if (!instance)
                    return;

                if (!this || !isActiveAndEnabled || !_isPressed || pressVersion != _pressVersion ||
                    !_shootPoint || (_rateOfFire?.Value ?? 0f) <= 0f || !instance.TryGetComponent<BaseProjectile>(out var projectile))
                {
                    instance.GetComponent<PoolableObject>().Release();
                    return;
                }

                projectile.transform.SetPositionAndRotation(_shootPoint.position, _shootPoint.rotation);
                projectile.InitInDirection(_shootPoint.forward, gameObject, new DamageData { Damage = _damage?.Value ?? 0f });
                _onShot.Invoke();
            }
            finally
            {
                _isGettingProjectile = false;
            }
        }

        #endregion
    }
}
