using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public static class Stage2InputMigration
{
    private sealed class Mapping
    {
        public Type Type;
        public string[] Pairs;
        public Mapping(Type type, params string[] pairs) { Type = type; Pairs = pairs; }
    }

    private static readonly List<Mapping> Mappings = new List<Mapping>
    {
        new Mapping(typeof(MenyuInstrumentov), "imyaKartyDzhoystika", "imyaDeistviyaDzhoystika", "menuJoystickRef", "imyaKartyKlika", "imyaDeistviyaKlika", "menuConfirmRef"),
        new Mapping(typeof(DzhoystikNavigatsiyaMenu), "imyaKartyDzhoystika", "imyaDeistviyaDzhoystika", "menuJoystickRef", "imyaKartyKlika", "imyaDeistviyaKlika", "menuConfirmRef"),
        new Mapping(typeof(DzhoystikNavigatsiyaInventarya), "imyaKartyDzhoystika", "imyaDeistviyaDzhoystika", "menuJoystickRef", "imyaKartyKlika", "imyaDeistviyaKlika", "menuConfirmRef"),
        new Mapping(typeof(PereklyuchatelRezhimov), "imyaKarty", "imyaDeistviyaInventarya", "modeInventoryRef", "imyaKarty", "imyaDeistviyaInstrumentov", "modeToolsRef"),
        new Mapping(typeof(PanelPereklyuchatel), "imyaKarty", "imyaDeistviya", "togglePanelRef"),
        new Mapping(typeof(PereklyuchenieKnopkoy), "imyaKarty", "imyaDeistviya", "cycleTabRef"),
        new Mapping(typeof(ToggleInstrukcii), "imyaKarty", "imyaDeistviya", "toggleHelpRef"),
        new Mapping(typeof(PosadkaDereva), "imyaKarty", "imyaDeistviya", "placeToolRef"),
        new Mapping(typeof(PosadkaSekcii), "imyaKarty", "imyaDeistviya", "placeToolRef"),
        new Mapping(typeof(Cveti), "imyaKarty", "imyaDeistviya", "placeFlowerRef"),
        new Mapping(typeof(PosadkaCvetov), "imyaKarty", "imyaDeistviya", "placeFlowerRef"),
        new Mapping(typeof(RisovanieGazona), "imyaKarty", "imyaDeistviya", "paintGazonRef"),
        new Mapping(typeof(VyborNasazhdeniya), "imyaKarty", "imyaDeistviya", "pickToolRef", "imyaKartyGrip", "imyaDeistviyaGrip", "moveToolRef"),
        new Mapping(typeof(VrashenieDereva), "imyaKarty", "imyaDeistviya", "menuJoystickRef"),
    };

    public static void Run()
    {
        int migrated = 0, missing = 0;

        foreach (var prefabPath in new[]
        {
            "Assets/Prefabs/Gamer v2.prefab",
            "Assets/Prefabs/Others/XR Origin (XR Rig) 1.prefab"
        })
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool changed = MigrateComponents(root, prefabPath, ref migrated, ref missing);
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        foreach (var scenePath in new[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Others/Supercyan Free Forest Sample/Scenes/BrightDay.unity"
        })
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
                if (MigrateComponents(root, scenePath, ref migrated, ref missing))
                    changed = true;
            if (changed) EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Stage2Migration] DONE. Migrated refs: {migrated}, missing actions: {missing}");
        EditorApplication.Exit(missing > 0 ? 2 : 0);
    }

    private static bool MigrateComponents(GameObject root, string sourceLabel, ref int migrated, ref int missing)
    {
        bool changed = false;
        foreach (var mapping in Mappings)
        {
            foreach (var component in root.GetComponentsInChildren(mapping.Type, true))
            {
                var so = new SerializedObject(component);
                bool componentChanged = false;
                for (int i = 0; i < mapping.Pairs.Length; i += 3)
                {
                    string mapProp = mapping.Pairs[i];
                    string actionProp = mapping.Pairs[i + 1];
                    string refProp = mapping.Pairs[i + 2];

                    var refProperty = so.FindProperty(refProp);
                    if (refProperty == null || refProperty.objectReferenceValue != null) continue;

                    string mapName = so.FindProperty(mapProp)?.stringValue;
                    string actionName = so.FindProperty(actionProp)?.stringValue;
                    var asset = so.FindProperty("naborDeistvii")?.objectReferenceValue as InputActionAsset;

                    if (asset == null || string.IsNullOrEmpty(mapName) || string.IsNullOrEmpty(actionName))
                    {
                        Debug.LogWarning($"[Stage2Migration] {sourceLabel} :: {component.GetType().Name}('{component.name}'): нет asset или имени действия для {refProp}");
                        continue;
                    }

                    var map = asset.FindActionMap(mapName);
                    var action = map?.FindAction(actionName);
                    if (action == null)
                    {
                        missing++;
                        Debug.LogWarning($"[Stage2Migration] {sourceLabel} :: {component.GetType().Name}('{component.name}'): действие '{mapName}/{actionName}' НЕ найдено в {asset.name}. Ссылка {refProp} оставлена пустой.");
                        continue;
                    }

                    var reference = GetOrCreateReference(asset, action);
                    refProperty.objectReferenceValue = reference;
                    componentChanged = true;
                    migrated++;
                    Debug.Log($"[Stage2Migration] {sourceLabel} :: {component.GetType().Name}('{component.name}'): {refProp} <- {mapName}/{actionName}");
                }

                if (componentChanged)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(component);
                    changed = true;
                }
            }
        }
        return changed;
    }

    private static InputActionReference GetOrCreateReference(InputActionAsset asset, InputAction action)
    {
        string assetPath = AssetDatabase.GetAssetPath(asset);
        foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (sub is InputActionReference existing && existing.action != null && existing.action.id == action.id)
                return existing;
        }

        var reference = InputActionReference.Create(action);
        reference.name = $"{asset.name} {action.actionMap.name} {action.name}";
        AssetDatabase.AddObjectToAsset(reference, assetPath);
        EditorUtility.SetDirty(asset);
        return reference;
    }
}
