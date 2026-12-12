using System;
using UnityEditor;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Özel [SerializeField] alanlarını editörden doldurur; alan adı yanlışsa hata verir.</summary>
    internal static class HarborWiring
    {
        public static void Set(Component component, string field, object value)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
                throw new InvalidOperationException($"{component.GetType().Name} içinde '{field}' alanı yok.");
            Assign(property, value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null:
                    throw new InvalidOperationException($"'{property.propertyPath}' için boş referans verildi.");
                case UnityEngine.Object reference:
                    if (reference == null)
                        throw new InvalidOperationException($"'{property.propertyPath}' için yok edilmiş referans verildi.");
                    property.objectReferenceValue = reference;
                    break;
                case bool flag:
                    property.boolValue = flag;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case Enum choice:
                    property.enumValueIndex = Convert.ToInt32(choice);
                    break;
                case int whole:
                    property.intValue = whole;
                    break;
                case Vector2 two:
                    property.vector2Value = two;
                    break;
                case Vector3 three:
                    property.vector3Value = three;
                    break;
                case Vector4 four:
                    property.vector4Value = four;
                    break;
                case string text:
                    property.stringValue = text;
                    break;
                case Array list:
                    property.arraySize = list.Length;
                    for (int i = 0; i < list.Length; i++) Assign(property.GetArrayElementAtIndex(i), list.GetValue(i));
                    break;
                default:
                    throw new InvalidOperationException($"Desteklenmeyen tür: {value.GetType().Name}");
            }
        }
    }
}
