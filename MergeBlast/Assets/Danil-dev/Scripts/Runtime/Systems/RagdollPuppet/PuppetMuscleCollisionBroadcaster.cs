using UnityEngine;

namespace D_Dev.Puppet
{
    public class PuppetMuscleCollisionBroadcaster : MonoBehaviour
    {
        #region Fields

        private RagdollPuppet _puppet;
        private PuppetMuscle _muscle;

        #endregion

        #region Properties

        public RagdollPuppet Puppet => _puppet;
        public PuppetMuscle Muscle => _muscle;

        #endregion

        #region Monobehaviour

        private void OnCollisionEnter(Collision collision)
        {
            if (_puppet != null)
                _puppet.HandleMuscleCollision(_muscle, collision);
        }

        #endregion

        #region Public

        public void Setup(RagdollPuppet puppet, PuppetMuscle muscle)
        {
            _puppet = puppet;
            _muscle = muscle;
        }

        #endregion
    }
}
