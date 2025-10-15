using UnityEditor;
using UnityEngine;

namespace jp.lilxyzw.anythingreplacer
{
    internal static class SerializedObjectExtension
    {
        public static Object GetObject(this SerializedObject serializedObject, string path)
        {
            using var prop = serializedObject.FindProperty(path);
            return prop.objectReferenceValue;
        }

        public static Object GetObject(this SerializedProperty serializedProperty, string path)
        {
            using var prop = serializedProperty.FindPropertyRelative(path);
            return prop.objectReferenceValue;
        }

        public static int GetInt(this SerializedObject serializedObject, string path)
        {
            using var prop = serializedObject.FindProperty(path);
            return prop.intValue;
        }

        public static int GetInt(this SerializedProperty serializedProperty, string path)
        {
            using var prop = serializedProperty.FindPropertyRelative(path);
            return prop.intValue;
        }

        public static string GetString(this SerializedObject serializedObject, string path)
        {
            using var prop = serializedObject.FindProperty(path);
            return prop.stringValue;
        }

        public static string GetString(this SerializedProperty serializedProperty, string path)
        {
            using var prop = serializedProperty.FindPropertyRelative(path);
            return prop.stringValue;
        }
    }
}
