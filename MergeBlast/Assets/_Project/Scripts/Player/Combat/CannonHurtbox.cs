using D_Dev.CustomEventManager;
using MergeBlast.Enemies.Merging;
using UnityEngine;

namespace MergeBlast.Player.Combat
{
    public sealed class CannonHurtbox : MonoBehaviour
    {
        #region Fields

        [SerializeField] private EventInvoker _gameOver;

        private bool _armed;

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            EventManager.AddListener(nameof(EventNameConstants.GameplayStart), Arm);
            EventManager.AddListener(nameof(EventNameConstants.GameFinish), Disarm);
            EventManager.AddListener(nameof(EventNameConstants.GameOver), Disarm);
        }

        private void OnDisable()
        {
            Disarm();
            EventManager.RemoveListener(nameof(EventNameConstants.GameplayStart), Arm);
            EventManager.RemoveListener(nameof(EventNameConstants.GameFinish), Disarm);
            EventManager.RemoveListener(nameof(EventNameConstants.GameOver), Disarm);
        }

        #endregion

        #region Public

        public void HandleContact(Collider other)
        {
            if (!_armed || !other.attachedRigidbody ||
                !other.attachedRigidbody.TryGetComponent<MergeBall>(out var ball) ||
                ball.State == MergeBall.BallState.Removed)
                return;

            Disarm();
            _gameOver.Raise();
        }

        #endregion

        #region Private

        private void Arm() => _armed = true;

        private void Disarm() => _armed = false;

        #endregion
    }
}
