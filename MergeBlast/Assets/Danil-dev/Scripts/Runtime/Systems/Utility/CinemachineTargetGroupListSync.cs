using Cinemachine;
using D_Dev.PolymorphicValueSystem;
using D_Dev.RuntimeLists;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Utility
{
    public class CinemachineTargetGroupListSync : MonoBehaviour
    {
        #region Fields

        [SerializeField, Required] private CinemachineTargetGroup _targetGroup;
        [SerializeField] private GameObjectRuntimeList[] _lists;
        [SerializeReference] private PolymorphicValue<float> _weight = new FloatConstantValue { Value = 1f };
        [SerializeReference] private PolymorphicValue<float> _radius = new FloatConstantValue { Value = 1f };

        #endregion

        #region Monobehaviour

        private void OnEnable()
        {
            foreach (var list in _lists)
            {
                if (list == null)
                    continue;

                list.OnItemAdded += AddMember;
                list.OnItemRemoved += RemoveMember;

                foreach (var item in list.Items)
                    AddMember(item);
            }
        }

        private void OnDisable()
        {
            foreach (var list in _lists)
            {
                if (list == null)
                    continue;

                list.OnItemAdded -= AddMember;
                list.OnItemRemoved -= RemoveMember;

                foreach (var item in list.Items)
                    RemoveMember(item);
            }
        }

        #endregion

        #region Private

        private void AddMember(GameObject item)
        {
            if (item == null || _targetGroup.FindMember(item.transform) >= 0)
                return;

            _targetGroup.AddMember(item.transform, _weight.Value, _radius.Value);
        }

        private void RemoveMember(GameObject item)
        {
            if (item != null)
                _targetGroup.RemoveMember(item.transform);
        }

        #endregion
    }
}
