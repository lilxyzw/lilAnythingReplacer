using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.lilxyzw.anythingreplacer.runtime
{
    internal class AnythingReplacer : MonoBehaviour
    #if LIL_VRCSDK
    , VRC.SDKBase.IEditorOnly
    #endif
    {
        public Transform rootObject;
        public ReplaceReference[] references = new ReplaceReference[] { };
        public EditMode editMode = EditMode.ObjectEdit;
    }

    [Serializable]
    internal class ReplaceReference
    {
        public Object from;
        public Object to;
        public LabelPerLang[] labels;
    }

    [Serializable]
    internal class LabelPerLang
    {
        public string langcode;
        public string label;
    }

    internal enum EditMode
    {
        User = 0,
        ObjectEdit = 1,
        LabelEdit = 2
    }
}
