using UnityEngine;
using UnityEngine.SceneManagement;

/// Un objet qui tombe, qu'on heurte ou qui racle le sol s'entend, selon sa matière, son poids et sa vitesse.
public class Choc : MonoBehaviour
{
    Rigidbody r; string son; float dernier, racle, pret; Vector3 avant;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Brancher() { SceneManager.sceneLoaded += (_, _) => Poser(); Poser(); }
    static void Poser() { foreach (var r in FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!r.GetComponent<Choc>() && !r.GetComponent<Personnage>()) r.gameObject.AddComponent<Choc>(); }
    void Awake() { r = GetComponent<Rigidbody>(); var c = GetComponentInChildren<Collider>(true); string m = c && c.sharedMaterial ? c.sharedMaterial.name.ToLowerInvariant() : ""; son = m.Contains("metal") || m.Contains("acier") ? "choc_metal" : m.Contains("melamine") || m.Contains("bois") ? "choc_bois" : "choc_plastique"; pret = Time.time + 2; /* la scène finit de se poser : rien à entendre */ }
    void OnCollisionEnter(Collision c)
    {
        if (Time.time < pret || Time.time - dernier < .12f || !r || r.isKinematic) return; float v = 0; for (int i = 0; i < c.contactCount; i++) v = Mathf.Max(v, Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(i).normal))); if (v < .25f) return;
        dernier = Time.time; Sons.Jouer(son, Mathf.Clamp(v * Mathf.Sqrt(Mathf.Max(.02f, r.mass)) / 6, .06f, 1), c.contactCount > 0 ? c.GetContact(0).point : transform.position);
    }
    void OnCollisionStay(Collision c)
    {
        if (Time.time < racle || Time.time < pret || r.isKinematic || r.mass < 2) return; var v = r.linearVelocity; v.y = 0; if (v.magnitude < .25f || Mathf.Abs(r.linearVelocity.y) > .3f) return; racle = Time.time + .55f; Sons.Jouer("chaise", Mathf.Clamp01(v.magnitude * .5f), transform.position);
    }
}
