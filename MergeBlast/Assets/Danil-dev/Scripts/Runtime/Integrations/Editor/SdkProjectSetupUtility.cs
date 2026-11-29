#if UNITY_EDITOR
using System.Linq;
using D_Dev.CustomEventManager;
using D_Dev.CustomEventManager.Listeners;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace D_Dev.SdkIntegration.Editor
{
    public static class SdkProjectSetupUtility
    {
        #region Fields

        private const string EVENT_NAME_TYPES_PROPERTY = "_eventNameTypes";
        private const string EVENT_NAME_CONSTANT_PROPERTY = "_eventNameConstants";
        private const string PERSISTENT_CALLS_PROPERTY = "_onRaised.m_PersistentCalls.m_Calls";
        private const string OBJECT_ARGUMENT_TYPE = "UnityEngine.Object, UnityEngine";

        #endregion

        #region Public

        public static T[] FindInOpenScenes<T>() where T : Object
            => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        public static void EnsureFirstModule<T>(Object target, string propertyName, string logPrefix) where T : new()
        {
            var serializedObject = new SerializedObject(target);
            var list = serializedObject.FindProperty(propertyName);
            if (list == null || !list.isArray)
                return;

            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).managedReferenceValue is T)
                    return;
            }

            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).managedReferenceValue = new T();
            Apply(serializedObject, target, $"added {typeof(T).Name}", logPrefix);
        }

        public static void EnsureReference<T>(Object target, string propertyName, string logPrefix) where T : new()
        {
            var serializedObject = new SerializedObject(target);
            var property = serializedObject.FindProperty(propertyName);
            if (property == null || property.managedReferenceValue is T)
                return;

            var previous = property.managedReferenceValue?.GetType().Name ?? "null";
            property.managedReferenceValue = new T();
            Apply(serializedObject, target, $"replaced {previous} with {typeof(T).Name}", logPrefix);
        }

        public static T EnsureSceneObject<T>(string logPrefix) where T : Component
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning($"{logPrefix} Scene setup is not available in Play Mode");
                return null;
            }

            var existing = FindInOpenScenes<T>().FirstOrDefault();
            if (existing != null)
                return existing;

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning($"{logPrefix} No loaded active scene to create {typeof(T).Name} in");
                return null;
            }

            var gameObject = new GameObject(typeof(T).Name);
            Undo.RegisterCreatedObjectUndo(gameObject, $"Create {typeof(T).Name}");
            SceneManager.MoveGameObjectToScene(gameObject, scene);

            var component = Undo.AddComponent<T>(gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"{logPrefix} Created {typeof(T).Name} in scene {scene.name}", gameObject);
            return component;
        }

        public static void EnsureComponent<T>(GameObject gameObject, string logPrefix) where T : Component
        {
            if (FindInOpenScenes<T>().Length > 0)
                return;

            Undo.AddComponent<T>(gameObject);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log($"{logPrefix} Added {typeof(T).Name} to {gameObject.name}", gameObject);
        }

        public static void EnsureEventCalls(MonoBehaviour target, string logPrefix,
            params (EventNameConstants eventName, string methodName)[] calls)
        {
            foreach (var (eventName, methodName) in calls)
            {
                var listener = FindListener(target.gameObject, eventName);
                if (listener == null)
                    listener = CreateListener(target.gameObject, eventName, logPrefix);

                EnsurePersistentCall(listener, target, eventName, methodName, logPrefix);
            }
        }

        #endregion

        #region Private

        private static EventListener FindListener(GameObject gameObject, EventNameConstants eventName)
        {
            foreach (var listener in gameObject.GetComponents<EventListener>())
            {
                var names = new SerializedObject(listener).FindProperty(EVENT_NAME_TYPES_PROPERTY);
                for (var i = 0; i < names.arraySize; i++)
                {
                    if (names.GetArrayElementAtIndex(i).managedReferenceValue is ConstantEventNameType type
                        && type.EventName == eventName.ToString())
                        return listener;
                }
            }

            return null;
        }

        private static EventListener CreateListener(GameObject gameObject, EventNameConstants eventName, string logPrefix)
        {
            var listener = Undo.AddComponent<EventListener>(gameObject);
            var serializedObject = new SerializedObject(listener);

            var names = serializedObject.FindProperty(EVENT_NAME_TYPES_PROPERTY);
            names.arraySize = 1;
            names.GetArrayElementAtIndex(0).managedReferenceValue = new ConstantEventNameType();
            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();

            serializedObject.FindProperty(EVENT_NAME_TYPES_PROPERTY)
                .GetArrayElementAtIndex(0)
                .FindPropertyRelative(EVENT_NAME_CONSTANT_PROPERTY)
                .intValue = (int)eventName;

            Apply(serializedObject, listener, $"listens to {eventName}", logPrefix);
            return listener;
        }

        private static void EnsurePersistentCall(EventListener listener, MonoBehaviour target,
            EventNameConstants eventName, string methodName, string logPrefix)
        {
            var serializedObject = new SerializedObject(listener);
            var calls = serializedObject.FindProperty(PERSISTENT_CALLS_PROPERTY);

            for (var i = 0; i < calls.arraySize; i++)
            {
                var existing = calls.GetArrayElementAtIndex(i);
                if (existing.FindPropertyRelative("m_Target").objectReferenceValue == target
                    && existing.FindPropertyRelative("m_MethodName").stringValue == methodName)
                    return;
            }

            calls.arraySize++;
            var call = calls.GetArrayElementAtIndex(calls.arraySize - 1);
            var targetType = target.GetType();

            call.FindPropertyRelative("m_Target").objectReferenceValue = target;
            call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue =
                $"{targetType.FullName}, {targetType.Assembly.GetName().Name}";
            call.FindPropertyRelative("m_MethodName").stringValue = methodName;
            call.FindPropertyRelative("m_Mode").intValue = (int)PersistentListenerMode.Void;
            call.FindPropertyRelative("m_CallState").intValue = (int)UnityEventCallState.RuntimeOnly;

            var arguments = call.FindPropertyRelative("m_Arguments");
            arguments.FindPropertyRelative("m_ObjectArgument").objectReferenceValue = null;
            arguments.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName").stringValue = OBJECT_ARGUMENT_TYPE;
            arguments.FindPropertyRelative("m_IntArgument").intValue = 0;
            arguments.FindPropertyRelative("m_FloatArgument").floatValue = 0f;
            arguments.FindPropertyRelative("m_StringArgument").stringValue = string.Empty;
            arguments.FindPropertyRelative("m_BoolArgument").boolValue = false;

            Apply(serializedObject, listener, $"{eventName} calls {targetType.Name}.{methodName}", logPrefix);
        }

        private static void Apply(SerializedObject serializedObject, Object target, string message, string logPrefix)
        {
            serializedObject.ApplyModifiedProperties();

            if (target is Component component)
                EditorSceneManager.MarkSceneDirty(component.gameObject.scene);

            Debug.Log($"{logPrefix} {target.GetType().Name} on {target.name}: {message}", target);
        }

        #endregion
    }
}
#endif
