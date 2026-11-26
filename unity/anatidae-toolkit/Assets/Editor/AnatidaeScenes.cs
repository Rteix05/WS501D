/*
 Menu "Anatidae > Créer la scène MiniJeu" (exercice 2e).
 Crée Assets/Scenes/MiniJeu.unity : caméra orthographique, 2 cubes (J1 visible, J2 caché
 jusqu'à ce qu'il joue), prefab AnatidaeInterface (bouton blanc + retour après 60 s),
 puis en fait la seule scène cochée dans Build Profiles.
*/

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AnatidaeScenes
{
    const string InterfacePrefab = "Assets/Anatidae/Prefabs/AnatidaeInterface.prefab";

    [MenuItem("Anatidae/Créer la scène MiniJeu")]
    public static void CreateMiniJeu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string path = "Assets/Scenes/MiniJeu.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null &&
            !EditorUtility.DisplayDialog("Anatidae", "MiniJeu.unity existe déjà. La remplacer ?", "Remplacer", "Annuler"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(22, 22, 29, 255);

        CreateCube("Joueur 1", 1, new Vector3(-2, 0, 0), new Color32(255, 59, 92, 255), false);
        CreateCube("Joueur 2", 2, new Vector3(2, 0, 0), new Color32(58, 176, 255, 255), true);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InterfacePrefab);
        if (prefab != null) PrefabUtility.InstantiatePrefab(prefab);
        else Debug.LogError("Prefab introuvable : " + InterfacePrefab);

        EditorSceneManager.SaveScene(scene, path);
        SetOnlyBuildScene(path);
        Debug.Log("Scène MiniJeu créée et cochée seule dans Build Profiles. Teste-la avec Play, puis Anatidae > Build WebGL vers la borne locale.");
    }

    static void CreateCube(string name, int player, Vector3 pos, Color color, bool hidden)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        Object.DestroyImmediate(go.GetComponent<Collider>());

        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        var mat = new Material(shader) { color = color };
        string matPath = $"Assets/Scenes/Cube_J{player}.mat";
        AssetDatabase.DeleteAsset(matPath);
        AssetDatabase.CreateAsset(mat, matPath);
        go.GetComponent<Renderer>().sharedMaterial = mat;

        var mover = go.AddComponent<CubeMover>();
        mover.player = player;
        mover.hiddenUntilInput = hidden;
    }

    static void SetOnlyBuildScene(string path)
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != path) list.Add(new EditorBuildSettingsScene(s.path, false));
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
