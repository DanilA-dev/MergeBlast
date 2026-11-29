using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.DamageableSystem
{
    public class DamageProcessor : MonoBehaviour
    {
        #region Fields

        [Title("Modifiers")]
        [SerializeReference] private List<IDamageModifier> _modifiers = new();
        [Title("Effects")]
        [SerializeReference] private List<IDamageEffect> _effects = new();

        #endregion

        #region Properties

        public IReadOnlyList<IDamageModifier> Modifiers => _modifiers;
        public IReadOnlyList<IDamageEffect> Effects => _effects;

        #endregion

        #region Public

        public void Add(IDamageModifier modifier)
        {
            if (modifier != null && !_modifiers.Contains(modifier))
                _modifiers.Add(modifier);
        }

        public void Remove(IDamageModifier modifier) => _modifiers.Remove(modifier);

        public void Add(IDamageEffect effect)
        {
            if (effect != null && !_effects.Contains(effect))
                _effects.Add(effect);
        }

        public void Remove(IDamageEffect effect) => _effects.Remove(effect);

        public DamageData Process(DamageData damageData, DamageContext context)
        {
            foreach (var modifier in _modifiers)
                modifier?.Modify(ref damageData, context);

            return damageData;
        }

        public void ApplyEffects(DamageData damageData, DamageContext context)
        {
            foreach (var effect in _effects)
                effect?.Apply(damageData, context);
        }

        public static DamageProcessor Find(GameObject owner) => owner != null ? owner.GetComponent<DamageProcessor>() : null;

        public static DamageData Process(DamageProcessor processor, DamageData damageData, DamageContext context)
            => processor != null ? processor.Process(damageData, context) : damageData;

        public static void ApplyEffects(DamageProcessor processor, DamageData damageData, DamageContext context)
        {
            if (processor != null)
                processor.ApplyEffects(damageData, context);
        }

        #endregion
    }
}
