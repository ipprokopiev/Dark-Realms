using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkRealms
{
    internal sealed class EnemyFocus
    {
        private readonly Material outlineMaterial, ringMaterial;
        private readonly LineRenderer ring;
        private readonly List<GameObject> outlines = new();
        private RavenwatchEnemy hovered;

        internal EnemyFocus(Transform parent, Shader shader)
        {
            outlineMaterial = new Material(shader);
            ringMaterial = new Material(shader);
            ringMaterial.SetFloat("_Width", 0);
            ringMaterial.SetFloat("_Cull", 0);
            ringMaterial.SetColor("_Color", new Color(1f, .29f, .12f, .95f));
            ring = new GameObject("Attack target marker").AddComponent<LineRenderer>();
            ring.transform.SetParent(parent, false);
            ring.useWorldSpace = false;
            ring.alignment = LineAlignment.TransformZ;
            ring.loop = true;
            ring.positionCount = 40;
            ring.widthMultiplier = .068f;
            ring.sharedMaterial = ringMaterial;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.enabled = false;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0));
            }
        }

        internal void Refresh(RavenwatchEnemy underCursor, RavenwatchEnemy selected)
        {
            if (!ReferenceEquals(underCursor, hovered))
            {
                ClearOutline();
                hovered = underCursor;
                if (underCursor)
                {
                    foreach (var source in underCursor.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (!source.enabled || source.forceRenderingOff ||
                            !source.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh)
                            continue;
                        var proxy = new GameObject("Outline surface");
                        proxy.transform.SetParent(source.transform, false);
                        proxy.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                        var renderer = proxy.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = outlineMaterial;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.receiveShadows = false;
                        outlines.Add(proxy);
                    }
                }
            }

            ring.enabled = selected;
            if (selected)
            {
                float radius = selected.TryGetComponent<CapsuleCollider>(out var capsule) ? capsule.radius + .21f : .76f;
                ring.transform.SetPositionAndRotation(selected.transform.position + Vector3.up * .095f,
                    Quaternion.Euler(90, 0, 0));
                ring.transform.localScale = Vector3.one * radius;
            }
        }

        private void ClearOutline()
        {
            foreach (var outline in outlines)
            {
                if (!outline)
                    continue;
                outline.SetActive(false);
                Object.Destroy(outline);
            }
            outlines.Clear();
        }

        internal void Dispose()
        {
            ClearOutline();
            Object.Destroy(ring.gameObject);
            Object.Destroy(outlineMaterial);
            Object.Destroy(ringMaterial);
        }
    }
}
