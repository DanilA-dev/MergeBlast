using D_Dev.CurrencySystem;
using D_Dev.CurrencySystem.Extensions;
using D_Dev.EntityPool;
using D_Dev.ScriptableVariables;
using D_Dev.TimerSystem;
using UnityEngine;

namespace MergeBlast.Currency
{
    [RequireComponent(typeof(Rigidbody), typeof(CurrencyInfoSetter), typeof(PoolableObject))]
    public sealed class WorldCoin : MonoBehaviour
    {
        #region Fields

        [SerializeField, Min(0.1f)] private float _lifetime = 18f;
        [SerializeField, Min(0.1f)] private float _releaseAfterPickup = 0.8f;
        [SerializeField, Min(0f)] private float _spread = 2.8f;
        [SerializeField] private EntityFlyingAnimationInvoker _flightInvoker;
        [SerializeField] private TransformScriptableVariable _flightTarget;

        private readonly CountdownTimer _timer = new(0f);
        private Rigidbody _body;
        private CurrencyInfoSetter _currency;
        private PoolableObject _poolable;
        private Collider _collider;
        private SpriteRenderer _renderer;
        private bool _launchPending;
        private bool _collected;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _currency = GetComponent<CurrencyInfoSetter>();
            _poolable = GetComponent<PoolableObject>();
            _collider = GetComponent<Collider>();
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            _collected = false;
            _launchPending = true;
            _body.isKinematic = true;
            _collider.enabled = false;
            _renderer.enabled = false;
            _currency.OnDepositSuccess.AddListener(OnDeposit);
            _currency.OnDepositFailed.AddListener(OnDepositFailed);
            _timer.Reset(_lifetime);
            _timer.Start();
        }

        private void OnDisable()
        {
            _currency.OnDepositSuccess.RemoveListener(OnDeposit);
            _currency.OnDepositFailed.RemoveListener(OnDepositFailed);
            _timer.Stop();
        }

        private void FixedUpdate()
        {
            if (!_launchPending)
                return;

            _launchPending = false;
            _body.position = transform.position;
            _body.isKinematic = false;
            _body.linearVelocity = new Vector3(Random.Range(-_spread, _spread), Random.Range(1.1f, 2.2f), 0f);
            _collider.enabled = true;
            _renderer.enabled = true;
        }

        private void Update()
        {
            _timer.Tick(Time.deltaTime);
            if (!_timer.IsRunning)
                _poolable.Release();
        }

        #endregion

        #region Public

        public void Collect()
        {
            if (_collected || _launchPending || !isActiveAndEnabled)
                return;

            _collected = true;
            _currency.TryDeposit();
        }

        #endregion

        #region Private

        private void OnDeposit(int amount)
        {
            _collider.enabled = false;
            _renderer.enabled = false;
            _body.isKinematic = true;
            var target = _flightTarget != null ? _flightTarget.Value : null;
            if (_flightInvoker != null && target != null && target.gameObject.activeInHierarchy)
                _flightInvoker.Invoke();
            _timer.Reset(_releaseAfterPickup);
            _timer.Start();
        }

        private void OnDepositFailed(int amount) => _poolable.Release();

        #endregion
    }
}
