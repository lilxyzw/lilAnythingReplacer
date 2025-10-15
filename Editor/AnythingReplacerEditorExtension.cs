using System.Collections.Generic;
using System.Linq;
using jp.lilxyzw.anythingreplacer.runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace jp.lilxyzw.anythingreplacer
{
    internal partial class AnythingReplacerEditorExtension
    {
        public static void Initialize(AnythingReplacerEditor editor)
        {
            // ルート
            editor.rootObject = new ObjectField { bindingPath = "rootObject", label = AnythingReplacerEditor.TEXT_ROOTOBJECT, tooltip = AnythingReplacerEditor.TEXT_ROOTOBJECT_TOOLTIP, objectType = typeof(Transform) };

            // 一括設定ボタン
            editor.buttons = new Foldout { text = AnythingReplacerEditor.TEXT_SETALL, value = false };
            editor.buttons.Add(new Button(() => SettAll<Material>(editor)) { text = "Materials" });
            editor.buttons.Add(new Button(() => SettAll<Texture>(editor)) { text = "All Textures" });
            editor.buttons.Add(new Button(() => SettAllMainTextures(editor)) { text = "Main Textures" });
            editor.buttons.Add(new Button(() => SettAll<AnimationClip>(editor)) { text = "Animations" });

            // 編集モード
            editor.editMode = new EnumField(AnythingReplacerEditor.TEXT_EDITMODE) { bindingPath = "editMode" };
            editor.editMode.RegisterValueChangedCallback((e) =>
            {
                if (e.newValue == null) return;
                AnythingReplacerEditor.modeChanged?.Invoke((EditMode)e.newValue, editor.root);
                editor.rootObject.style.display = (EditMode)e.newValue == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
                editor.buttons.style.display = (EditMode)e.newValue == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
            });
            editor.rootObject.style.display = (EditMode)editor.serializedObject.GetInt("editMode") == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
            editor.buttons.style.display = (EditMode)editor.serializedObject.GetInt("editMode") == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void SettAll<T>(AnythingReplacerEditor editor) where T : Object
        {
            foreach (var target in editor.serializedObject.targetObjects)
            {
                if (target is not AnythingReplacer c) return;
                var rootObject = c.rootObject ? c.rootObject : c.transform;
                var valuesSet = new HashSet<T>();
                ObjectExtension.GetObjects(rootObject.GetComponentsInChildren<Component>(), new(), valuesSet);
                var values = valuesSet.ToList();
                using var references = editor.serializedObject.FindProperty("references");
                var size = references.arraySize;
                for (int i = 0; i < size; i++)
                {
                    using var element = references.GetArrayElementAtIndex(i);
                    var obj = element.GetObject("from");
                    if (obj is T t) values.Remove(t);
                }
                references.arraySize += values.Count;
                var size2 = references.arraySize;
                for (int i = size; i < size2; i++)
                {
                    var value = values[i - size];
                    using var element = references.GetArrayElementAtIndex(i);
                    using var from = element.FindPropertyRelative("from");
                    from.objectReferenceValue = value;
                    using var to = element.FindPropertyRelative("to");
                    to.objectReferenceValue = value;
                }
            }
            editor.serializedObject.ApplyModifiedProperties();
        }

        private static void SettAllMainTextures(AnythingReplacerEditor editor)
        {
            foreach (var target in editor.serializedObject.targetObjects)
            {
                if (target is not AnythingReplacer c) return;
                var rootObject = c.rootObject ? c.rootObject : c.transform;
                var valuesSet = new HashSet<Material>();
                ObjectExtension.GetObjects(rootObject.GetComponentsInChildren<Component>(), new(), valuesSet);
                var values = valuesSet.Select(m => m.mainTexture).ToList();
                using var references = editor.serializedObject.FindProperty("references");
                var size = references.arraySize;
                for (int i = 0; i < size; i++)
                {
                    using var element = references.GetArrayElementAtIndex(i);
                    var obj = element.GetObject("from");
                    if (obj is Texture t) values.Remove(t);
                }
                references.arraySize += values.Count;
                var size2 = references.arraySize;
                for (int i = size; i < size2; i++)
                {
                    var value = values[i - size];
                    using var element = references.GetArrayElementAtIndex(i);
                    using var from = element.FindPropertyRelative("from");
                    from.objectReferenceValue = value;
                    using var to = element.FindPropertyRelative("to");
                    to.objectReferenceValue = value;
                }
            }
            editor.serializedObject.ApplyModifiedProperties();
        }

        public static EditMode GetElements(SerializedProperty property, string path, Object[] targets, VisualElement root, ObjectField to, out Button reset)
        {
            var from = new ObjectField { bindingPath = path + ".from", allowSceneObjects = false };
            from.style.width = 0;
            from.style.flexGrow = 1;

            var obj = property.GetObject("from");
            if (obj) to.objectType = obj.GetType();

            var label = Label(property.FindPropertyRelative("labels"), obj, out var labelText);
            label.style.width = 0;
            label.style.flexGrow = 0.5f;

            var arrow = new Label(" → ");

            reset = new Button(() => to.value = from.value) { text = "x" };

            var editMode = (EditMode)property.serializedObject.GetInt("editMode");
            UpdateDisplay(editMode, from, label, arrow, to);

            void ModeChanged(EditMode editMode, VisualElement root2)
            {
                if (targets == null || targets.Length == 0 || !targets[0])
                {
                    AnythingReplacerEditor.modeChanged -= ModeChanged;
                    return;
                }
                if (!IsParent(root, root2)) return;
                to.label = ReplaceReferenceDrawer.GetLabelText(editMode, label.value, from.value);
                UpdateDisplay(editMode, from, label, arrow, to);
            }

            void LangChanged()
            {
                if (targets == null || targets.Length == 0 || !targets[0])
                {
                    L10n.langchanged -= LangChanged;
                    return;
                }
                using var so = new SerializedObject(targets);
                using var property = so.FindProperty(to.bindingPath[..^3]);
                if (property == null)
                {
                    L10n.langchanged -= LangChanged;
                    return;
                }

                var label2 = Label(property.FindPropertyRelative("labels"), from.value, out var labelText);
                label.bindingPath = label2.bindingPath;
                label.SetValueWithoutNotify(labelText);
            }

            bool isFirst = true;
            from.RegisterValueChangedCallback((e) =>
            {
                if (isFirst)
                {
                    isFirst = false;
                    return;
                }
                if (!e.newValue)
                {
                    to.objectType = typeof(Object);
                    return;
                }
                to.objectType = e.newValue.GetType();
                if (e.newValue == e.previousValue) return;
                to.value = e.newValue;
            });

            AnythingReplacerEditor.modeChanged += ModeChanged;
            L10n.langchanged += LangChanged;
            root.Add(from);
            root.Add(label);
            root.Add(arrow);

            return editMode;
        }

        private static bool IsParent(VisualElement child, VisualElement root)
        {
            if (child == root) return true;
            if (child.parent == null) return false;
            return IsParent(child.parent, root);
        }

        public static void UpdateDisplay(EditMode editMode, ObjectField from, TextField label, Label arrow, ObjectField to)
        {
            from.style.display = editMode == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
            label.style.display = editMode == EditMode.LabelEdit ? DisplayStyle.Flex : DisplayStyle.None;
            arrow.style.display = editMode == EditMode.ObjectEdit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static TextField Label(SerializedProperty property, Object obj, out string label)
        {
            // 一致する言語コードのラベルを返す
            for (int i = 0; i < property.arraySize; i++)
            {
                using var element = property.GetArrayElementAtIndex(i);
                if (element.GetString("langcode") != Settings.Language) continue;
                label = element.GetString("label");
                var text = new TextField { bindingPath = element.propertyPath + ".label" };
                return text;
            }

            // 一致する言語コードがない場合は新規作成
            {
                label = "";

                // 初期値はオブジェクト名
                if (obj) label = obj.name;

                // 英語名が定義済みならそれを使用
                for (int i = 0; i < property.arraySize; i++)
                {
                    using var a = property.GetArrayElementAtIndex(i);
                    if (a.GetString("langcode") != "en-US") continue;
                    label = a.GetString("label");
                    break;
                }

                property.arraySize++;
                using var element = property.GetArrayElementAtIndex(property.arraySize - 1);
                element.FindPropertyRelative("langcode").stringValue = Settings.Language;
                element.FindPropertyRelative("label").stringValue = "";
                property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                var text = new TextField { bindingPath = element.propertyPath + ".label" };
                return text;
            }
        }
    }
}
