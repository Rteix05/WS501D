/*
 Touches clavier adaptées à l'AZERTY (s'applique tout seul après compilation, ou via le menu).
 J1 : ZQSD + F/G/H (B1 saut, B2 grappin, B3 boost/objet), R/T/Y (B4-B6), Entrée (Start)
 J2 : flèches + pavé num. 1/2/3 (inchangé), pavé 4-6, pavé 0 (Start)
 Échap = bouton blanc (inchangé). Les manettes de la borne ne sont pas touchées.
 Q/A et Z/W sont tous deux acceptés : ça marche quelle que soit la façon dont Unity lit le clavier.
*/

using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class OutKeys
{
    static OutKeys() => EditorApplication.delayCall += () => Apply(false);

    [MenuItem("Anatidae/Appliquer les touches AZERTY")]
    static void ApplyMenu() => Apply(true);

    static void Apply(bool log)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        var axes = so.FindProperty("m_Axes");
        bool changed = false;

        for (int i = 0; i < axes.arraySize; i++) {
            var a = axes.GetArrayElementAtIndex(i);
            if (a.FindPropertyRelative("type").intValue != 0) continue;   // seulement les entrées clavier
            string name = a.FindPropertyRelative("m_Name").stringValue;
            switch (name) {
                case "P1_Horizontal": changed |= Set(a, "q", "d", "a", ""); break;
                case "P1_Vertical":   changed |= Set(a, "s", "z", "", "w"); break;
                case "P1_B1": changed |= SetAlt(a, "f"); break;
                case "P1_B2": changed |= SetAlt(a, "g"); break;
                case "P1_B3": changed |= SetAlt(a, "h"); break;
                case "P1_B4": changed |= SetAlt(a, "r"); break;
                case "P1_B5": changed |= SetAlt(a, "t"); break;
                case "P1_B6": changed |= SetAlt(a, "y"); break;
                case "P1_Start": changed |= SetAlt(a, "return"); break;
            }
        }
        if (changed) {
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("Touches AZERTY appliquées : J1 = ZQSD + F/G/H, J2 = flèches + pavé 1/2/3, Échap = bouton blanc.");
        }
        else if (log) Debug.Log("Touches AZERTY déjà en place.");
    }

    static bool Set(SerializedProperty a, string neg, string pos, string altNeg, string altPos) =>
        Str(a, "negativeButton", neg) | Str(a, "positiveButton", pos) | Str(a, "altNegativeButton", altNeg) | Str(a, "altPositiveButton", altPos);

    // Les boutons gardent la manette en touche principale ("joystick 1 button 0") : on ne change que la touche clavier
    static bool SetAlt(SerializedProperty a, string key) => Str(a, "altPositiveButton", key);

    static bool Str(SerializedProperty a, string field, string value)
    {
        var p = a.FindPropertyRelative(field);
        if (p.stringValue == value) return false;
        p.stringValue = value;
        return true;
    }
}
