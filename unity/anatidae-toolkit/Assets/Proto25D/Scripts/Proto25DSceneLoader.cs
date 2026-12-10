/*
 Filet de sécurité des scènes additives du proto.
 Normalement, l'éditeur ouvre les 3 scènes ensemble (Proto25DSceneSplit) et le build WebGL les fusionne :
 ce chargeur ne fait alors rien. S'il manque une scène (on a lancé Play avec la seule scène de jeu),
 il met le jeu en pause (objets désactivés, donc pas d'Awake/Start), charge les scènes manquantes,
 puis réveille le jeu : la caméra et le joueur trouvent bien le décor au démarrage.
*/
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-32000)]
public class Proto25DSceneLoader : MonoBehaviour
{
    [Tooltip("Chemins des scènes à charger en plus de celle-ci (Assets/...unity)")]
    public string[] scenePaths;

    void Awake()
    {
        if (scenePaths.All(p => SceneManager.GetSceneByPath(p).isLoaded)) return;
        var mine = gameObject.scene.GetRootGameObjects().Where(g => g != gameObject && g.activeSelf).ToList();
        foreach (var g in mine) g.SetActive(false);
        // en Play dans l'éditor, les scènes ouvertes se chargent l'une après l'autre : une scène déjà
        // listée (IsValid) est en cours de chargement, on l'attend au lieu de la charger une 2e fois
        var missing = scenePaths.Where(p => !SceneManager.GetSceneByPath(p).IsValid()).ToList();
        StartCoroutine(Load(missing, mine));
    }

    IEnumerator Load(List<string> missing, List<GameObject> mine)
    {
        yield return null;
        foreach (var path in missing)
        {
            if (SceneManager.GetSceneByPath(path).IsValid()) continue;
            Debug.Log("[Proto25D] Chargement de la scène manquante : " + path);
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            var op = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
#endif
            if (op == null) { Debug.LogError("[Proto25D] Scène introuvable (à ajouter aux Build Settings ?) : " + path); continue; }
            while (!op.isDone) yield return null;
        }
        while (!scenePaths.All(p => SceneManager.GetSceneByPath(p).isLoaded)) yield return null;
        SceneManager.SetActiveScene(gameObject.scene);
        foreach (var g in mine) if (g) g.SetActive(true);
    }
}
