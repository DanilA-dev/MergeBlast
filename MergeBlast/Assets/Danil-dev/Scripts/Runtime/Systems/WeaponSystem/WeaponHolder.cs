using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using D_Dev.AnimatorView;
using D_Dev.AnimatorView.Extensions;
using D_Dev.Entity;
using D_Dev.PolymorphicValueSystem;
using D_Dev.RuntimeEntityVariables;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace D_Dev.WeaponSystem
{
    public class WeaponHolder : MonoBehaviour
    {
        #region Classes

        [Serializable]
        public class StartWeapon
        {
            [SerializeReference] public PolymorphicValue<EntityInfo> Info;
            public WeaponSlot Slot;
        }

        private struct RegisteredFrame
        {
            public AnimationClip Clip;
            public BaseClipEventHandler.ClipTimeEvent TimeEvent;
        }

        #endregion

        #region Fields

        [Title("Slots")]
        [SerializeField] private Transform _rightHolder;
        [SerializeField] private Transform _leftHolder;
        [SerializeField] private WeaponSlot _mainSlot = WeaponSlot.Right;

        [Title("Character")]
        [SerializeField] private GameObject _owner;
        [SerializeField] private BaseAnimationStatePlayer _statePlayer;
        [SerializeField] private BaseClipEventHandler _animationEventHandler;

        [Title("Start")]
        [SerializeField] private StartWeapon[] _startWeapons = Array.Empty<StartWeapon>();

        [FoldoutGroup("Events")]
        public UnityEvent<BaseWeapon> OnWeaponEquipped;
        [FoldoutGroup("Events")]
        public UnityEvent<BaseWeapon> OnWeaponUnequipped;

        private readonly Dictionary<WeaponSlot, BaseWeapon> _weapons = new();
        private readonly Dictionary<WeaponSlot, GameObject> _instances = new();
        private readonly Dictionary<WeaponSlot, int> _equipVersions = new();
        private readonly List<RegisteredFrame> _registeredFrames = new();
        private readonly List<(AnimationClip Clip, float NormalizedTime)> _framesBuffer = new();
        private BaseWeaponAnimationSet _appliedAnimationSet;
        private BaseWeaponAnimationSet _runtimeAnimationSet;
        private BaseWeapon _appliedWeapon;
        private WeaponSlot? _pairedSlot;
        private int _equipVersion;

        #endregion

        #region Events

        public event Action<BaseWeapon> OnCurrentWeaponChanged;

        #endregion

        #region Properties

        public BaseWeapon CurrentWeapon
        {
            get
            {
                if (TryGetWeapon(_mainSlot, out var main))
                    return main;

                foreach (var weapon in _weapons.Values)
                    if (weapon != null)
                        return weapon;

                return null;
            }
        }

        public GameObject Owner => _owner != null ? _owner : gameObject;
        public BaseAnimationStatePlayer StatePlayer => _statePlayer;
        public BaseClipEventHandler AnimationEventHandler => _animationEventHandler;

        #endregion

        #region Monobehaviour

        private void Start()
        {
            foreach (var startWeapon in _startWeapons)
            {
                var info = startWeapon?.Info?.Value;
                if (info != null)
                    EquipAsync(info, startWeapon.Slot).Forget();
            }
        }

        private void OnDestroy()
        {
            UnregisterAttackFrames();

            if (_runtimeAnimationSet != null)
            {
                _runtimeAnimationSet.RemoveOverrides(_statePlayer);
                Destroy(_runtimeAnimationSet);
            }

            foreach (var weapon in _weapons.Values)
                if (weapon != null)
                    weapon.Unequip();

            if (_pairedSlot.HasValue && _instances.TryGetValue(_pairedSlot.Value, out var pair) && pair != null)
                Destroy(pair);

            _pairedSlot = null;
            _weapons.Clear();
            _instances.Clear();
        }

        #endregion

        #region Public

        public void Equip(EntityInfo info) => EquipAsync(info, _mainSlot).Forget();

        public void EquipLeft(EntityInfo info) => EquipAsync(info, WeaponSlot.Left).Forget();

        public void EquipRight(EntityInfo info) => EquipAsync(info, WeaponSlot.Right).Forget();

        public async UniTask<BaseWeapon> EquipAsync(EntityInfo info, WeaponSlot slot)
        {
            if (info == null || info.EntityPrefab == null)
                return null;

            int version = NextVersion(slot);
            var prefab = await info.EntityPrefab.LoadAsync();

            if (this == null || version != _equipVersions[slot])
                return null;

            if (prefab == null)
            {
                Debug.LogError($"[WeaponHolder] Prefab of '{info.name}' is not loaded", this);
                return null;
            }

            var instance = Instantiate(prefab, GetSlotRoot(slot), false);

            if (instance.TryGetComponent(out RuntimeEntityVariablesContainer runtimeEntityVariablesContainer))
                runtimeEntityVariablesContainer.Init(info.Variables);

            var weapon = instance.GetComponentInChildren<BaseWeapon>(true);
            if (weapon == null)
            {
                Debug.LogError($"[WeaponHolder] '{info.name}' prefab has no BaseWeapon component", this);
                Destroy(instance);
                return null;
            }

            if (SetWeapon(slot, weapon, instance, version))
                return weapon;

            Destroy(instance);
            return null;
        }

        public void Equip(BaseWeapon weaponInstance, WeaponSlot slot)
        {
            if (weaponInstance == null)
                return;

            if (TryGetWeapon(slot, out var current) && current == weaponInstance)
                return;

            SetWeapon(slot, weaponInstance, weaponInstance.gameObject, NextVersion(slot));
        }

        public void Unequip(WeaponSlot slot)
        {
            int version = NextVersion(slot);
            if (_pairedSlot.HasValue)
                _equipVersions[GetOppositeSlot(slot)] = version;

            RemoveWeapon(slot);
            RefreshCurrentWeapon();
        }

        public void UnequipAll()
        {
            foreach (WeaponSlot slot in Enum.GetValues(typeof(WeaponSlot)))
            {
                NextVersion(slot);
                RemoveWeapon(slot);
            }

            RefreshCurrentWeapon();
        }

        public bool TryGetWeapon(WeaponSlot slot, out BaseWeapon weapon) =>
            _weapons.TryGetValue(_pairedSlot ?? slot, out weapon) && weapon != null;

        #endregion

        #region Private

        private bool SetWeapon(WeaponSlot slot, BaseWeapon weapon, GameObject instance, int version)
        {
            var oppositeSlot = GetOppositeSlot(slot);
            var offHandModel = weapon.OffHandModel;
            if (offHandModel != null)
            {
                if (_equipVersions.TryGetValue(oppositeSlot, out int oppositeVersion) && oppositeVersion > version)
                    return false;

                if (_leftHolder == null || _rightHolder == null || _leftHolder == _rightHolder ||
                    offHandModel == weapon.transform || !offHandModel.IsChildOf(weapon.transform))
                {
                    Debug.LogError("[WeaponHolder] A paired weapon requires two hand holders and a child off-hand model.", weapon);
                    return false;
                }
            }

            if (_weapons.TryGetValue(oppositeSlot, out var existing) && existing == weapon)
            {
                instance = _instances[oppositeSlot];
                _instances.Remove(oppositeSlot);
                _weapons.Remove(oppositeSlot);
            }

            RemoveWeapon(slot);
            if (offHandModel != null)
            {
                _equipVersions[oppositeSlot] = version;
                RemoveWeapon(oppositeSlot);
                _pairedSlot = slot;
                weapon.AttachOffHandModel(GetSlotRoot(oppositeSlot));
            }

            var root = GetSlotRoot(slot);
            if (instance.transform.parent != root)
                instance.transform.SetParent(root, false);

            _weapons[slot] = weapon;
            _instances[slot] = instance;
            weapon.Equip(Owner);
            OnWeaponEquipped?.Invoke(weapon);

            RefreshCurrentWeapon();
            return true;
        }

        private void RemoveWeapon(WeaponSlot slot)
        {
            slot = _pairedSlot ?? slot;
            if (!_weapons.TryGetValue(slot, out var weapon))
                return;

            _pairedSlot = null;
            _weapons.Remove(slot);
            _instances.TryGetValue(slot, out var instance);
            _instances.Remove(slot);

            if (weapon != null)
            {
                weapon.Unequip();
                OnWeaponUnequipped?.Invoke(weapon);
            }

            if (instance != null)
                Destroy(instance);
            else if (weapon != null)
                Destroy(weapon.gameObject);
        }

        private void RefreshCurrentWeapon()
        {
            var current = CurrentWeapon;
            if (current == _appliedWeapon)
                return;

            _appliedWeapon = current;

            UnregisterAttackFrames();
            ApplyAnimationSet(current);
            RegisterAttackFrames(current);
            OnCurrentWeaponChanged?.Invoke(current);
        }

        private void ApplyAnimationSet(BaseWeapon weapon)
        {
            var previousSet = _appliedAnimationSet;
            var previousRuntimeSet = _runtimeAnimationSet;
            var animationSet = weapon != null ? weapon.AnimationSet : null;
            _runtimeAnimationSet = animationSet != null && _statePlayer != null
                ? animationSet.CreateWithAttackSpeed(weapon.AttackAnimationState, weapon.AttackSpeed)
                : null;
            _appliedAnimationSet = _runtimeAnimationSet != null ? _runtimeAnimationSet : animationSet;

            if (_statePlayer != null && previousSet != _appliedAnimationSet)
            {
                if (_appliedAnimationSet != null)
                    _appliedAnimationSet.ApplyOverrides(_statePlayer);

                if (previousSet != null)
                    previousSet.RemoveOverrides(_statePlayer, _appliedAnimationSet);
            }

            if (previousRuntimeSet != null)
                Destroy(previousRuntimeSet);
        }

        private void RegisterAttackFrames(BaseWeapon weapon)
        {
            if (_animationEventHandler == null || weapon == null || weapon.AnimationSet == null)
                return;

            _framesBuffer.Clear();
            weapon.AnimationSet.CollectAttackFrames(_framesBuffer);

            foreach (var frame in _framesBuffer.Distinct())
            {
                var timeEvent = _animationEventHandler.AddEvent(frame.Clip, frame.NormalizedTime, weapon.RaiseAttackFrame);
                if (timeEvent != null)
                    _registeredFrames.Add(new RegisteredFrame { Clip = frame.Clip, TimeEvent = timeEvent });
            }
        }

        private void UnregisterAttackFrames()
        {
            if (_animationEventHandler != null)
                foreach (var registered in _registeredFrames)
                    _animationEventHandler.RemoveEvent(registered.Clip, registered.TimeEvent);

            _registeredFrames.Clear();
        }

        private Transform GetSlotRoot(WeaponSlot slot)
        {
            var root = slot == WeaponSlot.Left ? _leftHolder : _rightHolder;
            return root != null ? root : transform;
        }

        private static WeaponSlot GetOppositeSlot(WeaponSlot slot) =>
            slot == WeaponSlot.Left ? WeaponSlot.Right : WeaponSlot.Left;

        private int NextVersion(WeaponSlot slot) => _equipVersions[slot] = ++_equipVersion;

        #endregion
    }
}
