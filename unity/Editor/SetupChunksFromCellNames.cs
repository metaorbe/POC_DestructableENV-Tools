#if UNITY_EDITOR
using UnityEditor;                 // MenuItem, Undo, Selection
using UnityEngine;                 // GameObject, Transform, Debug
using Unity.FPS.Game;              // Health, Damageable (microgame)

public static class SetupChunksFromCellNames
{
    // 😈 ✅ CHANGED: on cherche les chunks par leur NOM, pas par le parent "-p"
    // Noms attendus : Text.001_cell  /  Text.001_cell.001  /  ... etc
    private const string CellToken = "_cell";

    // ✅ Health demandé par Nova
    private const float ChunkMaxHealth = 200f;

    [MenuItem("Tools/Breakable/Setup Chunks Under Selected Parent (by _cell names)")]
    private static void Run()
    {
        // (1) Parent sélectionné dans la Hierarchy (root ou sous-root, peu importe)
        GameObject parent = Selection.activeGameObject;

        // (2) Sécurité: rien sélectionné
        if (parent == null)
        {
            Debug.LogError("[SetupChunks/_cell] Sélectionne un PARENT dans la Hierarchy (ex: text.001).");
            return;
        }

        // (3) Évite les modifs en Play Mode
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[SetupChunks/_cell] Stop la scène (Play OFF), puis relance le tool.");
            return;
        }

        // (4) Undo global : Ctrl+Z = rollback complet
        Undo.RegisterFullObjectHierarchyUndo(parent, "Setup Chunks By _cell Names");

        // (5) Récupère tous les MeshFilter sous le parent (actifs + inactifs)
        MeshFilter[] meshFilters = parent.GetComponentsInChildren<MeshFilter>(true);

        if (meshFilters == null || meshFilters.Length == 0)
        {
            Debug.LogWarning($"[SetupChunks/_cell] Aucun MeshFilter trouvé sous '{parent.name}'.");
            return;
        }

        int candidates = 0;
        int configured = 0;

        // (6) Parcours de tous les MeshFilter
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf == null) continue;

            GameObject chunk = mf.gameObject;
            if (chunk == null) continue;

            // (6.1) Filtre NOM : doit contenir "_cell"
            // 😈 ✅ CHANGED: c’est le cœur de la modif : on se base sur les chunks eux-mêmes.
            if (!chunk.name.Contains(CellToken))
                continue;

            // (6.2) Garde-fou : si c’est un objet “driver/intact” (swap), on l’ignore
            // (Normalement il ne s’appelle pas *_cell, mais on sécurise.)
            if (chunk.GetComponent<DestructibleWallSwap>() != null)
                continue;

            candidates++;

            // --- A) MeshCollider (convex ON) ---
            MeshCollider mc = EnsureComponent<MeshCollider>(chunk);
            mc.convex = true;

            // --- B) Rigidbody : useGravity OFF / isKinematic ON ---
            Rigidbody rb = EnsureComponent<Rigidbody>(chunk);
            rb.useGravity = false;
            rb.isKinematic = true;

            // --- C) Damageable ---
            EnsureComponent<Damageable>(chunk);

            // --- D) Health : MaxHealth = 200 ---
            Health h = EnsureComponent<Health>(chunk);
            h.MaxHealth = ChunkMaxHealth;

            // --- E) ReleaseChunkOnDamaged : assign rb automatiquement ---
            ReleaseChunkOnDamaged rel = EnsureComponent<ReleaseChunkOnDamaged>(chunk);
            rel.rb = rb;

            configured++;
            EditorUtility.SetDirty(chunk);
        }

        // (7) Log final
        Debug.Log($"[SetupChunks/_cell ✅] Parent='{parent.name}' | MeshFilters={meshFilters.Length} | " +
                  $"CellCandidates={candidates} | Configured={configured}");
    }

    // -------------------------------------------------------
    // Helper: ajoute un composant si absent, compatible Undo
    // -------------------------------------------------------
    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c == null)
            c = Undo.AddComponent<T>(go);
        return c;
    }
}
#endif
