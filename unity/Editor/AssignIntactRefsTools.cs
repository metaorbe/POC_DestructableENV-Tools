#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class AssignIntactRefsTool
{
    // ----------------------------
    // 🔧 Menu Unity
    // ----------------------------
    [MenuItem("Tools/Breakable/Assign Intact Refs (Selection)")]
    private static void Assign()
    {
        // (1) Récupère la sélection courante dans la Hierarchy
        var selection = Selection.gameObjects;

        // (2) Sécurité : si rien n'est sélectionné, on stop
        if (selection == null || selection.Length == 0)
        {
            Debug.LogError("[AssignIntactRefs] Rien sélectionné. Sélectionne un ou plusieurs objets (le mesh intact ou le root).");
            return;
        }

        // (3) Compteurs pour un log final clair
        int processed = 0;
        int errors = 0;

        // (4) On prépare le Type Health via réflexion (évite les soucis d'assembly)
        //     -> microgame : "Unity.FPS.Game.Health"
        Type healthType = FindType("Unity.FPS.Game.Health");
        if (healthType == null)
        {
            Debug.LogError("[AssignIntactRefs] Type introuvable: Unity.FPS.Game.Health. Vérifie que le microgame est bien importé/compilé.");
            return;
        }

        // (5) Pour chaque objet sélectionné, on fait le mapping
        foreach (var selected in selection)
        {
            if (selected == null) continue;

            // (6) On empêche de modifier un Prefab Asset directement
            if (PrefabUtility.IsPartOfPrefabAsset(selected))
            {
                Debug.LogWarning($"[AssignIntactRefs] '{selected.name}' est un Prefab Asset (Project). Ouvre/instancie-le dans la scène d'abord.");
                continue;
            }

            // (7) Trouve le DestructibleWallSwap "associé" à CET objet sélectionné
            //     Règle:
            //     - si le script est sur l'objet sélectionné -> parfait
            //     - sinon, si on le trouve dans les enfants -> on prend le 1er
            //     - sinon, erreur
            var swap = selected.GetComponent<DestructibleWallSwap>();
            if (swap == null)
                swap = selected.GetComponentInChildren<DestructibleWallSwap>(true);

            if (swap == null)
            {
                Debug.LogError($"[AssignIntactRefs] '{selected.name}' : aucun DestructibleWallSwap trouvé (sur lui ou ses enfants).");
                errors++;
                continue;
            }

            // (8) Détermine le "mesh intact" à utiliser:
            //     - si l'objet sélectionné a un MeshRenderer/MeshFilter -> on le prend
            //     - sinon, on tente de prendre un enfant avec MeshRenderer
            GameObject intactMesh = FindIntactMeshFrom(selected);
            if (intactMesh == null)
            {
                Debug.LogError($"[AssignIntactRefs] '{selected.name}' : impossible de trouver un mesh intact (pas de MeshRenderer/MeshFilter sur lui ou ses enfants).");
                errors++;
                continue;
            }

            // (9) Récupère le collider sur le mesh intact
            Collider intactCollider = intactMesh.GetComponent<Collider>();
            if (intactCollider == null)
            {
                Debug.LogError($"[AssignIntactRefs] '{intactMesh.name}' : pas de Collider trouvé. Ajoute MeshCollider avant ce tool.");
                errors++;
                continue;
            }

            // (10) Récupère Health sur le mesh intact, sinon dans ses parents
            Component health = intactMesh.GetComponent(healthType);
            if (health == null)
                health = intactMesh.GetComponentInParent(healthType);

            if (health == null)
            {
                Debug.LogError($"[AssignIntactRefs] '{intactMesh.name}' : pas de Health trouvé (ni sur lui ni dans les parents).");
                errors++;
                continue;
            }

            // (11) Undo complet (Ctrl+Z)
            Undo.RegisterFullObjectHierarchyUndo(swap.gameObject, "Assign Intact Refs");

            // (12) Remplissage via SerializedObject pour setter les champs dans l’inspector
            SerializedObject so = new SerializedObject(swap);

            // --- Champs "intact" (on set ceux qui existent, sans casser si ton script change)
            SetObjectIfExists(so, "intactVisual", intactMesh);
            SetObjectIfExists(so, "intactObject", intactMesh);          // au cas où ton script a ce champ
            SetObjectIfExists(so, "intactCollider", intactCollider);

            // --- Champ Health (différents noms possibles selon ta version)
            SetObjectIfExists(so, "health", health);
            SetObjectIfExists(so, "_health", health);

            // (13) Applique les modifications
            so.ApplyModifiedPropertiesWithoutUndo();

            // (14) Marque dirty pour que Unity sauvegarde l’état
            EditorUtility.SetDirty(swap);
            EditorUtility.SetDirty(intactMesh);

            Debug.Log($"[AssignIntactRefs ✅] Swap='{swap.gameObject.name}' | Intact='{intactMesh.name}' | Collider='{intactCollider.GetType().Name}' | Health OK");
            processed++;
        }

        // (15) Résumé final
        Debug.Log($"[AssignIntactRefs ✅] Done. Processed={processed} | Errors={errors}");
    }

    // ----------------------------
    // 🧠 Helpers
    // ----------------------------

    // Trouve un mesh intact à partir d’un GameObject:
    // - si selected est déjà un mesh -> return selected
    // - sinon -> 1er enfant avec MeshRenderer ou MeshFilter
    private static GameObject FindIntactMeshFrom(GameObject selected)
    {
        if (selected.GetComponent<MeshRenderer>() != null || selected.GetComponent<MeshFilter>() != null)
            return selected;

        foreach (Transform child in selected.transform)
        {
            var go = child.gameObject;
            if (go.GetComponent<MeshRenderer>() != null || go.GetComponent<MeshFilter>() != null)
                return go;
        }

        return null;
    }

    // Set un champ si il existe dans le script (SerializedProperty)
    private static void SetObjectIfExists(SerializedObject so, string propertyName, UnityEngine.Object value)
    {
        var prop = so.FindProperty(propertyName);
        if (prop == null) return;

        prop.objectReferenceValue = value;
    }

    // Trouve un Type par son nom complet (assemblies incluses)
    private static Type FindType(string fullName)
    {
        var t = Type.GetType(fullName);
        if (t != null) return t;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                t = asm.GetType(fullName);
                if (t != null) return t;
            }
            catch { }
        }
        return null;
    }
}
#endif
