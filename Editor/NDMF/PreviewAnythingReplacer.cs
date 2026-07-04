#if LIL_NDMF
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using jp.lilxyzw.anythingreplacer.runtime;
using nadena.dev.ndmf;
using nadena.dev.ndmf.preview;
using UnityEditor;
using UnityEngine;

namespace jp.lilxyzw.anythingreplacer
{
    internal class PreviewAnythingReplacer : IRenderFilter
    {
        public ImmutableList<RenderGroup> GetTargetGroups(ComputeContext context)
        {
            if (context.GetComponentsByType<AnythingReplacer>().Count == 0) return ImmutableList<RenderGroup>.Empty;
            return context.GetComponentsByType<Renderer>().Where(r => r is MeshRenderer or SkinnedMeshRenderer).Select(r => RenderGroup.For(r)).ToImmutableList();
        }

        public Task<IRenderFilterNode> Instantiate(RenderGroup group, IEnumerable<(Renderer, Renderer)> proxyPairs, ComputeContext context)
        {
            var original = proxyPairs.First().Item1;
            var proxy = proxyPairs.First().Item2;
            var replacers = context.GetComponentsByType<AnythingReplacer>();

            foreach (var r in replacers) context.Observe(r);
            var references = AnythingReplacerPlugin.GetReferences(replacers).Where(kv => AnythingReplacerPlugin.IsParent(kv.root, original.transform)).SelectMany(r => r.dic).ToDictionary(kv => kv.Key, kv => kv.Value);

            var materials = proxy.sharedMaterials.Select(m => GetReplacedMaterial(m, references, context)).ToArray();
            var mesh = default(Mesh);
            switch (proxy)
            {
                case SkinnedMeshRenderer smr:
                    if (smr.sharedMesh)
                    {
                        context.Observe(smr.sharedMesh);
                        mesh = AnythingReplacerPlugin.TryReplace(references, smr.sharedMesh) as Mesh;
                    }
                    break;
                case MeshRenderer mr:
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh)
                    {
                        context.Observe(mf.sharedMesh);
                        mesh = AnythingReplacerPlugin.TryReplace(references, mf.sharedMesh) as Mesh;
                    }
                    break;
            }

            return Task.FromResult<IRenderFilterNode>(new ReplaceNode(mesh, materials));
        }

        Material GetReplacedMaterial(Material material, Dictionary<Object, Object> references, ComputeContext context)
        {
            if (!material) return material;
            context.Observe(material);
            material = Object.Instantiate(AnythingReplacerPlugin.TryReplace(references, material)) as Material;
            using var so = new SerializedObject(material);
            using var iter = so.FindProperty("m_SavedProperties.m_TexEnvs");
            using var end = iter.GetEndProperty();
            while (iter.NextVisible(true) && !SerializedProperty.EqualContents(iter, end))
            {
                if (iter.propertyType == SerializedPropertyType.ObjectReference && iter.objectReferenceValue)
                {
                    context.Observe(iter.objectReferenceValue);
                    iter.objectReferenceValue = AnythingReplacerPlugin.TryReplace(references, iter.objectReferenceValue);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return material;
        }

        internal class ReplaceNode : IRenderFilterNode
        {
            private readonly Mesh mesh;
            private readonly Material[] materials;

            public RenderAspects WhatChanged => RenderAspects.Mesh | RenderAspects.Material | RenderAspects.Texture;

            public ReplaceNode(Mesh mesh, Material[] materials)
            {
                this.mesh = mesh;
                this.materials = materials;
            }

            public void OnFrame(Renderer original, Renderer proxy)
            {
                switch (proxy)
                {
                    case SkinnedMeshRenderer smr:
                        if (smr.sharedMesh)
                        {
                            if (mesh && smr.sharedMesh != mesh) ObjectRegistry.RegisterReplacedObject(smr.sharedMesh, mesh);
                            smr.sharedMesh = mesh;
                        }
                        break;
                    case MeshRenderer mr:
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf && mf.sharedMesh)
                        {
                            if (mesh && mf.sharedMesh != mesh) ObjectRegistry.RegisterReplacedObject(mf.sharedMesh, mesh);
                            mf.sharedMesh = mesh;
                        }
                        break;
                }
                var sharedMaterials = proxy.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] && sharedMaterials[i] != materials[i]) ObjectRegistry.RegisterReplacedObject(sharedMaterials[i], materials[i]);
                proxy.sharedMaterials = materials;
            }
        }
    }
}
#endif
