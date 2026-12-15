using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ReserveWorldSigns : MonoBehaviour
    {
        private const float FullDistance = 2f;
        private const float HiddenDistance = 4f;
        private static readonly int Proximity = Shader.PropertyToID("_Proximity");

        [SerializeField] private Transform observer;
        [SerializeField] private Material litInk;
        [SerializeField] private TextMesh[] signs;

        private readonly Dictionary<Font, Material> inks = new();
        private readonly List<(MeshRenderer Renderer, Material Original)> entries = new();
        // Opacity last written to each entry's property block; NaN until first written.
        private readonly List<float> writtenOpacity = new();
        private MaterialPropertyBlock properties;

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
        }

        internal static float OpacityAtDistance(float distance) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FullDistance, HiddenDistance, distance));

        private void OnEnable()
        {
            if (!litInk || signs == null) return;
            foreach (var sign in signs)
            {
                if (!sign || !sign.font || !sign.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                if (!inks.TryGetValue(sign.font, out var ink))
                {
                    ink = new Material(litInk) { name = "Reserve painted signs • " + sign.font.name };
                    inks.Add(sign.font, ink);
                    RefreshAtlas(sign.font);
                }
                entries.Add((renderer, renderer.sharedMaterial));
                writtenOpacity.Add(float.NaN);
                renderer.sharedMaterial = ink;
            }
            Font.textureRebuilt += RefreshAtlas;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!observer) return;
            // The observer is the character, so binocular and CCTV camera cuts don't reveal remote writing.
            var eye = observer.position + Vector3.up * 1.63f;
            for (var i = 0; i < entries.Count; i++)
            {
                var renderer = entries[i].Renderer;
                if (!renderer) continue;
                var distanceSquared = (renderer.transform.position - eye).sqrMagnitude;
                var visible = distanceSquared < HiddenDistance * HiddenDistance;
                if (renderer.enabled != visible) renderer.enabled = visible;
                if (!visible) continue;
                // Only a changed opacity needs a new property block.
                var opacity = OpacityAtDistance(Mathf.Sqrt(distanceSquared));
                if (Mathf.Abs(opacity - writtenOpacity[i]) < .002f) continue;
                writtenOpacity[i] = opacity;
                properties.SetFloat(Proximity, opacity);
                renderer.SetPropertyBlock(properties);
            }
        }

        private void RefreshAtlas(Font font)
        {
            if (inks.TryGetValue(font, out var ink) && font && font.material)
                ink.mainTexture = font.material.mainTexture;
        }

        private void OnDisable()
        {
            Font.textureRebuilt -= RefreshAtlas;
            foreach (var entry in entries)
            {
                if (!entry.Renderer) continue;
                entry.Renderer.SetPropertyBlock(null);
                entry.Renderer.sharedMaterial = entry.Original;
                entry.Renderer.enabled = true;
            }
            entries.Clear();
            writtenOpacity.Clear();
            foreach (var ink in inks.Values) Destroy(ink);
            inks.Clear();
        }
    }
}
