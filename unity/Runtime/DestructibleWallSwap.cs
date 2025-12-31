using UnityEngine;            // Donne accès à GameObject, Collider, Debug, MonoBehaviour, etc.
using Unity.FPS.Game;         // Donne accès à Health (et au pipeline dégâts du Microgame)

// Ce script :
// - écoute les dégâts via Health.OnDamaged
// - au 1er dégât : cache le mur intact + affiche les groupes fracturés n1..n8
public class DestructibleWallSwap : MonoBehaviour
{
    [Header("INTACT (impacted objet)")]
    public GameObject intactVisual;     // Le mesh intact à cacher (ex: Cube.005)
    public Collider intactCollider;     // Le collider touché par les projectiles (ex: MeshCollider de Cube.005)
    public Health health;              // Le Health qui reçoit les dégâts (doit être le même que celui du Damageable)

    [Header("FRACTURED GROUPS (n1->n8)")]
    public GameObject[] fracturedGroups; // Tableau : Wall_4m_30-n1 ... Wall_4m_30-n8

    [Header("DEBUG")]
    public bool logHits = true;        // Si true : log dans la console à chaque dégât / swap

    private bool swapped = false;      // Empêche de swap plusieurs fois

    private void Awake()
    {
        // 1) On veut ABSOLUMENT le Health qui reçoit les dégâts
        //    Le plus fiable : le Health sur le même GameObject que ce script (Cube.005)
        if (health == null)
            health = GetComponent<Health>();

        // 2) Si Health plus haut (pas recommandé), on tente un fallback
        if (health == null)
            health = GetComponentInParent<Health>();

        // 3) Si toujours rien : on stop, sinon bug fantôme
        if (health == null)
        {
            Debug.LogError($"[{name}] no Health finded. put a Health on the same object as Damageable.");
            enabled = false;
            return;
        }

        // 4) Abonne à l'événement déclenché quand le Health prend des dégâts
        health.OnDamaged += OnDamaged;
    }

    private void Start()
    {
        // Sécurité : si oublies d’assigner, évite de désactiver un parent par accident.
        // Ici, NE fait PAS "intactVisual = gameObject" automatiquement.
        // => assigner intactVisual si script n'est pas posé sur le mesh intact.

        // Si intactCollider non assigné, prend le collider de CE GameObject:
        if (intactCollider == null)
            intactCollider = GetComponent<Collider>();

        // Cache tous les groupes fracturés au départ
        SetFracturedGroupsActive(false);
    }

    private void OnDamaged(float damage, GameObject damageSource)
    {
        // Log pour confirmer que balles font bien des dégâts sur le BON Health
        if (logHits)
        {
            string src = (damageSource != null) ? damageSource.name : "<null>";
            Debug.Log($"[{name}] OnDamaged() : damage={damage} source={src} swapped={swapped}");
        }

        // Si déjà swappé, ne refait rien
        if (swapped)
            return;

        // Sinon : swap
        SwapToFractured();
    }

    private void SwapToFractured()
    {
        swapped = true; // verrou

        // Cache le mesh intact (uniquement le visuel, pas forcément le parent)
        if (intactVisual != null)
            intactVisual.SetActive(false);

        // Désactive le collider intact, sinon continues à tirer dans mur invisible
        if (intactCollider != null)
            intactCollider.enabled = false;

        // Affiche tous les groupes fracturés n1..n8
        SetFracturedGroupsActive(true);

        // Log final
        if (logHits)
            Debug.Log($"[{name}] SWAP OK : intact OFF / fractured ON");
    }

    private void SetFracturedGroupsActive(bool value)
    {
        // Si le tableau n'est pas assigné, ne crashe pas
        if (fracturedGroups == null)
            return;

        // Active/désactive chaque groupe si non-null
        for (int i = 0; i < fracturedGroups.Length; i++)
        {
            if (fracturedGroups[i] != null)
                fracturedGroups[i].SetActive(value);
        }
    }

    private void OnDestroy()
    {
        // désabonne proprement (évite callbacks sur objet détruit)
        if (health != null)
            health.OnDamaged -= OnDamaged;
    }
}
