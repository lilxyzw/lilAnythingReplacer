using System;
using System.Reflection;
using jp.lilxyzw.anythingreplacer.runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace jp.lilxyzw.anythingreplacer
{
    [CustomEditor(typeof(AnythingReplacer), true)]
    [CanEditMultipleObjects]
    internal class AnythingReplacerEditor : Editor
    {
        public delegate void CallbackFunction(EditMode editMode, VisualElement root);
        public static CallbackFunction modeChanged;

        public VisualElement root;
        public HelpBox ndmfNotExist;
        public ObjectField rootObject;
        public Foldout buttons;
        public EnumField editMode;

        public static string TEXT_NDMF_NOT_EXIST => L10n.L("Please add NDMF (Non-Destructive Modular Framework) 1.5.0 or later to your project. NDMF is automatically added when you add a Modular Avatar to your project.");
        public static string TEXT_ROOTOBJECT => L10n.L("Root Object");
        public static string TEXT_ROOTOBJECT_TOOLTIP => L10n.L("Specify the object to be processed. For example, if you want to process the entire avatar, specify the root object of the avatar, and if you want to process only the clothes, specify the clothes object. If not specified, the object to which this component is added will be processed.");
        public static string TEXT_EDITMODE => L10n.L("Edit Mode");
        public static string TEXT_SETALL => L10n.L("Set All");

        public override VisualElement CreateInspectorGUI()
        {
            AnythingReplacerEditorExtension.Initialize(this);
            root = new VisualElement();
            root.FixFont();
            root.Bind(serializedObject);

            // 言語選択
            root.Add(L10n.SelectionGUI());

#if !LIL_NDMF
            // NDMFが存在しない場合のエラー
            ndmfNotExist = new HelpBox(TEXT_NDMF_NOT_EXIST, HelpBoxMessageType.Error);
            root.Add(ndmfNotExist);
#endif

            // ルート
            if (rootObject != null) root.Add(rootObject);

            // 一括設定ボタン
            if (buttons != null) root.Add(buttons);

            // リスト
            bool extensionExists = true;
            if (extensionExists)
            {
                root.Add(new ListView
                {
                    bindingPath = "references",
                    selectionType = SelectionType.Multiple,
                    showAddRemoveFooter = true,
                    showAlternatingRowBackgrounds = AlternatingRowBackground.None,
                    showBorder = true,
                    showBoundCollectionSize = false,
                    showFoldoutHeader = false,
                    reorderable = true,
                    reorderMode = ListViewReorderMode.Animated,
                    virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight
                });
            }
            else
            {
                using var references = serializedObject.FindProperty("references");
                var size = references.arraySize;
                for (int i = 0; i < size; i++)
                {
                    root.Add(new PropertyField { bindingPath = references.GetArrayElementAtIndex(i).propertyPath });
                }
            }

            // 編集モード
            if (editMode != null) root.Add(editMode);

            // 言語が変更されたらラベルを更新
            L10n.langchanged += UpdateVisualElements;
            return root;
        }

        private void UpdateVisualElements()
        {
            if (serializedObject == null || !serializedObject.targetObject)
            {
                Debug.Log(this);
                L10n.langchanged -= UpdateVisualElements;
                return;
            }
#if !LIL_NDMF
            ndmfNotExist.text = TEXT_NDMF_NOT_EXIST;
#endif
            if (rootObject != null) rootObject.label = TEXT_ROOTOBJECT;
            if (rootObject != null) rootObject.tooltip = TEXT_ROOTOBJECT_TOOLTIP;
            if (buttons != null) buttons.text = TEXT_SETALL;
            if (editMode != null) editMode.label = TEXT_EDITMODE;
            root.Bind(serializedObject);
        }

        private void OnDisable()
        {
            L10n.langchanged -= UpdateVisualElements;
        }
    }
}
