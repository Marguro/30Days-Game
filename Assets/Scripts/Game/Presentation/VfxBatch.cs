using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// All living particles of one picture, drawn as one mesh. The particles sit in a fixed array, so playing an
    /// effect makes no garbage. VfxPlayer creates and feeds these.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class VfxBatch : MaskableGraphic
    {
        private struct Particle
        {
            public MotionKind kind;
            public Vector2 position, velocity;
            public float age, life, size, angle, spin, gravity;
            public Color32 color;
        }

        private Texture picture;
        private Particle[] particles;
        private int count;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        public int Count => count;

        public void Set(Texture texture, int capacity)
        {
            picture = texture;
            particles = new Particle[capacity];
            raycastTarget = false;
            SetMaterialDirty();
        }

        public void Emit(VfxEffect effect, Vector2 at)
        {
            for (int i = 0; i < effect.count && count < particles.Length; i++)
            {
                float angle = (effect.direction + Random.Range(-0.5f, 0.5f) * effect.spread) * Mathf.Deg2Rad;
                var offset = new Vector2(Random.Range(-0.5f, 0.5f) * effect.area.x, Random.Range(-0.5f, 0.5f) * effect.area.y);
                particles[count++] = new Particle
                {
                    kind = effect.kind,
                    position = at + offset,
                    velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(effect.speed.x, effect.speed.y),
                    life = Mathf.Max(0.05f, Random.Range(effect.lifetime.x, effect.lifetime.y)),
                    size = Random.Range(effect.size.x, effect.size.y),
                    angle = Random.Range(0f, 360f),
                    spin = Random.Range(-effect.spin, effect.spin),
                    gravity = effect.gravity,
                    color = Color.Lerp(effect.colorA, effect.colorB, Random.value)
                };
            }

            SetVerticesDirty();
        }

        /// <summary>Removes the particles the player has just switched off.</summary>
        public void DropDisallowed()
        {
            for (int i = count - 1; i >= 0; i--)
            {
                if (!AnimationSettings.Allows(particles[i].kind))
                    particles[i] = particles[--count];
            }

            SetVerticesDirty();
        }

        public void Step(float seconds)
        {
            if (count == 0)
                return;

            for (int i = count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.age += seconds;
                if (p.age >= p.life)
                {
                    particles[i] = particles[--count];
                    continue;
                }

                p.velocity.y -= p.gravity * seconds;
                p.position += p.velocity * seconds;
                p.angle += p.spin * seconds;
                particles[i] = p;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < count; i++)
            {
                Particle p = particles[i];
                float left = 1f - p.age / p.life;
                float half = p.size * 0.5f * (0.4f + 0.6f * left);
                float radians = p.angle * Mathf.Deg2Rad;
                Vector2 right = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * half;
                Vector2 up = new Vector2(-right.y, right.x);

                Color32 tint = p.color;
                tint.a = (byte)(tint.a * Mathf.Clamp01(left * 2f));

                int start = mesh.currentVertCount;
                mesh.AddVert(p.position - right - up, tint, new Vector2(0f, 0f));
                mesh.AddVert(p.position - right + up, tint, new Vector2(0f, 1f));
                mesh.AddVert(p.position + right + up, tint, new Vector2(1f, 1f));
                mesh.AddVert(p.position + right - up, tint, new Vector2(1f, 0f));
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
