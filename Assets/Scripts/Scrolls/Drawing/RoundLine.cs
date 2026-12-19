using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Draws a thick line with round corners and round ends: a circle on every point, and a bar from each point to the next.
    /// A LineRenderer makes mistakes on small round shapes, and this doesn't.
    /// The circles and bars overlap, so use a color that isn't see-through.
    /// Use Unity's material Mesh2D-Lit-Default on the Mesh Renderer. The sprite materials don't show a mesh.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoundLine : MonoBehaviour
    {
        private const int CircleCorners = 24;

        // What the Mesh2D material calls its color.
        private static readonly int ColorId = Shader.PropertyToID("_White");

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        private Mesh mesh;

        /// <summary>The points are local to this object. An empty list shows nothing.</summary>
        public void Draw(IReadOnlyList<Vector2> points, float width, Color color)
        {
            vertices.Clear();
            triangles.Clear();

            for (int i = 0; i < points.Count; i++)
            {
                AddCircle(points[i], width / 2f);
                if (i > 0)
                    AddBar(points[i - 1], points[i], width / 2f);
            }

            UpdateMesh();
            SetColor(color);
        }

        private void AddCircle(Vector2 middle, float radius)
        {
            int first = vertices.Count;
            for (int i = 0; i < CircleCorners; i++)
            {
                // Clockwise, because Unity only shows the side of a triangle that is clockwise.
                float angle = -2f * Mathf.PI * i / CircleCorners;
                vertices.Add(middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);

                // Every triangle starts at the first corner, like slices of a pizza.
                if (i >= 2)
                    AddTriangle(first, first + i - 1, first + i);
            }
        }

        private void AddBar(Vector2 from, Vector2 to, float radius)
        {
            Vector2 side = Vector2.Perpendicular(to - from).normalized * radius;

            int first = vertices.Count;
            vertices.Add(from + side);
            vertices.Add(to + side);
            vertices.Add(to - side);
            vertices.Add(from - side);

            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
        }

        private void AddTriangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        private void UpdateMesh()
        {
            if (mesh == null)
            {
                // It is made again every time, so it doesn't have to be saved in the scene.
                mesh = new Mesh { name = "RoundLine", hideFlags = HideFlags.HideAndDontSave };
                // The normal limit is 65,000 vertices, and a long drawing can have more.
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
        }

        /// <summary>Changes the color without drawing the line again. Only this line changes.</summary>
        public void SetColor(Color color)
        {
            // Changing the material would change every object that uses it.
            var properties = new MaterialPropertyBlock();
            properties.SetColor(ColorId, color);
            GetComponent<MeshRenderer>().SetPropertyBlock(properties);
        }

        private void OnDestroy()
        {
            // Destroy doesn't work outside Play mode.
            if (Application.isPlaying)
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
        }
    }
}
