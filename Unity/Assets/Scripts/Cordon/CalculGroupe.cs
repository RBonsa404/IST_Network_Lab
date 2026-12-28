using System.Collections.Generic;
using UnityEngine;

/// Calcule ensemble, à chaque pas, tous les cordons qui bougent. Passe après les branchements et les mains, qui donnent d'abord leurs consignes.
[DefaultExecutionOrder(50)]
public class CalculGroupe : MonoBehaviour
{
    static CalculGroupe un; readonly List<CableSouple> attente = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Oublier() => un = null;
    /// Créé avant la première scène : né pendant un pas, il manquerait ce pas, et chaque cordon serait inscrit deux fois.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Naitre() { if (un) return; var o = new GameObject("Calcul des cordons"); DontDestroyOnLoad(o); un = o.AddComponent<CalculGroupe>(); }
    public static void Inscrire(CableSouple c) { if (!un) Naitre(); if (un.attente.Contains(c)) { Debug.Log("CORDON inscrit deux fois : " + c.name); return; } un.attente.Add(c); }
    void FixedUpdate() { attente.RemoveAll(c => !c || !c.isActiveAndEnabled); if (attente.Count > 0) CableSouple.PasGroupe(attente, Time.fixedDeltaTime); attente.Clear(); }
}
