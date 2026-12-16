using System.Collections.Generic;
using UnityEngine;

namespace DarkRealms
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class HandDrawnRoad : MonoBehaviour
    {
        [SerializeField] private Vector3[] points = System.Array.Empty<Vector3>();
        private Mesh mesh;
        public const float Width = 3.1f;

        public void SetPath(Vector3[] localPoints)
        {
            points = (Vector3[])localPoints.Clone();
            Rebuild();
        }

        public static Vector3[] Smooth(IReadOnlyList<Vector3> samples)
        {
            if (samples.Count < 2)
                return System.Array.Empty<Vector3>();
            var result = new Vector3[samples.Count * 2];
            result[0] = samples[0];
            for (int i = 0; i < samples.Count - 1; i++)
            {
                result[i * 2 + 1] = Vector3.Lerp(samples[i], samples[i + 1], .23f);
                result[i * 2 + 2] = Vector3.Lerp(samples[i], samples[i + 1], .77f);
            }
            result[^1] = samples[samples.Count - 1];
            return result;
        }

        private void OnEnable() => Rebuild();

        private void OnDisable()
        {
            if (!mesh)
                return;
            GetComponent<MeshFilter>().sharedMesh = null;
            if (Application.IsPlaying(gameObject))
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
            mesh = null;
        }

        private void Rebuild()
        {
            if (points.Length < 2)
                return;
            var curve = Smooth(points);
            var vertices = new Vector3[curve.Length * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(curve.Length - 1) * 6];
            float distance = 0;
            for (int i = 0; i < curve.Length; i++)
            {
                int previous = Mathf.Max(0, i - 1);
                int next = Mathf.Min(curve.Length - 1, i + 1);
                var heading = curve[next] - curve[previous];
                heading.y = 0;
                var side = Vector3.Cross(Vector3.up, heading.normalized) * (Width * .5f);
                int vertex = i * 2;
                vertices[vertex] = curve[i] - side;
                vertices[vertex + 1] = curve[i] + side;
                distance += Vector3.Distance(curve[previous], curve[i]);
                uv[vertex] = new Vector2(0, distance * .3f);
                uv[vertex + 1] = new Vector2(1, distance * .3f);
                if (i == curve.Length - 1)
                    continue;
                int triangle = i * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 2;
                triangles[triangle + 2] = vertex + 1;
                triangles[triangle + 3] = vertex + 1;
                triangles[triangle + 4] = vertex + 2;
                triangles[triangle + 5] = vertex + 3;
            }
            if (!mesh)
                mesh = new Mesh { name = "Hand-drawn road surface", hideFlags = HideFlags.HideAndDontSave };
            mesh.Clear();
            mesh.indexFormat = vertices.Length > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}
