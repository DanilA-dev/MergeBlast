using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MergeBlast.Enemies.Merging
{
    public sealed class MergeBallEffects : MonoBehaviour
    {
        #region Fields

        [SerializeField] private TMP_FontAsset _font;
        private readonly Dictionary<MergeBall, (Transform Root, LineRenderer Ring, LineRenderer Rail, LineRenderer Health)> _indicators = new();
        private Material _lineMaterial;

        private static readonly Color GrowthColor = new(0.24f, 1f, 0.72f);
        private static readonly Color DamageColor = new(1f, 0.42f, 0.16f);
        private static readonly Color FuseColor = new(1f, 0.84f, 0.25f);

        #endregion

        #region Monobehaviour

        private void OnDestroy()
        {
            if (_lineMaterial != null)
                Destroy(_lineMaterial);
        }

        #endregion

        #region Internal

        internal void DrawBall(MergeBall ball, Transform camera, float fuse)
        {
            if (!_indicators.TryGetValue(ball, out var view))
            {
                var root = new GameObject("Ball Indicators").transform;
                root.SetParent(ball.transform, false);
                view = (root, CreateLine(root, "Fuse", FuseColor, 0.045f),
                    CreateLine(root, "HP Track", new Color(0.17f, 0.19f, 0.24f), 0.08f),
                    CreateLine(root, "HP", new Color(0.45f, 1f, 0.55f), 0.05f));
                _indicators.Add(ball, view);
            }

            var radius = ball.WorldRadius;
            var front = ball.transform.position - camera.forward * (radius + 0.06f);
            view.Root.SetPositionAndRotation(front, camera.rotation);
            view.Ring.enabled = ball.State == MergeBall.BallState.Bomb;
            if (view.Ring.enabled)
                DrawArc(view.Ring, radius * 1.13f, fuse, false);

            var hp = Mathf.Clamp01(ball.CurrentHealth / Mathf.Max(1f, ball.MaxHealth));
            var left = new Vector3(-radius * 0.65f, -radius * 0.69f);
            var right = new Vector3(radius * 0.65f, left.y);
            DrawBar(view.Rail, left, right);
            DrawBar(view.Health, left + Vector3.back * 0.015f, Vector3.Lerp(left, right, hp) + Vector3.back * 0.015f);
        }

        internal void Forget(MergeBall ball)
        {
            if (_indicators.Remove(ball, out var view) && view.Root != null)
            {
                view.Root.gameObject.SetActive(false);
                Destroy(view.Root.gameObject);
            }
        }

        internal void PlayMerge(Vector3 position, float radius) =>
            StartCoroutine(AnimateWave(position, radius * 1.5f, FuseColor, 0.24f, false, true));

        internal void PlayBlast(Vector3 position, float radius, bool damage) =>
            StartCoroutine(AnimateWave(position, radius, damage ? DamageColor : GrowthColor, damage ? 0.32f : 0.65f, damage, false));

        internal void ShowAmount(Vector3 position, long amount, bool damage)
        {
            var marker = new GameObject(damage ? "Damage Amount" : "Growth Amount");
            marker.transform.SetParent(transform, false);
            var label = marker.AddComponent<TextMeshPro>();
            label.font = _font;
            label.text = (damage ? "−" : "+") + amount;
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            StartCoroutine(AnimateAmount(label, position + Vector3.up * 0.5f, damage ? DamageColor : GrowthColor));
        }

        #endregion

        #region Private

        private LineRenderer CreateLine(Transform parent, string name, Color color, float width)
        {
            if (_lineMaterial == null)
                _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = _lineMaterial;
            line.useWorldSpace = false;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static void DrawBar(LineRenderer line, Vector3 left, Vector3 right)
        {
            line.positionCount = 2;
            line.SetPosition(0, left);
            line.SetPosition(1, right);
        }

        private static void DrawArc(LineRenderer line, float radius, float fraction, bool sharp)
        {
            var segments = Mathf.Max(1, Mathf.CeilToInt(32 * fraction));
            line.positionCount = segments + 1;
            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.PI * 2f * fraction * i / segments;
                var pointRadius = sharp && (i & 1) == 1 ? radius * 0.78f : radius;
                line.SetPosition(i, new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * pointRadius);
            }
        }

        private IEnumerator AnimateWave(Vector3 position, float radius, Color color, float duration, bool sharp, bool contract)
        {
            var root = new GameObject("Merge Wave").transform;
            root.SetParent(transform, false);
            var line = CreateLine(root, "Wave", color, sharp ? 0.10f : 0.065f);
            var particles = new LineRenderer[8];
            for (var i = 0; i < particles.Length; i++)
                particles[i] = CreateLine(root, "Particle", color, sharp ? 0.07f : 0.035f);

            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                var camera = Camera.main;
                if (camera != null)
                    root.SetPositionAndRotation(position - camera.transform.forward * 1.2f, camera.transform.rotation);

                var progress = elapsed / duration;
                var currentRadius = radius * (contract ? 1f - progress * 0.42f : Mathf.Lerp(0.12f, 1f, progress));
                color.a = 1f - progress;
                line.startColor = line.endColor = color;
                DrawArc(line, currentRadius, 1f, sharp);
                for (var i = 0; i < particles.Length; i++)
                {
                    var angle = i * Mathf.PI * 2f / particles.Length;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                    var point = direction * (currentRadius * (sharp ? 1.15f : 0.92f));
                    particles[i].startColor = particles[i].endColor = color;
                    DrawBar(particles[i], point, point + direction * (sharp ? 0.23f : 0.06f));
                }
                yield return null;
            }

            Destroy(root.gameObject);
        }

        private IEnumerator AnimateAmount(TextMeshPro label, Vector3 position, Color color)
        {
            const float duration = 0.7f;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                var camera = Camera.main;
                if (camera != null)
                    label.transform.SetPositionAndRotation(position + camera.transform.up * elapsed -
                        camera.transform.forward * 1.5f, camera.transform.rotation);
                color.a = 1f - elapsed / duration;
                label.color = color;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        #endregion
    }
}
