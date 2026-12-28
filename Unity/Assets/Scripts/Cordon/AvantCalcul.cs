using UnityEngine;

/// Avant chaque pas de calcul, remet les fiches du cordon là où le calcul les a laissées : l'affichage les avait lissées.
[DefaultExecutionOrder(-1000)]
public class AvantCalcul : MonoBehaviour { public CableSouple cable; void FixedUpdate() => cable.Rendre(); }
