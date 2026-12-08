#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Gaskellgames.EditorOnly
{
    /// <remarks>
    /// Code created by Gaskellgames: https://gaskellgames.com
    /// </remarks>

    [CustomPropertyDrawer(typeof(InLineEditorAttribute), true)]
    public class InLineEditorDrawer : GgPropertyDrawer
    {
        #region Variables
        
        private Editor inLineEditor;
        
        #endregion
        
        //----------------------------------------------------------------------------------------------------
        
        #region GgPropertyHeight
        
        protected override float GgPropertyHeight(SerializedProperty property, float propertyHeight, float approxFieldWidth)
        {
            if (property.propertyType == SerializedPropertyType.Generic && !property.isArray)
            {
                inLineEditor = null;
                return GetInLinePropertyHeight(property);
            }
            if (property.propertyType == SerializedPropertyType.ObjectReference &&
                (fieldInfo.FieldType == typeof(Component) || fieldInfo.FieldType == typeof(ScriptableObject)))
            {
                inLineEditor = Editor.CreateEditor(property.objectReferenceValue);
                return propertyHeight - (singleLineHeight + standardSpacing);
            }
            
            inLineEditor = null;
            return propertyHeight;
        }
        
        #endregion
        
        //----------------------------------------------------------------------------------------------------
        
        #region OnGgGUI
        
        protected override void OnGgGUI(Rect position, SerializedProperty property, GUIContent label, GgGUIDefaults defaultCache)
        {
            if (property.propertyType == SerializedPropertyType.Generic && !property.isArray)
            {
                DrawInLineEditor(position, property);
            }
            else if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (!TryDrawObjectInLineEditor(property, label))
                {
                    GgGUI.CustomPropertyField(position, property, label);
                }
            }
            else
            {
                GgGUI.CustomPropertyField(position, property, label);
            }
        }
        
        #endregion
        
        //----------------------------------------------------------------------------------------------------
        
        #region Private Methods
        
        private bool TryDrawObjectInLineEditor(SerializedProperty property, GUIContent label)
        {
            if (fieldInfo.FieldType == typeof(Component))
            {
                property.isExpanded = EditorExtensions.BeginFoldoutObjectGroupNestable<Component>(property, label, property.isExpanded, EditorStyles.helpBox);
                if (property.isExpanded)
                {
                    DrawObjectInLineEditor(property);
                }
                EditorExtensions.EndFoldoutGroupNestable();
                return true;
            }
            
            if (fieldInfo.FieldType == typeof(ScriptableObject))
            {
                property.isExpanded = EditorExtensions.BeginFoldoutObjectGroupNestable<ScriptableObject>(property, label, property.isExpanded, EditorStyles.helpBox);
                if (property.isExpanded)
                {
                    DrawObjectInLineEditor(property);
                }
                EditorExtensions.EndFoldoutGroupNestable();
                return true;
            }
            
            return false;
        }
        
        private void DrawObjectInLineEditor(SerializedProperty property)
        {
            if (property.objectReferenceValue)
            {
                if (inLineEditor)
                {
                    EditorExtensions.DrawInspectorLine(InspectorExtensions.backgroundShadowColor, -2);
                    if (inLineEditor.target)
                    {
                        inLineEditor.OnInspectorGUI(true);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("Error: InLineEditor asset cannot be created.", MessageType.Error);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Warning: Reference object asset is null.", MessageType.Warning);
            }
        }
        
        private void DrawInLineEditor(Rect position, SerializedProperty property)
        {
            bool enterChildren = true;
            while (property.NextVisible(enterChildren) && !SerializedProperty.EqualContents(property, property.GetEndProperty()))
            {
                string fullName = property.displayName;
                enterChildren = false; // only enter children for the first-level properties
                position.height = EditorGUI.GetPropertyHeight(property, true);
                EditorGUI.PropertyField(position, property, new GUIContent(fullName), true);
                position.y += position.height + standardSpacing;
            }
        }
        
        private float GetInLinePropertyHeight(SerializedProperty property)
        {
            float totalHeight = 0f;
            bool enterChildren = true;
            SerializedProperty iterator = property.Copy();
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, iterator.GetEndProperty()))
            {
                enterChildren = false; // only enter children for the first-level properties
                totalHeight += EditorGUI.GetPropertyHeight(iterator, true) + standardSpacing;
            }
            return totalHeight;
        }
        
        #endregion
        
    } // class end
}

#endif