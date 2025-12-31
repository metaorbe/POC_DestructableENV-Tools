using System.Collections.Generic;   // Permet d'utiliser Queue<T>
using UnityEngine;                  // Base Unity (MonoBehaviour, GameObject, Debug...)

/// <summary>
/// Gère un budget de chunks "libérés" pour éviter d'avoir 2000 rigidbodies actifs.
/// FIFO : le 33e libéré fait disparaître le plus ancien.
/// </summary>
public class ChunkBudgetManager : MonoBehaviour
{
    public static ChunkBudgetManager Instance;     // Accès global (simple pour un POC)

    [Header("Budget")]
    public int MaxActiveChunks = 8;               // Limite : au-delà, on purge les plus anciens

    [Header("Despawn behaviour")]
    public bool DestroyChunks = true;              // true = Destroy() ; false = SetActive(false)

    private readonly Queue<GameObject> _released = new Queue<GameObject>(); // FIFO des chunks libérés

    private void Awake()
    {
        // Singleton basique : s'il y en a déjà un, on détruit le doublon.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;                           // On enregistre l'instance globale
    }

    /// <summary>
    /// À appeler quand un chunk devient "physique" (libéré).
    /// </summary>
    public void RegisterReleasedChunk(GameObject chunk)
    {
        if (chunk == null) return;                 // Sécurité : évite NullRef

        _released.Enqueue(chunk);                  // On empile en fin de queue (FIFO)

        EnforceBudget();                           // Puis on vérifie le budget
    }

    private void EnforceBudget()
    {
        // Tant qu'on dépasse la limite, on purge.
        while (_released.Count > MaxActiveChunks)
        {
            GameObject oldest = _released.Dequeue();   // Le plus ancien (tête de queue)

            // Il peut avoir déjà été détruit ou désactivé : on vérifie.
            if (oldest == null) continue;

            // Option 1 : destruction pure (simple, clean pour un POC)
            if (DestroyChunks)
            {
                Destroy(oldest);                   // Supprime l'objet de la scène
            }
            // Option 2 : désactivation (utile si tu veux éventuellement recycler)
            else
            {
                oldest.SetActive(false);           // Cache + stop physics + stop scripts
            }
        }
    }
}
