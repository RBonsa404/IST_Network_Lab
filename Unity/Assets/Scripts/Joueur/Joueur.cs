using UnityEngine;
using Input = Entree;

/// Déplacement à la première personne : marche, pas rapide, accroupi. ZQSD, WASD ou flèches ; souris pour regarder.
[DefaultExecutionOrder(-50)] // le regard bouge avant la main : sinon l'objet tenu a une image de retard
[RequireComponent(typeof(CharacterController))]
public class Joueur : MonoBehaviour
{
    public Transform tete; public float marche = 1.4f, rapide = 2.6f, sensibilite = 1.6f, oeilDebout = 1.62f, oeilAccroupi = .95f; // m/s et m : allures et tailles usuelles, hypothèses
    public bool bloque; public bool Accroupi { get; private set; }
    CharacterController c; Main main; float lacet, tangage, chute; Vector3 allure;

    public const int Couche = 2; // Ignore Raycast : reconnaît le corps du joueur, sans changer les visées (elles prennent toutes les couches)
    void Awake() => gameObject.layer = Couche;
    void Start() { c = GetComponent<CharacterController>(); lacet = transform.eulerAngles.y; tangage = Mathf.DeltaAngle(0, tete.localEulerAngles.x); Capturer(!bloque); }
    public static void Capturer(bool oui) { Cursor.lockState = oui ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !oui; }
    static float Axe(Geste plus, Geste moins) => (Touches.Tenue(plus) ? 1 : 0) - (Touches.Tenue(moins) ? 1 : 0); float pas_;

    void Update()
    {
        if (bloque || Ecrans.Bloque) return;
        if (!Ecrans.Actif && !SalleReseau.Actif && Input.GetKeyDown(KeyCode.Escape)) Capturer(false); else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) Capturer(true);
        Vector2 m = Cursor.lockState == CursorLockMode.Locked ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * sensibilite * Reglages.A.souris : Vector2.zero; if (Reglages.A.inverser) m.y = -m.y; main ??= GetComponent<Main>(); if (Input.GetMouseButton(1)) m *= .36f; if (main && main.SurPort) m *= Manette.Active ? .55f : .8f; // de près, ou devant un port : le regard va plus doucement
        lacet += m.x; tangage = Mathf.Clamp(tangage - m.y, -85, 85); Avancer(new Vector2(Axe(Geste.Droite, Geste.Gauche), Axe(Geste.Avancer, Geste.Reculer)) + Manette.Marche, Touches.Tenue(Geste.Courir), Touches.Tenue(Geste.Accroupi), Time.deltaTime);
    }

    public void Regarder(float l, float t) { lacet = l; tangage = t; }
    public void Avancer(Vector2 d, bool vite, bool bas, float dt)
    {
        c ??= GetComponent<CharacterController>(); transform.rotation = Quaternion.Euler(0, lacet, 0); tete.localRotation = Quaternion.Euler(tangage, 0, 0);
        bool plafond = Accroupi && !bas && Physics.SphereCast(transform.position + Vector3.up * .5f, c.radius * .9f, Vector3.up, out _, 1.2f, ~0, QueryTriggerInteraction.Ignore); Accroupi = bas || plafond; float h = Mathf.MoveTowards(c.height, Accroupi ? 1.1f : 1.75f, 3 * dt); c.height = h; c.center = Vector3.up * (h / 2); tete.localPosition = Vector3.up * Mathf.Lerp(oeilAccroupi, oeilDebout, (h - 1.1f) / .65f);
        Vector3 v = transform.rotation * new Vector3(d.x, 0, d.y); if (v.sqrMagnitude > 1) v.Normalize(); allure = Vector3.MoveTowards(allure, v * (Accroupi ? marche * .5f : vite ? rapide : marche), 9 * dt); chute = c.isGrounded ? -1 : chute + Physics.gravity.y * dt; c.Move((allure + Vector3.up * chute) * dt); { float va = new Vector2(c.velocity.x, c.velocity.z).magnitude; pas_ += va * dt / .72f; tete.localPosition += Vector3.up * (Mathf.Sin(pas_ * 2 * Mathf.PI) * .011f * Mathf.Clamp01(va / 1.4f) * Reglages.A.balancement); } // un pas tous les 72 cm
    }
    /// On pousse comme une personne : 160 N au plus (hypothèse), jamais plus vite que l'on marche, et l'objet nous freine selon son poids.
    void Bousculer(ControllerColliderHit h)
    {
        var r = h.rigidbody; if (!r || r.isKinematic || h.moveDirection.y < -.5f) return; var n = -h.normal; n.y = 0; if (n.sqrMagnitude < .2f) return; n.Normalize(); float veut = Vector3.Dot(allure, n); if (veut < .05f) return;
        var ou = new Vector3(h.point.x, Mathf.Min(h.point.y, r.worldCenterOfMass.y + .12f), h.point.z); float va = Mathf.Max(0, Vector3.Dot(r.GetPointVelocity(ou), n)), elan = Mathf.Min((veut - va) * r.mass, 160 * Time.deltaTime); if (elan > 0) r.AddForceAtPosition(n * elan, ou, ForceMode.Impulse);
        allure -= n * Mathf.Max(0, veut - Mathf.Max(va, .35f)) * Mathf.Clamp01(r.mass / 25);
    }
    void OnControllerColliderHit(ControllerColliderHit h) { Bousculer(h); var p = h.collider.GetComponentInParent<PorteBattante>(); if (p) for (int i = 0; i < p.vantaux.Length; i++) if (h.transform.IsChildOf(p.vantaux[i].axe) && p.Angle(i) > 2) p.Pousser(i, 18 * CotePorte(p, i, transform.position)); }
    /// +1 si la poussée depuis cet endroit ouvre davantage, -1 si elle referme.
    public static float CotePorte(PorteBattante p, int i, Vector3 d) { var a = p.vantaux[i].axe; Vector3 centre = Vector3.zero; int n = 0; foreach (var c in a.GetComponentsInChildren<Collider>()) { centre += c.bounds.center; n++; } if (n == 0) return 1; Vector3 bras = centre / n - a.position, rot = Vector3.Cross(Vector3.up * p.vantaux[i].sens, bras); return Vector3.Dot(rot, centre / n - d) > 0 ? 1 : -1; }
}
