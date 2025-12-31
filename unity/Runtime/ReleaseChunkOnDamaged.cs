// using System.Collections;      // Donne accès à Queue<> et autres collections
using System.Collections.Generic; // Donne accès à Queue<T> 🔫︎🔫︎🔫︎
using UnityEngine;                 // Donne accès à GameObject, Rigidbody, Transform, Debug, etc.
using Unity.FPS.Game;              // Donne accès à Health (microgame) et ses events

public class ReleaseChunkOnDamaged : MonoBehaviour
{
    [Header("Physics")]
    public Rigidbody rb;            // Le Rigidbody du chunk (pour activer la chute + appliquer l'impulsion)

    [Tooltip("Force de base appliquée à chaque impact (avant multipliers).")]
    public float baseImpulse = 4f;  // Force de base des impacts (à ajuster selon feeling)

    [Tooltip("Multiplier appliqué après release (tu veux x3).")]
    public float releasedImpulseMultiplier = 3f; // x3 immpulse après release

    [Header("Hits / Lifetime")]
    [Tooltip("Nombre de hits après lesquels le chunk disparaît.")]
    public int hitsToVanish = 3;    // Après 3 hits -> disparition du chunk

    [Header("Debug")]
    public bool debugLogs = true;   // Active/désactive les logs console (pratique en R&D)

    private Health _health;         // Référence au Health DU chunk (évènement OnDamaged)
    private int _hitCount = 0;      // Compteur de hits reçus par CE chunk
    private bool _released = false; // Est-ce que le chunk a déjà été libéré en physique ?

    [Header("Budget (global)")]
    
    private static bool enableGlobalBudget = true; // active/désactive le budget global 32 chunks
    public int maxReleasedChunks = 32;               // Limite de chunks libérés avant purge (budget global)
    public bool destroyOldestWhenOverBudget = true; // le 33e "tue" - true=Destroy() ; false=SetActive(false)

    private bool _registeredInBudget = false; // Est-ce que ce chunk est déjà enregistré dans le budget global ? 

    // Budget global partagé  par tous les chunks ayant ce script.
    private static bool s_BudgetConfigured = false;
    private static int s_MaxReleased = 32;
    // private static readonly Queue<ReleaseChunkOnDamaged> s_ReleasedQueue = new();
    private static readonly Queue<ReleaseChunkOnDamaged> s_ReleasedQueue = new Queue<ReleaseChunkOnDamaged>(); // FIFO des chunks libérés globalement🔫︎🔫︎🔫︎


    private void Awake()
    {
        // Si rb n’est pas assigné dans l’inspector, on le récupère sur le même objet.
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        // On récupère le Health du chunk (il doit être sur CE GameObject).
        _health = GetComponent<Health>();

        // Si pas de Health -> on log et on coupe le script (sinon rien ne se déclenchera).
        if (_health == null)
        {
            Debug.LogError($"[{name}] ReleaseChunkOnDamaged: pas de Health sur ce chunk. Ajoute Health ici.");
            enabled = false;
            return;
        }

        // Configuration du budget global une seule fois.
        if (!s_BudgetConfigured)
        {
            s_MaxReleased = Mathf.Max(0, maxReleasedChunks);
            s_BudgetConfigured = true;
        }

        // On s’abonne à l’évènement OnDamaged: appelé à chaque fois que ce chunk prend un hit.
        _health.OnDamaged += OnDamaged;
    }

    private void Start()
    {
        //  Au départ, on veut que le chunk soit “statique”, même si le mur fracturé est visible.
        //      Donc on fige la physique.
        FreezePhysics();
    }

    private void OnDamaged(float damage, GameObject damageSource)
    {
        // À chaque hit, on augmente le compteur.
        _hitCount++;

        // Premier hit -> on release (il tombe).
        if (!_released)
        {
            ReleasePhysics();
            _released = true;

            RegisterToGlobalBudget(); // On s’enregistre dans le budget global🔫︎🔫︎🔫︎

            if (debugLogs)
                Debug.Log($"[{name}] RELEASE ✅ (hit #{_hitCount}, damage={damage})");
        }

        // On applique une impulsion à CHAQUE hit (après release).
        //      Direction: on pousse “loin” de la source des dégâts.
        ApplyImpulse(damageSource);

        if (debugLogs)
            Debug.Log($"[{name}] HIT 💥🔫︎ #{_hitCount}/{hitsToVanish} (damage={damage})");

        // Si on atteint le seuil -> disparition.
        if (_hitCount >= hitsToVanish)
        {
            if (debugLogs)
                Debug.Log($"[{name}] VANISH ☠️🔫︎ (hit #{_hitCount})");

            // Destroy = simple et net.
            //      Si plus tard pooling, on remplacera par SetActive(false).
            Destroy(gameObject);
        }
    }

    private void ApplyImpulse(GameObject damageSource)
    {
        // (21) Si pas de Rigidbody, on ne peut pas pousser.
        if (rb == null) return;

        // (22) Si le chunk n’est pas “vivant” (kinematic), AddForce ne fera rien.
        //      Donc on s’assure qu’il est bien libéré.
        if (rb.isKinematic)
            ReleasePhysics();

        // (23) Détermine la direction.
        Vector3 dir;

        if (damageSource != null)
        {
            // (24) Pousse loin de la source : chunkPos - sourcePos.
            dir = (transform.position - damageSource.transform.position).normalized;
        }
        else
        {
            // (25) Fallback si pas de source : pousse vers l’avant du chunk (moins intelligent mais safe).
            dir = transform.forward;
        }

        // (26) Force finale : baseImpulse * multiplier (x3 après release).
        float impulse = baseImpulse * (_released ? releasedImpulseMultiplier : 1f); // (26) mulitplier x3 seulement après release.

        // (27) On applique l’impulsion en mode “Impulse” (coup sec immédiat).
        rb.AddForce(dir * impulse, ForceMode.Impulse);
    }

    private void FreezePhysics()
    {
        // (28) Fige la physique : ne tombe pas.
        if (rb == null) return;

        rb.isKinematic = true;   // (29) Kinematic = pas de simulation physique
        rb.useGravity = false;   // (30) Pas de gravité tant qu’on n’a pas release
    }

    private void ReleasePhysics()
    {
        // (31) Libère la physique : tombe + réagit aux forces.
        if (rb == null) return;

        rb.isKinematic = false;  // (32) Devient simulé
        rb.useGravity = true;    // (33) Gravité ON -> il tombe
    }

    private void OnDestroy()
    {
        // (34) On se désabonne proprement pour éviter callbacks fantômes.
        if (_health != null)
            _health.OnDamaged -= OnDamaged;
    }

    private void RegisterToGlobalBudget()
    {
        // Si le budget global est désactivé, on ne fait rien.
        if (!enableGlobalBudget) return;

        // Si déjà enregistré, on ne fait rien.
        if (_registeredInBudget) return;
        if (!destroyOldestWhenOverBudget) return;

        // On ajoute CE chunk à la queue globale.
        _registeredInBudget = true;
        s_ReleasedQueue.Enqueue(this);        

        // si on dépasse le budget, on supprime le plus ancien.
        CullOldestReleasedIfNeeded();
    }

    private static void CullOldestReleasedIfNeeded()
    {
        // on retire jusqu'à ce qu'on soit dans le budget.
        while (s_ReleasedQueue.Count > s_MaxReleased)
        {
            // Le plus ancien (tête de queue)🔫︎🔫︎🔫︎
            var victim = s_ReleasedQueue.Dequeue(); 

            // Il peut avoir déjà été détruit : on vérifie. Unity : un objet détruit devient null.
            if (victim == null) continue;
            if (victim.gameObject == null) continue;

            // On détruit l’objet du chunk. (le 33e tue le 1er)
            Destroy(victim.gameObject); // 🔫︎ MonoBaheviour.Destroy() 🔫︎
        }
    
    }
}
