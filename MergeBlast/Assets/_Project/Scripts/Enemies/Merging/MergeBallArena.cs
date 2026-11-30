using System;
using System.Collections.Generic;
using MergeBlast.Currency;
using Sirenix.OdinInspector;
using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    [RequireComponent(typeof(MergeBallEffects))]
    public sealed class MergeBallArena : MonoBehaviour
    {
        #region Fields

        [Title("Bomb")]
        [SerializeField, Min(0.01f)] private float _fuseDuration = 5f;
        [SerializeField, Min(0f)] private float _blastRadius = 3.5f;
        [SerializeField, Min(0f)] private float _splitMergeCooldown = 0.3f;

        [Title("Rewards")]
        [SerializeField] private CoinDropQueue _coinDrops;
        [SerializeField, Min(0f)] private float _bombCoinMultiplier = 1f;
        [SerializeField, Min(0)] private int _normalBallReward = 1;

        private readonly List<MergeBall> _balls = new();
        private readonly List<(MergeBall First, MergeBall Second, ulong FirstId, ulong SecondId)> _contacts = new();
        private readonly List<(MergeBall Source, ulong Id, Vector3 Position, long Nominal, bool Bomb, bool Damage)> _removals = new();
        private readonly List<MergeBall> _targets = new();
        private readonly HashSet<MergeBall> _merged = new();
        private ulong _lastId;

        #endregion

        #region Events

        public event Action<SplitRequest> SplitRequested;

        #endregion

        #region Properties

        internal MergeBallEffects Effects { get; private set; }
        public float SplitMergeCooldown => _splitMergeCooldown;

        #endregion

        #region Monobehaviour

        private void Awake() => Effects = GetComponent<MergeBallEffects>();

        private void FixedUpdate()
        {
            foreach (var ball in _balls)
            {
                if (ball.State != MergeBall.BallState.Bomb)
                    continue;

                ball.TickFuse(Time.fixedDeltaTime);
                if (ball.FuseRemaining <= 0f)
                    QueueRemoval(ball, true, false);
            }

            ResolveRemovals();
            ResolveContacts();
        }

        #endregion

        #region Public

        public void Clear()
        {
            _contacts.Clear();
            _removals.Clear();
            while (_balls.Count > 0)
            {
                var index = _balls.Count - 1;
                var ball = _balls[index];
                _balls.RemoveAt(index);
                if (ball)
                    ball.Release();
            }
        }

        #endregion

        #region Internal

        internal ulong Register(MergeBall ball)
        {
            _balls.Add(ball);
            return ++_lastId;
        }

        internal void Unregister(MergeBall ball)
        {
            _balls.Remove(ball);
            if (Effects != null)
                Effects.Forget(ball);
        }

        internal void QueueContact(MergeBall first, MergeBall second) =>
            _contacts.Add((first, second, first.SpawnId, second.SpawnId));

        internal void QueueDeath(MergeBall ball) => QueueRemoval(ball, ball.State == MergeBall.BallState.Bomb, true);

        #endregion

        #region Private

        private void QueueRemoval(MergeBall ball, bool bomb, bool damage)
        {
            _removals.Add((ball, ball.SpawnId, ball.Position, ball.Nominal, bomb, damage));
            ball.MarkRemoved();
        }

        private void ResolveRemovals()
        {
            while (_removals.Count > 0)
            {
                _removals.Sort((left, right) => left.Id.CompareTo(right.Id));
                var removal = _removals[0];
                _removals.RemoveAt(0);
                if (!removal.Source || !removal.Source.isActiveAndEnabled || removal.Source.SpawnId != removal.Id)
                    continue;

                if (removal.Bomb)
                {
                    Explode(removal.Position, removal.Nominal, removal.Damage);
                    var reward = Math.Round(removal.Nominal * (double)_bombCoinMultiplier, MidpointRounding.AwayFromZero);
                    _coinDrops?.Drop(removal.Position, Math.Max(1d, reward));
                }
                else
                {
                    _coinDrops?.Drop(removal.Position, _normalBallReward);
                    if (removal.Nominal >= 2)
                    {
                        var velocity = removal.Source.Velocity;
                        var axis = velocity.sqrMagnitude > 0.0001f ? new Vector3(-velocity.y, velocity.x, 0f).normalized : Vector3.right;
                        SplitRequested?.Invoke(new SplitRequest(removal.Nominal, removal.Position, velocity, axis, removal.Source.Radius * 0.55f));
                    }
                }

                removal.Source.Release();
            }
        }

        private void Explode(Vector3 center, long nominal, bool damage)
        {
            Effects.PlayBlast(center, _blastRadius, damage);
            _targets.Clear();
            foreach (var ball in _balls)
            {
                var reach = _blastRadius + ball.Radius;
                if (ball.State != MergeBall.BallState.Removed && (ball.Position - center).sqrMagnitude <= reach * reach)
                    _targets.Add(ball);
            }

            foreach (var target in _targets)
            {
                Effects.ShowAmount(target.Position, nominal, damage);
                if (damage)
                    target.ApplyBlastDamage(nominal);
                else
                    target.Grow(nominal);
            }
            _targets.Clear();
        }

        private void ResolveContacts()
        {
            _contacts.Sort((left, right) => left.FirstId == right.FirstId
                ? left.SecondId.CompareTo(right.SecondId)
                : left.FirstId.CompareTo(right.FirstId));
            _merged.Clear();
            foreach (var contact in _contacts)
            {
                var first = contact.First;
                var second = contact.Second;
                if (!first || !second || first.SpawnId != contact.FirstId || second.SpawnId != contact.SecondId ||
                    !first.CanMerge || !second.CanMerge || first.Nominal != second.Nominal ||
                    _merged.Contains(first) || _merged.Contains(second))
                    continue;

                var nominal = first.Nominal > long.MaxValue / 2L ? long.MaxValue : first.Nominal * 2L;
                var position = (first.Position + second.Position) * 0.5f;
                var velocity = (first.Velocity + second.Velocity) * 0.5f;
                _merged.Add(first);
                _merged.Add(second);
                second.Release();
                first.BecomeBomb(nominal, position, velocity, Mathf.Max(0.01f, _fuseDuration));
                Effects.PlayMerge(position, first.Radius);
            }
            _contacts.Clear();
            _merged.Clear();
        }

        #endregion
    }
}
