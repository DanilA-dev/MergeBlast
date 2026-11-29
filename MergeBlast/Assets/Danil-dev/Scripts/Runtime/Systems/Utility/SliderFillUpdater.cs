#if DOTWEEN
using D_Dev.PolymorphicValueSystem;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace D_Dev.Utility
{
    public class SliderFillUpdater : MonoBehaviour
    {
        #region Fields

        [Title("Components")]
        [SerializeField] protected Slider _slider;
        [SerializeField] protected Slider _trailSlider;
        [SerializeField] protected bool _updateText;
        [ShowIf(nameof(_updateText))]
        [SerializeField] protected TMP_Text _text;
        [ShowIf(nameof(_updateText))]
        [SerializeField] protected string _textFormat = "{0:0} / {1:0}";

        [FoldoutGroup("Values")]
        [SerializeReference] protected PolymorphicValue<float> _valueToListen = new FloatConstantValue();
        [FoldoutGroup("Values")]
        [SerializeReference] protected PolymorphicValue<float> _maxValue = new FloatConstantValue();

        [FoldoutGroup("Trail")]
        [ShowIf("@_trailSlider != null")]
        [SerializeField, Min(0f)] protected float _trailDelay = 0.4f;
        [FoldoutGroup("Trail")]
        [ShowIf("@_trailSlider != null")]
        [SerializeField, Min(0.01f)] protected float _trailSpeed = 1f;
        [FoldoutGroup("Trail")]
        [ShowIf("@_trailSlider != null")]
        [SerializeField] protected Ease _trailEase = Ease.OutQuad;
        [FoldoutGroup("Trail")]
        [ShowIf("@_trailSlider != null")]
        [SerializeField] protected bool _trailOnIncrease;
        [FoldoutGroup("Trail")]
        [ShowIf("@_trailSlider != null")]
        [SerializeField] protected bool _ignoreTimeScale;

        [FoldoutGroup("Events")]
        public UnityEvent<float> OnChanged;

        private Tween _trailTween;
        private float _progress;

        #endregion

        #region Properties

        public float Progress => _progress;

        #endregion

        #region Monobehaviour

        private void Reset()
        {
            if (_slider == null)
                TryGetComponent(out _slider);
        }

        private void OnEnable() => SubscribeAndRefresh();

        private void OnDisable()
        {
            Unsubscribe();
            _trailTween?.Kill();
        }

        #endregion

        #region Public

        public void Bind(PolymorphicValue<float> value, PolymorphicValue<float> maxValue)
        {
            if (isActiveAndEnabled)
                Unsubscribe();

            _valueToListen = value;
            _maxValue = maxValue;

            if (isActiveAndEnabled)
                SubscribeAndRefresh();
        }

        public virtual void UpdateFillAmount(float current) => UpdateFillAmount(current, GetMaxValue());

        public virtual void UpdateFillAmount(float current, float max)
        {
            UpdateFillAmountResult(GetProgress(current, max));
            UpdateText(current, max);
        }

        public virtual void UpdateFillAmountResult(float progress)
        {
            ApplyFill(Mathf.Clamp01(progress));
            OnChanged?.Invoke(_progress);
        }

        public void SetInstant(float progress)
        {
            _trailTween?.Kill();
            _progress = Mathf.Clamp01(progress);

            if (_slider != null)
                _slider.normalizedValue = _progress;

            if (_trailSlider != null)
                _trailSlider.normalizedValue = _progress;
        }

        public void ResetFill() => SetInstant(0f);

        #endregion

        #region Private

        private void SubscribeAndRefresh()
        {
            if (_valueToListen == null)
                return;

            _valueToListen.OnValueChanged += UpdateFillAmount;
            var max = GetMaxValue();
            SetInstant(GetProgress(_valueToListen.Value, max));
            UpdateText(_valueToListen.Value, max);
        }

        private void Unsubscribe()
        {
            if (_valueToListen != null)
                _valueToListen.OnValueChanged -= UpdateFillAmount;
        }

        private void ApplyFill(float progress)
        {
            if (_trailSlider == null || _slider == null)
            {
                SetInstant(progress);
                return;
            }

            var isIncrease = progress > _progress;
            _progress = progress;

            if (isIncrease && _trailOnIncrease)
            {
                _trailSlider.normalizedValue = progress;
                PlayTrail(_slider, progress);
                return;
            }

            _slider.normalizedValue = progress;

            if (isIncrease)
            {
                _trailTween?.Kill();
                _trailSlider.normalizedValue = progress;
                return;
            }

            PlayTrail(_trailSlider, progress);
        }

        private void PlayTrail(Slider slider, float progress)
        {
            _trailTween?.Kill();
            _trailTween = DOTween.To(() => slider.normalizedValue, value => slider.normalizedValue = value, progress, _trailSpeed)
                .SetSpeedBased()
                .SetDelay(_trailDelay)
                .SetEase(_trailEase)
                .SetUpdate(_ignoreTimeScale)
                .SetTarget(slider);
        }

        private void UpdateText(float current, float max)
        {
            if (!_updateText || _text == null)
                return;

            _text.text = string.Format(_textFormat, current, max);
        }

        private float GetMaxValue() => _maxValue?.Value ?? 0f;

        private float GetProgress(float current, float max) => max > 0f ? current / max : 0f;

        #endregion
    }
}
#endif
