using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace jp.lilxyzw.anythingreplacer
{
    internal static class ObjectExtension
    {
        public static void GetObjects<T>(Object[] objs, HashSet<Object> scanned, HashSet<T> values)
        {
            foreach (var obj in objs) GetObjects(obj, scanned, values);
        }

        public static void GetObjects<T>(Object obj, HashSet<Object> scanned, HashSet<T> values)
        {
            if (!obj || !scanned.Add(obj)) return;
            if (obj is T t) values.Add(t);

            if (obj is GameObject ||
                // Skip - Component
                obj is Transform ||
                // Skip - Asset
                obj is Mesh ||
                obj is Texture ||
                obj is Shader ||
                obj is TextAsset ||
                obj.GetType() == typeof(Object)
            ) return;

            using var so = new SerializedObject(obj);
            using var iter = so.GetIterator();
            var enterChildren = true;
            while (iter.Next(enterChildren))
            {
                enterChildren = iter.propertyType != SerializedPropertyType.String;
                if (iter.propertyType == SerializedPropertyType.ObjectReference && iter.objectReferenceValue && iter.name != "m_CorrespondingSourceObject")
                {
                    GetObjects(iter.objectReferenceValue, scanned, values);
                }
            }
        }
    }
}
