using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Следует за Main Camera по XZ. Используется системой дождя:
    /// дождевые частицы всегда над игроком, независимо от размера сцены.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FollowMainCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var pos = transform.position;
            pos.x = cam.transform.position.x;
            pos.z = cam.transform.position.z;
            transform.position = pos;
        }
    }
}
