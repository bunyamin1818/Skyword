using UnityEngine;
using UnityEngine.UI;
namespace Skyword.UI
{
    public sealed class SparkLayer : MonoBehaviour
    {
        SparkMesh particles;
        public void Emit(Vector2 center, int count, float radius)
        {
            if (!particles)
            {
                particles = UiKit.Full(transform, "Sparkles").gameObject.AddComponent<SparkMesh>();
                particles.raycastTarget = false;
            }
            particles.transform.SetAsLastSibling();
            particles.Emit(center, count, radius);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SparkMesh : MaskableGraphic
    {
        struct Particle
        {
            public Vector2 origin, velocity; public float start, size; public Color32 tint;
        }
        readonly Particle[] items = new Particle[112];
        int count;
        public void Emit(Vector2 center, int amount, float radius)
        {
            for (int i = 0; i < amount && count < items.Length; i++)
            {
                float angle = i * 2 * Mathf.PI / amount;
                items[count++] = new Particle
                {
                    origin = center,
                    velocity = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Random.Range(.45f, 1f) * radius,
                    start = Time.time,
                    size = Random.Range(4f, 9f),
                    tint = i % 3 == 0 ? new Color32(110, 246, 255, 255) : new Color32(255, 200, 46, 255)
                };
            }
            SetVerticesDirty();
        }
        void Update()
        {
            if (count == 0)
                return;
            for (int i = count - 1; i >= 0; i--)
                if (Time.time - items[i].start > .65f)
                    items[i] = items[--count];
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < count; i++)
            {
                var p = items[i];
                float t = Mathf.Clamp01((Time.time - p.start) / .65f);
                Vector2 at = p.origin + p.velocity * (1 - (1 - t) * (1 - t)) + Vector2.down * (55 * t * t);
                int first = vh.currentVertCount;
                vh.AddVert(at, Color.white, Vector2.zero);
                for (int j = 0; j < 10; j++)
                {
                    float a = j * Mathf.PI / 5 + t * 5;
                    vh.AddVert(at + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * p.size * (1 - t * t) * (j % 2 == 0 ? 1 : .44f), p.tint, Vector2.zero);
                    vh.AddTriangle(first, first + 1 + j, first + 1 + (j + 1) % 10);
                }
            }
        }
    }
}
