#if DOTWEEN
using System;
using System.Collections.Generic;
using D_Dev.PolymorphicValueSystem;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.TweenAnimations.Types
{
    [System.Serializable]
    public class MoveAnimationTween : BaseAnimationTween
    {
        #region Enums

        public enum MoveObjectType
        {
            Vector,
            Y,
            X,
            Z,
            Transform
        }

        #endregion

        #region Fields

        [SerializeField] private MotionType _motionType;
        [SerializeField] private Transform[] _movedObjects;
        [ShowIf(nameof(_motionType), MotionType.None)]
        [SerializeField] private MoveObjectType _moveObjectType;
        [ShowIf(nameof(_motionType), MotionType.None)]
        [SerializeField] private bool _useInitialPositionAsStart;

        [ShowIf("@_motionType == MotionType.None && !_useInitialPositionAsStart && this._moveObjectType == MoveObjectType.Transform")]
        [SerializeReference] private PolymorphicValue<Transform> _moveStart = new TransformConstantValue();
        [ShowIf("@_motionType == MotionType.None && this._moveObjectType == MoveObjectType.Transform")]
        [SerializeReference] private PolymorphicValue<Transform> _moveEnd = new TransformConstantValue();
        [ShowIf("@_motionType == MotionType.None && !_useInitialPositionAsStart && this._moveObjectType != MoveObjectType.Transform")]
        [SerializeField] private Vector3 _positionStart;
        [ShowIf("@_motionType == MotionType.None && this._moveObjectType != MoveObjectType.Transform")]
        [SerializeField] private Vector3 _positionEnd;
        [ShowIf("@_motionType == MotionType.None && this._moveObjectType != MoveObjectType.Transform")]
        [SerializeField] private bool _isRelative;
        [ShowIf(nameof(_motionType), MotionType.Shake)]
        [SerializeField] private Vector3 _shakeStrength = Vector3.one;
        [ShowIf(nameof(_motionType), MotionType.Shake)]
        [SerializeField] private int _vibratoShake = 10;
        [ShowIf(nameof(_motionType), MotionType.Shake)]
        [SerializeField] private float _randomnessShake = 90f;
        [ShowIf(nameof(_motionType), MotionType.Shake)]
        [SerializeField] private bool _fadeOutShake = true;
        [ShowIf(nameof(_motionType), MotionType.Punch)]
        [SerializeField] private Vector3 _punch = Vector3.one;
        [ShowIf(nameof(_motionType), MotionType.Punch)]
        [SerializeField] private int _vibratoPunch = 10;
        [ShowIf(nameof(_motionType), MotionType.Punch)]
        [SerializeField] private float _elasticityPunch = 1f;

        private Dictionary<Transform, Vector3> _cachedPositions = new();


        #endregion

        #region Properties

        public MoveObjectType MoveType
        {
            get => _moveObjectType;
            set => _moveObjectType = value;
        }

        public MotionType Motion
        {
            get => _motionType;
            set => _motionType = value;
        }

        public Transform[] MovedObjects
        {
            get => _movedObjects;
            set => _movedObjects = value;
        }

        public bool UseInitialPositionAsStart
        {
            get => _useInitialPositionAsStart;
            set => _useInitialPositionAsStart = value;
        }

        public PolymorphicValue<Transform> MoveStart
        {
            get => _moveStart;
            set => _moveStart = value;
        }

        public PolymorphicValue<Transform> MoveEnd
        {
            get => _moveEnd;
            set => _moveEnd = value;
        }

        public Vector3 PositionStart
        {
            get => _positionStart;
            set => _positionStart = value;
        }

        public Vector3 PositionEnd
        {
            get => _positionEnd;
            set => _positionEnd = value;
        }

        public bool IsRelative
        {
            get => _isRelative;
            set => _isRelative = value;
        }

        public Vector3 ShakeStrength
        {
            get => _shakeStrength;
            set => _shakeStrength = value;
        }

        public int VibratoShake
        {
            get => _vibratoShake;
            set => _vibratoShake = value;
        }

        public float RandomnessShake
        {
            get => _randomnessShake;
            set => _randomnessShake = value;
        }

        public bool FadeOutShake
        {
            get => _fadeOutShake;
            set => _fadeOutShake = value;
        }

        public Vector3 Punch
        {
            get => _punch;
            set => _punch = value;
        }

        public int VibratoPunch
        {
            get => _vibratoPunch;
            set => _vibratoPunch = value;
        }

        public float ElasticityPunch
        {
            get => _elasticityPunch;
            set => _elasticityPunch = value;
        }

        #endregion

        #region Override

        public override Tween Play()
        {
            if (_movedObjects == null || _movedObjects.Length == 0)
                return null;

            Sequence sequence = DOTween.Sequence();
            
            foreach (var movedObject in _movedObjects)
            {
                if (movedObject == null)
                    continue;

                if (!_cachedPositions.ContainsKey(movedObject))
                {
                    RectTransform rect = movedObject.GetComponent<RectTransform>();
                    _cachedPositions[movedObject] = rect ? rect.anchoredPosition : movedObject.position;
                }

                Tween objectTween = null;
                switch (_motionType)
                {
                    case MotionType.None:
                        objectTween = PlayMoveTween(movedObject);
                        break;
                    case MotionType.Shake:
                        {
                            RectTransform rect = movedObject.GetComponent<RectTransform>();
                            if (rect)
                                rect.anchoredPosition = _cachedPositions[movedObject];
                            else
                                movedObject.position = _cachedPositions[movedObject];
                            objectTween = movedObject.DOShakePosition(Duration, _shakeStrength, _vibratoShake, _randomnessShake, _fadeOutShake)
                                .SetEase(_ease)
                                .SetLoops(LoopsCount, _loopType);
                            break;
                        }
                    case MotionType.Punch:
                        {
                            RectTransform rect = movedObject.GetComponent<RectTransform>();
                            if (rect)
                                rect.anchoredPosition = _cachedPositions[movedObject];
                            else
                                movedObject.position = _cachedPositions[movedObject];
                            objectTween = movedObject.DOPunchPosition(_punch, Duration, _vibratoPunch, _elasticityPunch)
                                .SetEase(_ease)
                                .SetLoops(LoopsCount, _loopType);
                            break;
                        }
                    default:
                        throw new ArgumentOutOfRangeException();
                }
                
                if (objectTween != null)
                    sequence.Join(objectTween);
            }
            
            SetTarget(_movedObjects[0]?.gameObject);
            SetTweenRaw(sequence);
            return Tween;
        }

        #endregion

        #region Private

        private Tween PlayMoveTween(Transform movedObject)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            Vector3 initialStartPos = rect ? rect.anchoredPosition : movedObject.position;
            switch (_moveObjectType)
            {
                case MoveObjectType.Vector:
                    return VectorWorldTween(movedObject, initialStartPos);
                case MoveObjectType.Transform:
                    return TransformTween(movedObject, initialStartPos);
                case MoveObjectType.X:
                    return XTween(movedObject, initialStartPos);
                case MoveObjectType.Y:
                    return YTween(movedObject, initialStartPos);
                case MoveObjectType.Z:
                    return ZTween(movedObject, initialStartPos);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private Tween TransformTween(Transform movedObject, Vector3 initialStartPos)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            Tween tween = !rect
                ? movedObject.DOMove(_moveEnd.Value.position, Duration)
                    .From(!_useInitialPositionAsStart? _moveStart.Value.position : initialStartPos)
                : rect.DOAnchorPos(_moveEnd.Value.position, Duration)
                    .From(!_useInitialPositionAsStart? _moveStart.Value.position : initialStartPos);
            
            return tween.SetEase(_ease).SetLoops(LoopsCount, _loopType);
        }

        private Tween YTween(Transform movedObject, Vector3 initialStartPos)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            var startY = !_useInitialPositionAsStart ? _positionStart.y : initialStartPos.y;
            var endY = GetEnd(startY, _positionEnd.y);
            Tween tween = !rect
                ? movedObject.DOLocalMoveY(endY, Duration).From(startY)
                : rect.DOAnchorPosY(endY, Duration).From(new Vector2(rect.anchoredPosition.x, startY));

            return tween.SetEase(_ease).SetLoops(LoopsCount, _loopType);
        }

        private Tween XTween(Transform movedObject, Vector3 initialStartPos)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            var startX = !_useInitialPositionAsStart ? _positionStart.x : initialStartPos.x;
            var endX = GetEnd(startX, _positionEnd.x);
            Tween tween = !rect
                ? movedObject.DOLocalMoveX(endX, Duration).From(startX)
                : rect.DOAnchorPosX(endX, Duration).From(new Vector2(startX, rect.anchoredPosition.y));

            return tween.SetEase(_ease).SetLoops(LoopsCount, _loopType);
        }

        private Tween ZTween(Transform movedObject, Vector3 initialStartPos)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            if(rect)
                Debug.LogError($"Trying to move by z axis, by moved object is RectTransform");
            var startZ = !_useInitialPositionAsStart ? _positionStart.z : initialStartPos.z;
            Tween tween = movedObject.DOLocalMoveZ(GetEnd(startZ, _positionEnd.z), Duration).From(startZ);

            return tween.SetEase(_ease).SetLoops(LoopsCount, _loopType);
        }

        private Tween VectorWorldTween(Transform movedObject, Vector3 initialStartPos)
        {
            RectTransform rect = movedObject.GetComponent<RectTransform>();
            var start = !_useInitialPositionAsStart ? _positionStart : initialStartPos;
            var end = GetEnd(start, _positionEnd);
            Tween tween = !rect
                ? movedObject.DOMove(end, Duration).From(start)
                : rect.DOAnchorPos(end, Duration).From(start);

            return tween.SetEase(_ease).SetLoops(LoopsCount, _loopType);
        }

        private float GetEnd(float start, float end) => _isRelative ? start + end : end;
        private Vector3 GetEnd(Vector3 start, Vector3 end) => _isRelative ? start + end : end;

        #endregion

        #region Public

        public override void Pause()
        {
            Tween.Pause();
        }

        #endregion
    }
}
#endif
