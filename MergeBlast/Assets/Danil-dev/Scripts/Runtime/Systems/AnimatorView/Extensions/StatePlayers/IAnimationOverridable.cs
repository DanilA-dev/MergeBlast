using System.Collections.Generic;

namespace D_Dev.AnimatorView.Extensions
{
    public interface IAnimationOverridable<TConfig> where TConfig : class
    {
        public void SetOverride(string stateName, IReadOnlyList<TConfig> variants);
        public void RemoveOverride(string stateName, IReadOnlyList<TConfig> variants = null);
    }
}
