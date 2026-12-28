using System;
using UnityEngine;

/// Objet que le joueur peut reconnaître en le visant : son nom, son rôle, et parfois un geste.
public class Element : MonoBehaviour
{
    public string nom; [TextArea] public string role; public bool numeros; // numeros : annonce le port visé
    [NonSerialized] public string geste; [NonSerialized] public Action agir;
}
