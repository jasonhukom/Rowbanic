using UnityEngine;

namespace Rowbanic.PackTools
{
    /// <summary>
    /// Drives a 4x4 walk sheet (rows: down, left, right, up; 4 frames per row) from a Rigidbody2D velocity.
    /// Optional helper: delete it if your TopDownPlayerController2D already animates the sprite.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer)), AddComponentMenu("Rowbanic/Simple Directional Sprite Animator")]
    public class SimpleDirectionalSpriteAnimator : MonoBehaviour
    {
        public Sprite[] sheet = new Sprite[0];   // 16 sprites, row-major
        public float framesPerSecond = 8f;
        public Rigidbody2D body;
        public int facingRow;                    // 0 down, 1 left, 2 right, 3 up

        SpriteRenderer sr; Vector3 lastPos; float t;

        void Awake() { sr = GetComponent<SpriteRenderer>(); if (body == null) body = GetComponent<Rigidbody2D>(); lastPos = transform.position; }

        void LateUpdate()
        {
            if (sheet == null || sheet.Length < 16) return;
            Vector2 v = body != null ? body.linearVelocity : (Vector2)((transform.position - lastPos) / Mathf.Max(Time.deltaTime, 0.0001f));
            lastPos = transform.position;
            bool moving = v.sqrMagnitude > 0.01f;
            if (moving)
                facingRow = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x < 0 ? 1 : 2) : (v.y < 0 ? 0 : 3);
            int frame = 0;
            if (moving) { t += Time.deltaTime * framesPerSecond; frame = ((int)t) % 4; } else t = 0;
            sr.sprite = sheet[facingRow * 4 + frame];
        }
    }
}
