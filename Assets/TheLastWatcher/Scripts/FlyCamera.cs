using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TheLastWatcher
{
    /// <summary>
    /// Простая свободная камера для осмотра карты в Play Mode.
    /// ПКМ + мышь — поворот, WASD — движение, Q/E — вниз/вверх, Shift — ускорение.
    /// Работает и со старым Input Manager, и с новым Input System.
    /// </summary>
    public class FlyCamera : MonoBehaviour
    {
        public float speed = 40f;
        public float boost = 5f;
        public float lookSensitivity = 0.15f;

        float _yaw, _pitch;

        void Start()
        {
            Vector3 e = transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void Update()
        {
            Vector3 move = Vector3.zero;
            Vector2 look = Vector2.zero;
            bool fast = false, looking = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move += Vector3.forward;
                if (kb.sKey.isPressed) move += Vector3.back;
                if (kb.aKey.isPressed) move += Vector3.left;
                if (kb.dKey.isPressed) move += Vector3.right;
                if (kb.eKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed) move += Vector3.down;
                fast = kb.leftShiftKey.isPressed;
            }
            if (mouse != null)
            {
                looking = mouse.rightButton.isPressed;
                look = mouse.delta.ReadValue();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W)) move += Vector3.forward;
            if (Input.GetKey(KeyCode.S)) move += Vector3.back;
            if (Input.GetKey(KeyCode.A)) move += Vector3.left;
            if (Input.GetKey(KeyCode.D)) move += Vector3.right;
            if (Input.GetKey(KeyCode.E)) move += Vector3.up;
            if (Input.GetKey(KeyCode.Q)) move += Vector3.down;
            fast = Input.GetKey(KeyCode.LeftShift);
            looking = Input.GetMouseButton(1);
            look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif

            if (looking)
            {
                _yaw += look.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * lookSensitivity, -89f, 89f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            float s = speed * (fast ? boost : 1f) * Time.deltaTime;
            transform.Translate(move * s, Space.Self);
        }
    }
}
