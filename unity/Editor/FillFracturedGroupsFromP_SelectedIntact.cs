#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class FillFracturedGroupsFromP_SelectedIntact
{
    private const string ChunkParentSuffix = "-p";   // ex: Text.001_cell.155-p

    [MenuItem("Tools/Breakable/Fill FracturedGroups (Select INTACT Mesh like Text.001)")]
    private static void Fill()
    {
        // (1) Sélection = MESH intact (ex: Text.001)
        GameObject intact = Selection.activeGameObject;
        if (intact == null)
        {
            Debug.LogError("[FillFractured] Sélectionne le MESH intact (ex: Text.001) dans la Hierarchy.");
            return;
        }

        // (2) On refuse si c'est un Prefab Asset (Project view)
        if (PrefabUtility.IsPartOfPrefabAsset(intact))
        {
            Debug.LogError("[FillFractured] Tu as sélectionné un Prefab Asset (dans Project). Sélectionne l'instance dans la scène.");
            return;
        }

        // (3) Le root de scan = parent du mesh intact (ex: text.001)
        Transform root = intact.transform.parent;
        if (root == null)
        {
            Debug.LogError($"[FillFractured] '{intact.name}' n'a pas de parent. Attendu: parent root (ex: text.001).");
            return;
        }

        // (4) Le DestructibleWallSwap doit être sur le MESH intact (Text.001)
        DestructibleWallSwap swap = intact.GetComponent<DestructibleWallSwap>();
        if (swap == null)
        {
            Debug.LogError($"[FillFractured] Aucun DestructibleWallSwap sur '{intact.name}'. Ajoute-le sur le mesh intact.");
            return;
        }

        // (5) Accès au champ fracturedGroups via SerializedObject
        SerializedObject so = new SerializedObject(swap);
        SerializedProperty fracturedProp = so.FindProperty("fracturedGroups");

        if (fracturedProp == null || !fracturedProp.isArray)
        {
            Debug.LogError("[FillFractured] Champ 'fracturedGroups' introuvable (ou pas un array) sur DestructibleWallSwap.");
            Debug.Log("[FillFractured] Astuce: si ton champ a un autre nom, dis-moi le nom exact et je l’adapte.");
            return;
        }

        // (6) Récupère tous les empties "*-p" sous le root
        var pGroups = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name.EndsWith(ChunkParentSuffix, StringComparison.Ordinal))
            .ToList();

        if (pGroups.Count == 0)
        {
            Debug.LogError($"[FillFractured] Aucun '*{ChunkParentSuffix}' trouvé sous '{root.name}'. Vérifie naming/hiérarchie.");
            return;
        }

        // (7) Pour chaque empty -p, récupère les meshes chunks en dessous
        List<GameObject> chunks = new List<GameObject>(pGroups.Count);

        foreach (var pg in pGroups)
        {
            // On prend les MeshFilter => vrais morceaux
            var meshChildren = pg.GetComponentsInChildren<MeshFilter>(true)
                                 .Select(mf => mf.gameObject)
                                 .Distinct();

            foreach (var c in meshChildren)
            {
                // Sécurité: on n'ajoute jamais l'intact lui-même
                if (c != intact)
                    chunks.Add(c);
            }
        }

        // (8) Nettoie doublons + tri “naturel” (…001 < …010)
        chunks = chunks.Distinct().ToList();
        chunks.Sort(CompareChunkNamesNaturally);

        // (9) Undo (Ctrl+Z)
        Undo.RegisterFullObjectHierarchyUndo(intact, "Fill fracturedGroups");

        // (10) Remplit fracturedGroups
        fracturedProp.arraySize = chunks.Count;
        for (int i = 0; i < chunks.Count; i++)
            fracturedProp.GetArrayElementAtIndex(i).objectReferenceValue = chunks[i];

        // (11) Applique
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(swap);

        Debug.Log($"[FillFractured ✅] SelectedIntact='{intact.name}' | Root='{root.name}' | -p groups={pGroups.Count} | chunks added={chunks.Count}");
    }

    // Tri “naturel”: ...2 < ...10
    private static int CompareChunkNamesNaturally(GameObject a, GameObject b)
    {
        int na = ExtractLastNumber(a.name);
        int nb = ExtractLastNumber(b.name);

        if (na != nb) return na.CompareTo(nb);
        return string.CompareOrdinal(a.name, b.name);
    }

    private static int ExtractLastNumber(string s)
    {
        var m = Regex.Matches(s, @"\d+");
        if (m.Count == 0) return 0;
        return int.TryParse(m[m.Count - 1].Value, out int v) ? v : 0;
    }
}
#endif
