using UnityEditor;
using UnityEngine;

namespace D_Dev.RagdollCreator
{
    public class RagdollCreatorWindow : EditorWindow
    {
        [SerializeField] private Transform _characterRoot;
        [SerializeField] private Animator _animator;
        [SerializeField] private RagdollBones _bones = new();
        [SerializeField] private RagdollCreatorSettings _settings = new();

        private SerializedObject _serializedObject;
        private Vector2 _scroll;
        private string _message;
        private MessageType _messageType;

        [MenuItem("Tools/D_Dev/Utility/Ragdoll Creator")]
        public static void ShowWindow()
        {
            var window = GetWindow<RagdollCreatorWindow>("Ragdoll Creator");
            window.minSize = new Vector2(380, 520);
            window.TryFillFromSelection();
        }

        private void OnEnable() => _serializedObject = new SerializedObject(this);

        private void OnGUI()
        {
            _serializedObject.Update();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("Character", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_serializedObject.FindProperty(nameof(_characterRoot)));
            EditorGUILayout.PropertyField(_serializedObject.FindProperty(nameof(_animator)));

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("From Selection"))
                {
                    _serializedObject.ApplyModifiedProperties();
                    TryFillFromSelection();
                    _serializedObject.Update();
                }

                if (GUILayout.Button("Auto-fill Humanoid Bones"))
                {
                    _serializedObject.ApplyModifiedProperties();
                    FillBones();
                    _serializedObject.Update();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(_serializedObject.FindProperty(nameof(_bones)), new GUIContent("Bones"), true);
            EditorGUILayout.PropertyField(_serializedObject.FindProperty(nameof(_settings)), new GUIContent("Settings"), true);

            _serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Create Ragdoll", GUILayout.Height(30)))
                    Create();

                if (GUILayout.Button("Remove Ragdoll", GUILayout.Height(30)))
                    Remove();
            }

            if (GUILayout.Button("Reset Settings"))
            {
                Undo.RecordObject(this, "Reset Ragdoll Settings");
                _settings = new RagdollCreatorSettings();
            }

            EditorGUILayout.HelpBox(
                "Remove deletes ALL Joints, Rigidbodies and Colliders under the Pelvis bone.",
                MessageType.None);

            if (!string.IsNullOrEmpty(_message))
                EditorGUILayout.HelpBox(_message, _messageType);

            EditorGUILayout.EndScrollView();
        }

        private void TryFillFromSelection()
        {
            var go = Selection.activeGameObject;
            if (go == null)
                return;

            _characterRoot = go.transform;
            _animator = go.GetComponentInChildren<Animator>(true);
            FillBones();
        }

        private void FillBones()
        {
            if (_animator == null)
            {
                SetMessage("Assign an Animator to auto-fill bones.", MessageType.Warning);
                return;
            }

            if (_characterRoot == null)
                _characterRoot = _animator.transform;

            if (_bones.FillFromAnimator(_animator))
                SetMessage("Bones filled from humanoid avatar.", MessageType.Info);
            else
                SetMessage("Animator is not humanoid - assign bones manually.", MessageType.Warning);
        }

        private void Create()
        {
            if (RagdollCreator.Create(_characterRoot, _bones, _settings, out var error))
                SetMessage("Ragdoll created.", MessageType.Info);
            else
                SetMessage(error, MessageType.Error);
        }

        private void Remove()
        {
            if (_bones.Pelvis == null)
            {
                SetMessage("Pelvis is not assigned.", MessageType.Error);
                return;
            }

            RagdollCreator.Remove(_bones.Pelvis);
            SetMessage("Ragdoll removed.", MessageType.Info);
        }

        private void SetMessage(string message, MessageType type)
        {
            _message = message;
            _messageType = type;
        }
    }
}
