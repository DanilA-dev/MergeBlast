using D_Dev.DamageableSystem;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Puppet
{
    public class PuppetDamageForce : MonoBehaviour
    {
        #region Fields

        [Title("Components")]
        [SerializeField] private BaseDamageableObject _damageable;
        [SerializeField] private RagdollPuppet _puppet;

        [Title("Force")]
        [SerializeField, Min(0f)] private float _forceMultiplier = 1f;

        #endregion

        #region Monobehaviour

        private void Reset()
        {
            _damageable = GetComponentInParent<BaseDamageableObject>();
            _puppet = GetComponentInChildren<RagdollPuppet>();
        }

        private void OnEnable()
        {
            if (_damageable != null)
                _damageable.OnDamage.AddListener(OnDamaged);
        }

        private void OnDisable()
        {
            if (_damageable != null)
                _damageable.OnDamage.RemoveListener(OnDamaged);
        }

        #endregion

        #region Private

        private void OnDamaged(DamageData damageData)
        {
            if (_puppet == null || !_puppet.IsActive || damageData.Force <= 0f)
                return;

            var direction = damageData.GetForceDirection(_damageable.transform.position);
            if (direction == Vector3.zero)
                return;

            var hasHitPoint = damageData.HitPoint != Vector3.zero;
            var muscle = hasHitPoint ? GetClosestMuscle(damageData.HitPoint) : _puppet.RootMuscle;
            if (muscle == null || muscle.Body == null || muscle.Body.isKinematic)
                return;

            var force = direction * (damageData.Force * _forceMultiplier);
            var point = hasHitPoint ? damageData.HitPoint : muscle.Body.worldCenterOfMass;
            muscle.Body.AddForceAtPosition(force, point, damageData.ForceMode);
        }

        private PuppetMuscle GetClosestMuscle(Vector3 point)
        {
            PuppetMuscle closest = null;
            var closestDistance = float.MaxValue;

            foreach (var muscle in _puppet.Muscles)
            {
                if (muscle == null || muscle.Body == null)
                    continue;

                var distance = (muscle.Body.position - point).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closestDistance = distance;
                closest = muscle;
            }

            return closest ?? _puppet.RootMuscle;
        }

        #endregion
    }
}
