using UnityEngine;

namespace D_Dev.TargetSensorSystem
{
    public class TargetSensor : BaseTargetSensor
    {
        #region Monobehaviour

        private void Update() => Check(Time.deltaTime);

        #endregion
    }
}
