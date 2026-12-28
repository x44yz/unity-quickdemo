using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace QuickDemo.Game
{
    /// <summary>A depth-tested outline shell; the item's original materials stay intact.</summary>
    [DisallowMultipleComponent]
    public class ItemOutline : MonoBehaviour
    {
        public Material OutlineMaterial;

        readonly List<GameObject> m_Shells = new List<GameObject>();
        readonly List<Mesh> m_OwnedMeshes = new List<Mesh>();
        Material m_MaskMaterial;

        public bool IsHighlighted { get; private set; }

        public void SetHighlighted(bool highlighted)
        {
            highlighted &= isActiveAndEnabled;
            if (highlighted && m_Shells.Count == 0)
                CreateShells();

            IsHighlighted = highlighted && m_Shells.Count > 0;
            foreach (var shell in m_Shells)
                if (shell != null)
                    shell.SetActive(IsHighlighted);
        }

        void CreateShells()
        {
            if (OutlineMaterial == null)
            {
                Debug.LogWarning("Assign an outline material to the pickup item.", this);
                return;
            }

            m_MaskMaterial = new Material(OutlineMaterial)
            {
                name = "Pickup Outline Mask",
                hideFlags = HideFlags.DontSave,
                renderQueue = OutlineMaterial.renderQueue - 1
            };
            m_MaskMaterial.SetFloat("_OutlineWidth", 0);
            m_MaskMaterial.SetInt("_StencilComp", (int)CompareFunction.Always);
            m_MaskMaterial.SetInt("_StencilPass", (int)StencilOp.Replace);
            m_MaskMaterial.SetInt("_ColorMask", 0);
            m_MaskMaterial.SetInt("_ZWrite", 0);

            // Snapshot before adding children, so outline meshes are never outlined again.
            var filters = GetComponentsInChildren<MeshFilter>(false);
            foreach (var filter in filters)
            {
                var sourceRenderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || sourceRenderer == null || !sourceRenderer.enabled)
                    continue;

                var mesh = filter.sharedMesh;
                if (mesh.isReadable)
                {
                    mesh = Instantiate(mesh);
                    mesh.name += " (Pickup Outline)";
                    mesh.hideFlags = HideFlags.DontSave;
                    // Joining normals at coincident vertices avoids gaps on hard-edged meshes such as cubes.
                    var vertices = mesh.vertices;
                    var normals = mesh.normals;
                    var sums = new Dictionary<Vector3, Vector3>();
                    if (normals.Length == vertices.Length)
                    {
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            sums.TryGetValue(vertices[i], out var normal);
                            sums[vertices[i]] = normal + normals[i];
                        }
                        for (int i = 0; i < vertices.Length; i++)
                            normals[i] = sums[vertices[i]].normalized;
                        mesh.normals = normals;
                    }
                    m_OwnedMeshes.Add(mesh);
                }

                // A separate depth-tested mask lets the expanded front faces draw a continuous
                // silhouette without painting over the original item or showing through walls.
                CreateShell(filter, mesh, m_MaskMaterial, "Pickup Outline Mask");
                CreateShell(filter, mesh, OutlineMaterial, "Pickup Outline");
            }
        }

        void CreateShell(MeshFilter source, Mesh mesh, Material material, string name)
        {
            var shell = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shell.hideFlags = HideFlags.DontSave;
            shell.layer = source.gameObject.layer;
            shell.transform.SetParent(source.transform, false);
            shell.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shell.GetComponent<MeshRenderer>();
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            m_Shells.Add(shell);
        }

        void OnDisable() => SetHighlighted(false);

        void OnDestroy()
        {
            foreach (var shell in m_Shells)
                if (shell != null) Destroy(shell);
            foreach (var mesh in m_OwnedMeshes)
                if (mesh != null) Destroy(mesh);
            if (m_MaskMaterial != null) Destroy(m_MaskMaterial);
        }
    }
}
