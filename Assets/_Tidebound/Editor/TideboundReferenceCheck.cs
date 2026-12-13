using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tidebound.EditorTools
{
    /// <summary>Sahnede eksik script, boş referans, eksik mesh/malzeme/font arar.</summary>
    public static class TideboundReferenceCheck
    {
        public static string Run(Scene scene)
        {
            var problems = new List<string>();
            int components = 0;
            int references = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
                if (missing > 0) problems.Add($"{node.name}: {missing} eksik script");

                foreach (Component component in node.GetComponents<Component>())
                {
                    if (component == null) continue;
                    components++;

                    if (component is MeshFilter filter && filter.sharedMesh == null)
                        problems.Add($"{node.name}: mesh yok");
                    if (component is MeshRenderer mesh && mesh.sharedMaterials.Any(m => m == null))
                        problems.Add($"{node.name}: malzeme yok");
                    if (component is SkinnedMeshRenderer skin && (skin.sharedMesh == null || skin.sharedMaterials.Any(m => m == null)))
                        problems.Add($"{node.name}: karakter mesh/malzeme yok");
                    if (component is ParticleSystemRenderer particles && (particles.mesh == null || particles.sharedMaterial == null))
                        problems.Add($"{node.name}: parçacık mesh/malzeme yok");
                    if (component is LineRenderer line && line.sharedMaterial == null)
                        problems.Add($"{node.name}: çizgi malzemesi yok");
                    if (component is Animator animator && (animator.runtimeAnimatorController == null || animator.avatar == null))
                        problems.Add($"{node.name}: animator controller/avatar yok");
                    if (component is TMP_Text text && text.font == null)
                        problems.Add($"{node.name}: font yok");
                    if (component is UnityEngine.UI.Image image && image.sprite == null)
                        problems.Add($"{node.name}: sprite yok");

                    string space = component.GetType().Namespace;
                    if (space == null || !space.StartsWith("Tidebound")) continue;

                    SerializedProperty property = new SerializedObject(component).GetIterator();
                    while (property.NextVisible(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        references++;
                        if (property.objectReferenceValue != null) continue;
                        // Billboard'ın tutunduğu nesne isteğe bağlıdır.
                        if (component is Billboard && property.name == "anchor") continue;
                        // Levrek yükseltme noktalarının kapısı yalnızca onlarda dolu olur.
                        if (component is UpgradePad && property.name == "gate") continue;
                        // Dalış balıklarından yalnız sürü takipçilerinin lideri vardır.
                        if (component is DiveFish && property.name == "leader") continue;
                        // Fener yalnızca fener balığındadır.
                        if (component is DiveFish && property.name == "lure") continue;
                        // Ufuk adasının feneri sönükken dönen hüzme yoktur.
                        if (component is DayNightCycle && property.name == "beam") continue;
                        problems.Add($"{node.name} / {component.GetType().Name}.{property.propertyPath}: boş");
                    }
                }
            }

            string summary = $"Referans kontrolü: {components} bileşen, {references} script referansı, {problems.Count} sorun.";
            return problems.Count == 0 ? summary : summary + "\n- " + string.Join("\n- ", problems);
        }
    }

    internal static class TideboundMenu
    {
        [MenuItem("Tidebound/Prototip Sahnesini Aç", priority = 0)]
        private static void Open()
        {
            if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(TideboundSceneBuilder.ScenePath);
        }

        [MenuItem("Tidebound/Sahneyi Yeniden Kur (üzerine yazar)", priority = 20)]
        private static void Rebuild()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(TideboundSceneBuilder.ScenePath) != null;
            if (exists && !EditorUtility.DisplayDialog("Tidebound",
                    "Tidebound_Prototype sahnesi sıfırdan kurulacak; sahnede elle yaptığınız değişiklikler kaybolur.",
                    "Yeniden kur", "Vazgeç"))
                return;
            Debug.Log(TideboundSceneBuilder.Build());
        }

        [MenuItem("Tidebound/Referansları Kontrol Et", priority = 21)]
        private static void Check() => Debug.Log(TideboundReferenceCheck.Run(SceneManager.GetActiveScene()));
    }
}
