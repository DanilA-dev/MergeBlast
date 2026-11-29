using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.Utility
{
    public class SkyboxSetter : MonoBehaviour
    {
        #region Enums

        public enum TargetType
        {
            Scene = 0,
            Camera = 1
        }

        #endregion

        #region Fields

        [Title("Skybox")]
        [SerializeField, Required] private Material _skybox;
        [SerializeField] private TargetType _target;
        [SerializeField, ShowIf(nameof(_target), TargetType.Camera)] private Camera _camera;
        [SerializeField, ShowIf(nameof(_target), TargetType.Scene)] private bool _updateEnvironment = true;
        [Title("Apply")]
        [SerializeField] private bool _setOnStart = true;

        #endregion

        #region Monobehaviour

        private void Start()
        {
            if (_setOnStart)
                Set();
        }

        #endregion

        #region Public

        public void Set() => Set(_skybox);

        public void Set(Material skybox)
        {
            if (skybox == null)
                return;

            if (_target == TargetType.Scene)
                SetScene(skybox);
            else
                SetCamera(skybox);
        }

        #endregion

        #region Private

        private void SetScene(Material skybox)
        {
            RenderSettings.skybox = skybox;

            if (_updateEnvironment)
                DynamicGI.UpdateEnvironment();
        }

        private void SetCamera(Material skybox)
        {
            var targetCamera = _camera != null ? _camera : GetComponent<Camera>();
            if (targetCamera == null)
                return;

            if (!targetCamera.TryGetComponent(out Skybox component))
                component = targetCamera.gameObject.AddComponent<Skybox>();

            component.material = skybox;
        }

        #endregion
    }
}
