using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace ProjectCore.com.daniel.serialize.dictionary.Editor
{
    [CustomPropertyDrawer(typeof(SerializableDictionaryBase), true)]
    public class SerializableDictionaryDrawer : PropertyDrawer
    {
        private ReorderableList _reorderableList;
        private SerializedProperty _keysProperty;
        private SerializedProperty _valuesProperty;
        private const float Padding = 4f;
        private const string Keys = "keys";
        private const string Values = "values";
        
        private void EnsureReorderableList(SerializedProperty property)
        {
            if (_reorderableList != null) return;

            _keysProperty = property.FindPropertyRelative(Keys);
            _valuesProperty = property.FindPropertyRelative(Values);

            _reorderableList = new ReorderableList(
                serializedObject: property.serializedObject,
                elements: _keysProperty,
                draggable: true,
                displayHeader: true,
                displayAddButton: true,
                displayRemoveButton: true
            )
            {
                drawHeaderCallback = rect =>
                {
                    float halfWidth = rect.width / 2f;
                    EditorGUI.LabelField(new Rect(rect.x, rect.y, halfWidth - 6f, rect.height), Keys);
                    EditorGUI.LabelField(new Rect(rect.x + halfWidth, rect.y, halfWidth - 6f, rect.height), Values);
                },

                onAddCallback = _ =>
                {
                    SerializedObject so = property.serializedObject;
                    so.Update();
                    
                    if (_valuesProperty.arraySize != _keysProperty.arraySize) _valuesProperty.arraySize = _keysProperty.arraySize;
                    int ki = _keysProperty.arraySize;
                    int vi = _valuesProperty.arraySize;

                    _keysProperty.InsertArrayElementAtIndex(ki);
                    _valuesProperty.InsertArrayElementAtIndex(vi);
                    
                    SerializedProperty k = _keysProperty.GetArrayElementAtIndex(ki);
                    if (k.propertyType == SerializedPropertyType.ObjectReference) k.objectReferenceValue = null;

                    SerializedProperty v = _valuesProperty.GetArrayElementAtIndex(vi);
                    if (v.propertyType == SerializedPropertyType.ObjectReference) v.objectReferenceValue = null;

                    so.ApplyModifiedProperties();

                    _reorderableList.index = _keysProperty.arraySize - 1;
                    GUI.changed = true; // 즉시 리프레시
                    
                    Debug.Log($"Add List Size {_keysProperty.arraySize}");
                    Debug.Log($"Reorder Prop Size {_reorderableList.serializedProperty.arraySize}"); // <- 이게 정답
                },
                onRemoveCallback = list =>
                {
                    int i = list.index;
                    if (i < 0 || i >= _keysProperty.arraySize) return;

                    SerializedObject so = property.serializedObject;
                    so.Update();
                    
                    _keysProperty.DeleteArrayElementAtIndex(i);
                    if (i < _keysProperty.arraySize &&
                        _keysProperty.GetArrayElementAtIndex(i).propertyType == SerializedPropertyType.ObjectReference &&
                        _keysProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    {
                        _keysProperty.DeleteArrayElementAtIndex(i);
                    }

                    _valuesProperty.DeleteArrayElementAtIndex(i);
                    if (i < _valuesProperty.arraySize &&
                        _valuesProperty.GetArrayElementAtIndex(i).propertyType == SerializedPropertyType.ObjectReference &&
                        _valuesProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    {
                        _valuesProperty.DeleteArrayElementAtIndex(i);
                    }

                    so.ApplyModifiedProperties();

                    _reorderableList.index = Mathf.Clamp(i - 1, 0, _keysProperty.arraySize - 1);
                    GUI.changed = true;
                },

                onReorderCallbackWithDetails = (list, oldIndex, newIndex) =>
                {
                    if (oldIndex == newIndex) return;
                    SerializedObject so = property.serializedObject;
                    so.Update();
                    _valuesProperty.MoveArrayElement(oldIndex, newIndex);
                    so.ApplyModifiedProperties();
                    GUI.changed = true;
                },

                drawElementCallback = (rect, index, _, _) =>
                {
                    Rect line = rect;
                    line.height = EditorGUIUtility.singleLineHeight;

                    float halfWidth = line.width / 2f;
                    Rect keyRect = new Rect(line.x, line.y + 1, halfWidth - Padding, line.height);
                    Rect valueRect = new Rect(line.x + halfWidth, line.y + 1, halfWidth - Padding, line.height);
                    if (_valuesProperty.arraySize != _keysProperty.arraySize) _valuesProperty.arraySize = _keysProperty.arraySize;
                    SerializedProperty keyProp = _keysProperty.GetArrayElementAtIndex(index);
                    SerializedProperty valueProp = _valuesProperty.GetArrayElementAtIndex(index);

                    EditorGUI.PropertyField(keyRect, keyProp, GUIContent.none, true);
                    EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none, true);
                }
            };
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            EnsureReorderableList(property);
            if (_reorderableList == null) return EditorGUIUtility.singleLineHeight + Padding;
            float height = _reorderableList.GetHeight();
            if (HasDuplicateKeys()) height += EditorGUIUtility.singleLineHeight + Padding;
            return height + Padding;
        }
        
        private bool HasDuplicateKeys()
        {
            if (_keysProperty == null) return false;
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < _keysProperty.arraySize; i++)
            {
                string keySig = ComparableString(_keysProperty.GetArrayElementAtIndex(i));
                if (!seen.Add(keySig)) return true;
            }
            return false;
            
            string ComparableString(SerializedProperty prop)
            {
                return prop.propertyType switch
                {
                    SerializedPropertyType.Integer => "i:" + prop.intValue,
                    SerializedPropertyType.Boolean => "b:" + prop.boolValue,
                    SerializedPropertyType.Float => "f:" + prop.floatValue,
                    SerializedPropertyType.String => "s:" + prop.stringValue,
                    SerializedPropertyType.Enum => "e:" + prop.enumValueIndex,
                    SerializedPropertyType.ObjectReference => "o:" + (prop.objectReferenceValue ? prop.objectReferenceValue.GetInstanceID() : 0),
                    SerializedPropertyType.Vector2 => "v2:" + prop.vector2Value,
                    SerializedPropertyType.Vector3 => "v3:" + prop.vector3Value,
                    SerializedPropertyType.Color => "c:" + prop.colorValue,
                    _ => prop.propertyPath
                };
            }
        }
        
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EnsureReorderableList(property);

            EditorGUI.BeginProperty(position, label, property);

            if (_reorderableList == null)
            {
                EditorGUI.HelpBox(position, "SerializableDictionary drawer is not initialized. Check console errors.", MessageType.Error);
                EditorGUI.EndProperty();
                return;
            }

            Rect listRect = new Rect(position.x, position.y, position.width, _reorderableList.GetHeight());
            _reorderableList.DoList(listRect);

            if (HasDuplicateKeys())
            {
                Rect warnRect = new Rect(position.x, position.y + _reorderableList.GetHeight(), position.width, EditorGUIUtility.singleLineHeight);
                EditorGUI.HelpBox(warnRect, "Duplicate keys detected. Only the last value will be used at runtime.", MessageType.Warning);
            }
            EditorGUI.EndProperty();
        }
    }
}