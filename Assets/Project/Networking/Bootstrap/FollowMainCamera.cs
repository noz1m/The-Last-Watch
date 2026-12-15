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
        private Transform _camTransform;

        private void LateUpdate()
        {
            if (!_camTransform)
            {
                var cam = Camera.main;
                if (cam == null) return;
                _camTransform = cam.transform;
            }
            var pos = transform.position;
            var camPos = _camTransform.position;
            pos.x = camPos.x;
            pos.z = camPos.z;
            transform.position = pos;
        }
    }
}
