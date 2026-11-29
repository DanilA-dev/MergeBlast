using D_Dev.UpdateManagerSystem;
using UnityEngine;

namespace D_Dev.TargetSensorSystem
{
    public class TickedTargetSensor : BaseTargetSensor, ITickable
    {
        #region Fields

        [SerializeField] private int _priority;

        #endregion

        #region Monobehaviour

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateManager.AddWithPriority(this, _priority);
        }

        protected override void OnDisable()
        {
            UpdateManager.Remove(this);
            base.OnDisable();
        }

        #endregion

        #region ITickable

        public void Tick() => Check(Time.deltaTime);

        #endregion
    }
}
