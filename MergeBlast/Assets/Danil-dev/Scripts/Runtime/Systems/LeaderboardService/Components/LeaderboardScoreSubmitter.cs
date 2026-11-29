using D_Dev.PolymorphicValueSystem;
using UnityEngine;

namespace D_Dev.LeaderboardService.Components
{
    public class LeaderboardScoreSubmitter : MonoBehaviour
    {
        #region Fields

        [SerializeField] private string _leaderboardId;
        [SerializeReference] private PolymorphicValue<int> _score = new IntConstantValue();

        private bool _isSubscribed;

        #endregion

        #region Monobehaviour

        private void Start()
        {
            if (_score == null || string.IsNullOrEmpty(_leaderboardId))
                return;

            _score.OnValueChanged += Submit;
            _isSubscribed = true;

            Submit(_score.Value);
        }

        private void OnDestroy()
        {
            if (_isSubscribed)
                _score.OnValueChanged -= Submit;
        }

        #endregion

        #region Public

        public void SubmitCurrent()
        {
            if (_score != null)
                Submit(_score.Value);
        }

        #endregion

        #region Private

        private void Submit(int score)
        {
            var service = LeaderboardService.Instance;
            if (service != null)
                service.SubmitScore(_leaderboardId, score);
        }

        #endregion
    }
}
