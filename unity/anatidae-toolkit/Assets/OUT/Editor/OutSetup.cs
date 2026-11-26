/*
 Menu "Anatidae > Créer la scène OUT!".
 1. Génère les polices TextMeshPro (Bangers, Archivo Black) dans OUT/Resources/Fonts.
 2. Règle l'import de l'image d'attract (pas de redimensionnement en puissance de 2).
 3. Crée OUT/OUT.unity (caméra + prefab AnatidaeInterface + OutGame) et en fait la seule scène du build.
*/

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class OutSetup
{
    const string ScenePath = "Assets/OUT/OUT.unity";
    const string InterfacePrefab = "Assets/Anatidae/Prefabs/AnatidaeInterface.prefab";
    const string Charset =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "ÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸàâäçéèêëîïôöùûüÿŒœÆæ«»—–’‘“”…·•";

    [MenuItem("Anatidae/Créer la scène OUT!")]
    public static void CreateOutScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CreateFonts();
        SetupAttractImage();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 8f;
        cam.transform.position = new Vector3(0, 3, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(255, 230, 0, 255);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InterfacePrefab);
        if (prefab != null) PrefabUtility.InstantiatePrefab(prefab);
        else Debug.LogError("Prefab introuvable : " + InterfacePrefab);

        new GameObject("OUT!").AddComponent<OutGame>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath) list.Add(new EditorBuildSettingsScene(s.path, false));
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        PlayerSettings.productName = "OUT!";
        Debug.Log("Scène OUT! créée et seule cochée dans le build. Lance Play pour tester, puis Anatidae > Build WebGL vers la borne locale.");
    }

    static void CreateFonts()
    {
        if (!AssetDatabase.IsValidFolder("Assets/OUT/Resources/Fonts")) AssetDatabase.CreateFolder("Assets/OUT/Resources", "Fonts");
        MakeFont("Assets/OUT/Fonts/Bangers.ttf", "Assets/OUT/Resources/Fonts/Bangers SDF.asset");
        MakeFont("Assets/OUT/Fonts/ArchivoBlack.ttf", "Assets/OUT/Resources/Fonts/ArchivoBlack SDF.asset");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void MakeFont(string ttfPath, string outPath)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null) { Debug.LogError("Police introuvable : " + ttfPath); return; }
        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
        fa.name = System.IO.Path.GetFileNameWithoutExtension(outPath);
        if (!fa.TryAddCharacters(Charset, out string missing) && !string.IsNullOrEmpty(missing))
            Debug.Log($"{fa.name} : caractères absents de la police : {missing}");
        fa.atlasPopulationMode = AtlasPopulationMode.Static;   // atlas figé : rien à générer pendant le jeu (WebGL)

        AssetDatabase.DeleteAsset(outPath);
        AssetDatabase.CreateAsset(fa, outPath);
        fa.atlasTextures[0].name = fa.name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
    }

    static void SetupAttractImage()
    {
        const string path = "Assets/OUT/Resources/Attract.png";
        if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
        ti.textureType = TextureImporterType.Default;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }
}
