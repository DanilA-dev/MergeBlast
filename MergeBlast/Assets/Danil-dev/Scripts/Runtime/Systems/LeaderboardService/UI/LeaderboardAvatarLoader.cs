using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace D_Dev.LeaderboardService.UI
{
    public static class LeaderboardAvatarLoader
    {
        #region Fields

        private static readonly Dictionary<string, Sprite> _cache = new();
        private static readonly Dictionary<string, UniTask<Sprite>> _loading = new();

        #endregion

        #region Public

        public static async UniTask<Sprite> Load(string url, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(url))
                return null;

            if (_cache.TryGetValue(url, out var cached))
                return cached;

            if (!_loading.TryGetValue(url, out var task))
            {
                task = Download(url).Preserve();
                _loading.Add(url, task);
            }

            return await task.AttachExternalCancellation(cancellationToken);
        }

        #endregion

        #region Private

        private static async UniTask<Sprite> Download(string url)
        {
            Sprite sprite = null;

            using (var request = UnityWebRequestTexture.GetTexture(url))
            {
                try
                {
                    await request.SendWebRequest();

                    var texture = DownloadHandlerTexture.GetContent(request);
                    if (texture != null)
                        sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning($"[LeaderboardAvatarLoader] Failed to load {url}: {exception.Message}");
                }
            }

            _loading.Remove(url);

            if (sprite != null)
                _cache[url] = sprite;

            return sprite;
        }

        #endregion
    }
}
