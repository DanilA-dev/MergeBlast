#if D_DEV_PLAYGAMA_BRIDGE && UNITY_WEBGL
using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using D_Dev.SaveSystem;
using Newtonsoft.Json;
using Playgama;
using Sirenix.OdinInspector;
using UnityEngine;

namespace D_Dev.PluginPlaygamaBridge
{
    [Serializable]
    public class PlaygamaBridgeSaveConfig : ISaveConfig
    {
        #region Fields

        [SuffixLabel("sec")]
        [SerializeField, Min(0f)] private float _minSyncInterval = 60f;

        private readonly Dictionary<string, string> _cache = new();
        private readonly HashSet<string> _dirtyKeys = new();
        private bool _isFlushScheduled;
        private bool _isTimedSyncScheduled;
        private float _lastSyncTime;

        #endregion

        #region Public

        public void Save<T>(string key, T value)
        {
            SetField(key, Serialize(value));
            ScheduleFlush();
        }

        public UniTask SaveAsync<T>(string key, T value)
        {
            SetField(key, Serialize(value));
            ScheduleTimedSync();
            return UniTask.CompletedTask;
        }

        public async UniTask<T> LoadAsync<T>(string key, T defaultValue = default)
        {
            var json = await GetField(key);
            if (string.IsNullOrEmpty(json))
                return defaultValue;

            try
            {
                return JsonConvert.DeserializeObject<T>(json, SaveSerializer.Settings);
            }
            catch (JsonException e)
            {
                Debug.LogError($"[PlaygamaBridgeSaveConfig] Failed to parse '{key}': {e.Message}");
                return defaultValue;
            }
        }

        public async UniTask<bool> HasKeyAsync(string key) => !string.IsNullOrEmpty(await GetField(key));

        public UniTask DeleteKeyAsync(string key)
        {
            _cache[key] = string.Empty;
            _dirtyKeys.Remove(key);
            return Delete(new List<string> { key });
        }

        public UniTask DeleteAllAsync()
        {
            var keys = _cache.Keys.ToList();
            foreach (var key in keys)
                _cache[key] = string.Empty;

            _dirtyKeys.Clear();
            return keys.Count > 0 ? Delete(keys) : UniTask.CompletedTask;
        }

        #endregion

        #region Private

        private static string Serialize<T>(T value)
            => JsonConvert.SerializeObject(value, Formatting.None, SaveSerializer.Settings);

        private async UniTask<string> GetField(string key)
        {
            if (_cache.TryGetValue(key, out var cached))
                return cached;

            var source = new UniTaskCompletionSource<string>();
            Bridge.storage.Get(key, (success, data) =>
            {
                if (!success)
                    Debug.LogWarning($"[PlaygamaBridgeSaveConfig] Failed to load '{key}'");

                source.TrySetResult(success ? data : null);
            });

            var value = await source.Task ?? string.Empty;
            if (!_cache.ContainsKey(key))
                _cache[key] = value;

            return _cache[key];
        }

        private void SetField(string key, string json)
        {
            if (_cache.TryGetValue(key, out var cached) && cached == json)
                return;

            _cache[key] = json;
            _dirtyKeys.Add(key);
        }

        private static UniTask Delete(List<string> keys)
        {
            var source = new UniTaskCompletionSource();
            Bridge.storage.Delete(keys, success =>
            {
                if (!success)
                    Debug.LogWarning($"[PlaygamaBridgeSaveConfig] Failed to delete {string.Join(", ", keys)}");

                source.TrySetResult();
            });
            return source.Task;
        }

        private void ScheduleFlush()
        {
            if (_isFlushScheduled || _dirtyKeys.Count == 0)
                return;

            _isFlushScheduled = true;
            FlushAtEndOfFrame().Forget();
        }

        private async UniTaskVoid FlushAtEndOfFrame()
        {
            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            _isFlushScheduled = false;
            Sync();
        }

        private void ScheduleTimedSync()
        {
            if (_isTimedSyncScheduled || _dirtyKeys.Count == 0)
                return;

            _isTimedSyncScheduled = true;
            TimedSync().Forget();
        }

        private async UniTaskVoid TimedSync()
        {
            float wait;
            while ((wait = _lastSyncTime + _minSyncInterval - Time.unscaledTime) > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(wait), DelayType.UnscaledDeltaTime);

            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            _isTimedSyncScheduled = false;
            Sync();
        }

        private void Sync()
        {
            if (_dirtyKeys.Count == 0)
                return;

            var data = new Dictionary<string, object>();
            foreach (var key in _dirtyKeys)
                data[key] = _cache[key];

            _dirtyKeys.Clear();
            _lastSyncTime = Time.unscaledTime;

            Bridge.storage.Set(data, success =>
            {
                if (!success)
                    Debug.LogWarning($"[PlaygamaBridgeSaveConfig] Failed to save {string.Join(", ", data.Keys)}");
            });
        }

        #endregion
    }
}
#endif
