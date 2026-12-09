using UnityEngine;
using UnityEngine.InputSystem;

namespace FarmLab
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [SerializeField] float speed = 4f;
        Rigidbody2D body;
        Animator animator;
        Vector2 movement;
        int direction; // Down, Right, Up, Left; matches the source sheet rows.
        static readonly int Direction = Animator.StringToHash("Direction");
        static readonly int Walking = Animator.StringToHash("Walking");
        public int Facing => direction;
        public Vector2 FacingVector => direction == 1 ? Vector2.right : direction == 3 ? Vector2.left : direction == 2 ? Vector2.up : Vector2.down;
        public bool ActionLocked { get; private set; }

        public void SetFacing(int facing)
        {
            direction = Mathf.Clamp(facing, 0, 3);
            animator.SetInteger(Direction, direction);
        }

        public void SetActionLocked(bool locked)
        {
            ActionLocked = locked;
            movement = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            animator.SetBool(Walking, false);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        void Update()
        {
            if (ActionLocked) return;
            var keyboard = Keyboard.current;
            movement = Vector2.zero;
            if (keyboard != null)
            {
                movement.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                           - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                movement.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                           - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            }
            // Keep four-direction animation and movement aligned; horizontal wins ties.
            if (movement.x != 0) movement.y = 0;
            if (movement != Vector2.zero)
                direction = movement.x > 0 ? 1 : movement.x < 0 ? 3 : movement.y > 0 ? 2 : 0;
            animator.SetInteger(Direction, direction);
            animator.SetBool(Walking, movement != Vector2.zero);
        }

        void FixedUpdate() => body.linearVelocity = movement * speed;
        void OnDisable()
        {
            ActionLocked = false;
            movement = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }
}
