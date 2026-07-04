#if LIL_NDMF
using System.Collections.Generic;
using System.Linq;
using jp.lilxyzw.anythingreplacer;
using jp.lilxyzw.anythingreplacer.runtime;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;

[assembly: ExportsPlugin(typeof(AnythingReplacerPlugin))]

namespace jp.lilxyzw.anythingreplacer
{
    [RunsOnAllPlatforms]
    internal class AnythingReplacerPlugin : Plugin<AnythingReplacerPlugin>
    {
        public override string QualifiedName => "jp.lilxyzw.anythingreplacer";
        public override string DisplayName => "lilAnythingReplacer";

        protected override void Configure()
        {
            var Transforming = InPhase(BuildPhase.Transforming).BeforePlugin("nadena.dev.modular-avatar").BeforePlugin("net.rs64.tex-trans-tool");
            Transforming.Run("ModifyPreProcess", ctx =>
            {
                var replacers = ctx.AvatarRootObject.GetComponentsInChildren<AnythingReplacer>(true);
                if (replacers.Length == 0) return;
                var references = GetReferences(replacers);

                var replaceMap = new Dictionary<Object, Object>();
                Replace(ctx, references, replaceMap, ctx.AvatarRootObject.GetComponentsInChildren<Component>(true).Where(c => c is not AnythingReplacer));

                foreach (var r in replacers) Object.DestroyImmediate(r);
            }).PreviewingWith(new PreviewAnythingReplacer());
        }

        internal static (Transform root, Dictionary<Object, Object> dic)[] GetReferences(IEnumerable<AnythingReplacer> replacers)
        {
            return replacers.Where(r => r.references != null).Select(r => (r.rootObject ? r.rootObject : r.transform, r.references.Where(r => r.from).Distinct(r => r.from).ToDictionary(r => r.from, r => r.to))).ToArray();
        }

        internal static bool IsParent(Transform root, Transform transform)
        {
            if (root == transform) return true;
            if (!transform.parent) return false;
            return IsParent(root, transform.parent);
        }

        internal static Object TryReplace((Transform root, Dictionary<Object, Object> dic)[] references, Object obj, Transform transform)
        {
            foreach (var (root, dic) in references)
                if (IsParent(root, transform) && dic.TryGetValue(obj, out var to)) return to;
            return obj;
        }

        internal static Object TryReplace(Dictionary<Object, Object> dic, Object obj)
        {
            if (dic.TryGetValue(obj, out var to)) return to;
            return obj;
        }

        private void Replace(BuildContext ctx, (Transform root, Dictionary<Object, Object> dic)[] references, Dictionary<Object, Object> replaceMap, IEnumerable<Component> components)
        {
            foreach (var c in components) Replace(ctx, references, replaceMap, c, c.transform);
        }

        private Object Replace(BuildContext ctx, (Transform root, Dictionary<Object, Object> dic)[] references, Dictionary<Object, Object> replaceMap, Object obj, Transform transform)
        {
            if (obj is Component c) transform = c.transform;
            obj = TryReplace(references, obj, transform);
            if (replaceMap.TryGetValue(obj, out var to)) return to;

            if (obj is GameObject ||
                // Skip - Component
                obj is Transform ||
                // Skip - Asset
                obj is Mesh ||
                obj is Texture ||
                obj is Shader ||
                obj is TextAsset ||
                obj.GetType() == typeof(Object)
            ) return obj;

            var clone = obj;

            if (obj is not Component && !ctx.IsTemporaryAsset(obj) && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(obj)))
            {
                clone = Object.Instantiate(obj);
                ObjectRegistry.RegisterReplacedObject(obj, clone);
                AssetDatabase.AddObjectToAsset(clone, ctx.AssetContainer);
            }

            obj = replaceMap[obj] = clone;

            using var so = new SerializedObject(obj);
            using var iter = so.GetIterator();
            var enterChildren = true;
            while (iter.Next(enterChildren))
            {
                enterChildren = iter.propertyType != SerializedPropertyType.String;
                if (iter.propertyType == SerializedPropertyType.ObjectReference && iter.objectReferenceValue && iter.name != "m_CorrespondingSourceObject")
                {
                    var replaced = Replace(ctx, references, replaceMap, iter.objectReferenceValue, transform);
                    if (iter.objectReferenceValue != replaced) iter.objectReferenceValue = replaced;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return obj;
        }
    }
}
#endif
