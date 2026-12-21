#if UNITY_EDITOR
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public static class StationLighting
    {
        private static Transform ReplaceGroup(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        public static void ArrangeLights(Transform room)
        {
            var fixtures = room.Find("Night station fixtures");
            // Mount each set on a joist. Keep the original hierarchy for saved references.
            var mounts = new[] { fixtures, ReplaceGroup(fixtures, "Second pendant"),
                ReplaceGroup(fixtures, "Third pendant"), ReplaceGroup(fixtures, "Fourth pendant") };
            for (int i = 0; i < mounts.Length; i++)
            {
                var mount = mounts[i];
                var offset = new Vector3(i % 2 == 0 ? 1.96f : -1.96f, 0, i < 2 ? -2.12f : 2.12f);
                if (i > 0) mount.localPosition = offset;
                foreach (var part in new[] { "Pendant stem", "Pendant shroud", "Pendant diffuser", "Pendant warm pool" })
                {
                    var original = fixtures.Find(part);
                    var item = i == 0 ? original : Object.Instantiate(original, mount, false);
                    item.name = part;
                    item.localPosition = (i == 0 ? offset : Vector3.zero) + Vector3.up * original.localPosition.y;
                    if (item.TryGetComponent<Renderer>(out var mesh))
                        mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var light = mount.Find("Pendant warm pool").GetComponent<Light>();
                light.type = LightType.Spot;
                light.transform.localRotation = Quaternion.Euler(90,0,0);
                light.intensity = 8f;
                light.range = 6.8f;
                light.spotAngle = 136f;
                light.innerSpotAngle = 94f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
            }
            // A broad indirect fill below the cross-beam avoids the near-field hotspot.
            var fill = fixtures.Find("Ceiling bounce").GetComponent<Light>();
            fill.transform.localPosition = new Vector3(0, 2.42f, 0);
            fill.intensity = 1.45f;
            fill.range = 6.5f;
            fill.shadows = LightShadows.None;
            var desk = room.Find("Watch-Terminal/Desk practical light").GetComponent<Light>();
            desk.type = LightType.Spot;
            desk.transform.localRotation = Quaternion.Euler(90,0,0);
            desk.spotAngle = 126f;
            desk.innerSpotAngle = 76f;
            desk.intensity = 1.4f;
            desk.shadows = LightShadows.None;
        }
    }
}
#endif
