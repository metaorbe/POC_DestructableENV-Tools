#if UNITY_EDITOR
using UnityEditor;              // MenuItem, Undo, PrefabUtility, etc.
using UnityEngine;              // GameObject, Debug, etc.
using Unity.FPS.Game;           // Damageable, Health (FPS Microgame)

public static class AddBreakableCoreComponents
{
    // Ajoute une entrée dans le menu Unity : Tools -> Breakable -> Add Core Components To Selection
    [MenuItem("Tools/Breakable/Add Core Components To Selection")]
    private static void AddToSelection()
    {
        // Récupère tous les GameObjects sélectionnés (Hierarchy ou Scene)
        GameObject[] selection = Selection.gameObjects;

        // Si rien n'est sélectionné, on avertit et on stop
        if (selection == null || selection.Length == 0)
        {
            Debug.LogError("[BreakableCore] Rien de sélectionné. Sélectionne un ou plusieurs objets dans la Hierarchy.");
            return;
        }

        int processed = 0;  // combien d'objets traités
        int skipped = 0;    // combien ignorés (prefab asset, etc.)

        // Parcourt tous les objets sélectionnés
        foreach (GameObject go in selection)
        {
            if (go == null) continue;

            // Si c'est un PREFAB ASSET (dans le Project), on évite (sinon erreurs/overrides chelous)
            if (PrefabUtility.IsPartOfPrefabAsset(go))
            {
                skipped++;
                continue;
            }

            // Enregistre l'état pour pouvoir Ctrl+Z
            Undo.RegisterFullObjectHierarchyUndo(go, "Add Breakable Core Components");

            // Ajoute les composants uniquement s'ils n'existent pas déjà
            EnsureComponent<MeshCollider>(go);
            EnsureComponent<Damageable>(go);
            EnsureComponent<Health>(go);
            EnsureComponent<DestructibleWallSwap>(go);

            // Marque l'objet comme modifié (important pour sauvegarde)
            EditorUtility.SetDirty(go);

            processed++;
        }

        Debug.Log($"[BreakableCore ✅] Done. Processed={processed} | Skipped={skipped}");
    }

    // Helper générique : ajoute un composant si absent, sinon le laisse tranquille
    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        if (existing != null) return existing;

        // Undo.AddComponent = ajout "propre" (Ctrl+Z)
        return Undo.AddComponent<T>(go);
    }
}
#endif
