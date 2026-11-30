using System;
using D_Dev.DamageableSystem;
using D_Dev.EntityPool;
using D_Dev.ProjectileSystem;
using D_Dev.Scripts.DamageableSystem.Types;
using D_Dev.TimerSystem;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MergeBlast.Enemies.Merging
{
    [DisallowMultipleComponent]
    public sealed class MergeBall : MonoBehaviour
    {
        #region Classes/Enums

        public enum BallState
        {
            Normal,
            Bomb,
            Removed
        }

        #endregion

        #region Fields

        [SerializeField] private MergeBallChain _chain;

        [Title("Links")]
        [SerializeField] private Transform _visual;
        [SerializeField] private MeshRenderer _renderer;
        [SerializeField] private GameObject _bombVisual;
        [SerializeField] private TMP_Text _denomination;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private SphereCollider _collider;
        [SerializeField] private SimpleDamageableObject _damageable;
        [SerializeField] private PoolableObject _poolable;

        private readonly CountdownTimer _fuse = new(0f);
        private MergeBallArena _arena;
        private MergeBallEffects _effects;
        private MeshRenderer _bombRenderer;
        private Material[] _bombMaterials;
        private double _mergeAvailableAt;
        private float _diameter;

        #endregion

        #region Events

        [SerializeField, FoldoutGroup("Events")] private UnityEvent _onProjectileHit = new();

        #endregion

        #region Properties

        public long Nominal { get; private set; }
        public BallState State { get; private set; }
        public float MaxHealth { get; private set; } = 1f;
        public float CurrentHealth => _damageable.CurrentHealth;
        public float FuseRemaining => _fuse.RemainingTime;
        public float Radius => _diameter * 0.5f;
        internal float WorldRadius => _collider.bounds.extents.x;
        internal ulong SpawnId { get; private set; }
        internal Vector3 Position => _body.position;
        internal Vector3 Velocity => _body.linearVelocity;
        internal bool CanMerge => State != BallState.Removed && Time.fixedTimeAsDouble >= _mergeAvailableAt;

        #endregion

        #region Monobehaviour

        private void Awake()
        {
            if (_bombVisual == null)
                return;

            _bombRenderer = _bombVisual.GetComponentInChildren<MeshRenderer>(true);
            if (_bombRenderer != null)
                _bombMaterials = _bombRenderer.sharedMaterials;
        }

        private void OnEnable()
        {
            State = BallState.Normal;
            _mergeAvailableAt = 0d;
            _collider.enabled = true;
            _fuse.Stop();
            SetNominal(1);
            ResetHealth();
            _damageable.OnDamage.AddListener(OnDamage);
            _damageable.OnDeath.AddListener(OnDeath);
        }

        private void OnDisable()
        {
            _damageable.OnDamage.RemoveListener(OnDamage);
            _damageable.OnDeath.RemoveListener(OnDeath);
            _arena?.Unregister(this);
            _arena = null;
            State = BallState.Removed;
            _fuse.Stop();
        }

        private void OnCollisionEnter(Collision collision) => QueueContact(collision);
        private void OnCollisionStay(Collision collision) => QueueContact(collision);

        private void LateUpdate()
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            var label = _denomination.transform;
            var bounds = State == BallState.Bomb && _bombRenderer != null ? _bombRenderer.bounds : _renderer.bounds;
            var front = -camera.transform.forward;
            var depth = Vector3.Dot(bounds.center - transform.position, front) +
                        Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(front.x), Mathf.Abs(front.y), Mathf.Abs(front.z)));
            label.SetPositionAndRotation(transform.position + front * (depth + 0.04f), camera.transform.rotation);

            if (_effects != null && State != BallState.Removed)
                _effects.DrawBall(this, camera.transform, _fuse.Progress);
        }

        #endregion

        #region Public

        public void Initialize(MergeBallArena arena, long nominal, Vector3 position, Vector3 velocity, float mergeCooldown)
        {
            _arena?.Unregister(this);
            _arena = arena;
            _effects = arena.Effects;
            SpawnId = arena.Register(this);
            _mergeAvailableAt = Time.fixedTimeAsDouble + mergeCooldown;
            State = BallState.Normal;
            _collider.enabled = true;
            _fuse.Stop();
            SetNominal(Math.Max(1, nominal));
            ResetHealth();
            SetMotion(position, velocity);
        }

        #endregion

        #region Internal

        internal void TickFuse(float deltaTime)
        {
            if (State == BallState.Bomb)
                _fuse.Tick(deltaTime);
        }

        internal void BecomeBomb(long nominal, Vector3 position, Vector3 velocity, float duration)
        {
            State = BallState.Bomb;
            SetNominal(nominal);
            ResetHealth();
            SetMotion(position, velocity);
            _fuse.Reset(duration);
            _fuse.Start();
        }

        internal void Grow(long amount)
        {
            SetNominal(amount > long.MaxValue - Nominal ? long.MaxValue : Nominal + amount);
        }

        internal void ApplyBlastDamage(long amount) => _damageable.TakeDamage(new DamageData { Damage = amount });

        internal void MarkRemoved()
        {
            State = BallState.Removed;
            _collider.enabled = false;
            _fuse.Stop();
        }

        internal void Release()
        {
            MarkRemoved();
            if (_poolable != null)
                _poolable.Release();
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        #endregion

        #region Private

        private void QueueContact(Collision collision)
        {
            if (CanMerge && collision.collider.TryGetComponent(out MergeBall other) && other._arena == _arena &&
                SpawnId < other.SpawnId && other.CanMerge && Nominal == other.Nominal)
                _arena?.QueueContact(this, other);
        }

        private void OnDeath()
        {
            if (State == BallState.Removed)
                return;

            if (_arena != null)
                _arena.QueueDeath(this);
            else
                Release();
        }

        private void OnDamage(DamageData damage)
        {
            if (damage.DamageSource && damage.DamageSource.TryGetComponent<BaseProjectile>(out _))
                _onProjectileHit.Invoke();
        }

        private void ResetHealth()
        {
            MaxHealth = 1f + Mathf.Ceil(Mathf.Log(Nominal, 2f));
            _damageable.Restore();
        }

        private void SetNominal(long nominal)
        {
            Nominal = nominal;
            var tier = _chain.GetVisualTier(nominal);
            _diameter = Mathf.Max(0.01f, tier.Diameter);
            _visual.localScale = Vector3.one * _diameter;
            _collider.radius = Radius;
            _body.mass = Mathf.Max(0.01f, tier.Mass);
            _renderer.sharedMaterial = tier.Material;
            var showBomb = State == BallState.Bomb && _bombVisual != null;
            _renderer.enabled = !showBomb;
            if (showBomb && _bombMaterials is { Length: > 0 } && _bombMaterials[0] != tier.Material)
            {
                _bombMaterials[0] = tier.Material;
                _bombRenderer.sharedMaterials = _bombMaterials;
            }
            if (_bombVisual != null)
                _bombVisual.SetActive(showBomb);
            _denomination.text = nominal.ToString();
            _denomination.transform.localScale = Vector3.one * (_diameter / Mathf.Max(1f, _denomination.text.Length / 4f));
        }

        private void SetMotion(Vector3 position, Vector3 velocity)
        {
            transform.position = position;
            _body.position = position;
            _body.linearVelocity = new Vector3(velocity.x, velocity.y, 0f);
            _body.angularVelocity = Vector3.zero;
        }

        #endregion
    }
}
