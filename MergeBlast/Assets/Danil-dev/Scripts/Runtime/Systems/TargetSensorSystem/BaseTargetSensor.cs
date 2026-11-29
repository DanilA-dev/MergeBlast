using System.Collections.Generic;
using D_Dev.ColliderEvents;
using D_Dev.DamageableSystem;
using D_Dev.PolymorphicValueSystem;
using D_Dev.Raycaster;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.TargetSensorSystem
{
    public abstract class BaseTargetSensor : MonoBehaviour
    {
        #region Fields

        [Title("Sources")]
        [SerializeField] private TriggerColliderObservable _trigger;
        [SerializeReference] private PolymorphicValue<Transform> _origin = new TransformConstantValue();

        [Title("Output")]
        [SerializeReference] private PolymorphicValue<Transform> _target = new TransformConstantValue();

        [Title("Settings")]
        [SerializeField, Min(0f)] private float _checkInterval = 0.2f;
        [SerializeField] private bool _requireDamageable = true;
        [SerializeField] private bool _keepTargetWhileValid;
        [SerializeField] private bool _clearTargetOnDisable = true;

        [Title("Line Of Sight")]
        [SerializeField] private bool _useLinecast;
        [ShowIf(nameof(_useLinecast))]
        [SerializeField] private Linecaster _linecaster;

        [FoldoutGroup("Events")]
        public UnityEvent<Transform> OnTargetChanged;

        private readonly List<Collider> _invalidColliders = new();
        private readonly List<Collider> _candidateColliders = new();
        private Transform _currentTarget;
        private float _elapsed;

        #endregion

        #region Properties

        public Transform CurrentTarget => _currentTarget;

        private Transform Origin => _origin?.Value != null ? _origin.Value : transform;

        #endregion

        #region Monobehaviour

        protected virtual void OnEnable()
        {
            _elapsed = _checkInterval;
        }

        protected virtual void OnDisable()
        {
            if (_clearTargetOnDisable)
                SetTarget(null);
        }

        #endregion

        #region Public

        public void ForceEvaluate() => Evaluate();

        public void ClearTarget() => SetTarget(null);

        #endregion

        #region Protected

        protected void Check(float deltaTime)
        {
            _elapsed += deltaTime;
            if (_elapsed < _checkInterval)
                return;

            _elapsed = 0f;
            Evaluate();
        }

        #endregion

        #region Private

        private void Evaluate()
        {
            if (_trigger == null)
            {
                SetTarget(null);
                return;
            }

            var origin = Origin;
            var originPosition = origin.position;

            if (_keepTargetWhileValid && _currentTarget != null && IsTargetValid(_currentTarget, origin))
                return;

            Transform closest = null;
            float closestSqrDistance = float.MaxValue;

            _invalidColliders.Clear();

            foreach (var collider in _trigger.Colliders)
            {
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                {
                    _invalidColliders.Add(collider);
                    continue;
                }

                if (!TryResolveTarget(collider, out var candidate))
                    continue;

                if (!IsTargetValid(candidate, origin))
                    continue;

                float sqrDistance = (candidate.position - originPosition).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    closest = candidate;
                }
            }

            foreach (var invalid in _invalidColliders)
                _trigger.Colliders.Remove(invalid);

            _trigger.Colliders.RemoveWhere(c => c == null);

            SetTarget(closest);
        }

        private bool TryResolveTarget(Collider collider, out Transform target)
        {
            if (_requireDamageable)
            {
                var damageable = collider.GetComponentInParent<IDamageable>();
                if (damageable is Component component)
                {
                    target = component.transform;
                    return true;
                }

                target = null;
                return false;
            }

            target = collider.attachedRigidbody != null
                ? collider.attachedRigidbody.transform
                : collider.transform;
            return true;
        }

        private bool IsTargetValid(Transform candidate, Transform origin)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy)
                return false;

            if (candidate == origin || candidate.IsChildOf(origin) || origin.IsChildOf(candidate))
                return false;

            if (_requireDamageable && !IsDamageableAlive(candidate))
                return false;

            return !_useLinecast || _linecaster == null || !IsLineBlocked(candidate);
        }

        private bool IsDamageableAlive(Transform candidate)
        {
            if (!candidate.TryGetComponent(out IDamageable damageable) || !damageable.IsDamageable)
                return false;

            return damageable is not BaseDamageableObject damageableObject || !damageableObject.IsDead;
        }

        private bool IsLineBlocked(Transform candidate)
        {
            return _linecaster.IsIntersect(_linecaster.Origin.GetPosition(), GetAimPoint(candidate));
        }

        private Vector3 GetAimPoint(Transform candidate)
        {
            candidate.GetComponentsInChildren(false, _candidateColliders);

            foreach (var candidateCollider in _candidateColliders)
                if (candidateCollider.enabled && !candidateCollider.isTrigger)
                    return candidateCollider.bounds.center;

            return candidate.position;
        }

        private void SetTarget(Transform target)
        {
            if (target == null)
                target = null;

            if (ReferenceEquals(_currentTarget, target) && (_target == null || ReferenceEquals(_target.Value, target)))
                return;

            _currentTarget = target;

            if (_target != null)
                _target.Value = target;

            OnTargetChanged?.Invoke(target);
        }

        #endregion
    }
}
