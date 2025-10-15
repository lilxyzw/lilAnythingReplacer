using jp.lilxyzw.anythingreplacer.runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace jp.lilxyzw.anythingreplacer
{
    [CustomPropertyDrawer(typeof(ReplaceReference))]
    internal class ReplaceReferenceDrawer : PropertyDrawer
    {
        private Object[] targets;
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            targets = property.serializedObject.targetObjects;
            var path = property.propertyPath;
            var root = new VisualElement();
            root.style.alignItems = Align.Center;
            root.style.flexDirection = FlexDirection.Row;

            var to = new ObjectField { bindingPath = path + ".to", allowSceneObjects = false };
            to.style.width = 0;
            to.style.flexGrow = 1;

            var obj = property.GetObject("from");
            if (obj) to.objectType = obj.GetType();

            var editMode = AnythingReplacerEditorExtension.GetElements(property, path, targets, root, to, out var reset);

            to.label = GetLabelText(editMode, LabelText(property), property.GetObject("from"));

            reset ??= new Button(() => to.value = property.GetObject("from")) { text = "x" };
            reset.style.width = 20;

            to.Add(reset);

            root.Add(to);
            //root.Add(reset);
            //new Foldout()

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
                to.label = GetLabelText((EditMode)so.GetInt("editMode"), LabelText(property), so.GetObject(to.bindingPath[..^3]+".from"));
            }

            L10n.langchanged += LangChanged;
            return root;
        }

        public static string GetLabelText(EditMode editMode, string labelText, Object obj)
        {
            if (editMode != EditMode.User) return "";
            if (!string.IsNullOrEmpty(labelText)) return labelText;
            if (obj) return obj.name;
            return "(none)";
        }

        private static string LabelText(SerializedProperty property)
        {
            var labels = property.FindPropertyRelative("labels");
            string label = "";

            // 一致する言語コードのラベルを返す
            for (int i = 0; i < labels.arraySize; i++)
            {
                using var element = labels.GetArrayElementAtIndex(i);
                var code = element.GetString("langcode");
                if (code == Settings.Language) return element.GetString("label");
                if (code == "en-US") label = element.GetString("label");
            }

            // 英語名が定義済みならそれを使用
            if (string.IsNullOrEmpty(label)) return label;

            return label;
        }
    }
}
