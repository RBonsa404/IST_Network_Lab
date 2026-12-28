using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// Partie gardée au début de chaque étape : l'histoire, l'heure, et la place de chaque cordon.
[Serializable]
public class Sauvegarde
{
    [Serializable] public class Fil { public string nom, a, b, etiquette; public Vector3[] points, pos; public Quaternion[] rot; public float angle; public bool teste; }
    public int version = 2, scene, heros, sansTest, coupures, priseLue; public string prenom = "", heure = "", coupe, prise; public float minutes, lacet, porteCoffret, porteLocal; public Vector3 joueur; public bool bandeau, carnet, porteLocalFermee; public float[] coupure; public string[] notes = { }, vus = { }; public List<Fil> fils = new(); public Fil secteur;
    public static Sauvegarde EnCours; public static string Ailleurs; /* essais : ne touche pas à la partie du joueur */ static string Chemin => Ailleurs != null ? Path.Combine(Ailleurs, "partie.json") : Path.Combine(Application.persistentDataPath, "partie.json");
    public static Sauvegarde Lire() { try { if (!File.Exists(Chemin)) return null; var s = JsonUtility.FromJson<Sauvegarde>(File.ReadAllText(Chemin)); return s != null && s.version == 2 && s.scene is >= 1 and <= 6 ? s : null; } catch (Exception e) { Debug.LogWarning("Partie illisible : " + e.Message); return null; } }
    public void Garder() { try { var t = Chemin + ".neuf"; File.WriteAllText(t, JsonUtility.ToJson(this)); if (File.Exists(Chemin)) File.Replace(t, Chemin, null); else File.Move(t, Chemin); if (Ailleurs != null) File.Copy(Chemin, Path.Combine(Ailleurs, $"partie-{scene}.json"), true); } catch (Exception e) { Debug.LogWarning("Partie non gardée : " + e.Message); } }
    public static void Effacer() { try { File.Delete(Chemin); } catch (Exception e) { Debug.LogWarning(e.Message); } }
    /// Adresse d'un objet dans la scène, stable d'un lancement à l'autre.
    public static string Cle(Transform t) { var s = ""; for (; t; t = t.parent) s = "/" + t.name + (t.parent ? "#" + t.GetSiblingIndex() : "") + s; return s; }
    public static Fil Lever(CableSouple c, Branchement b) { if (Main.Bras.TryGetValue(c, out var o)) return new Fil { nom = Cle(c.transform), points = o.points, pos = o.pos, rot = o.rot, angle = o.angle }; /* porté au bras : on garde sa place d'avant */ c.Memoriser(); return new Fil { nom = Cle(c.transform), points = c.memoire, pos = c.memPos, rot = c.memRot, angle = c.memAngle, a = b && b.Port(0) && b.Enclenche(0) ? Cle(b.Port(0).transform) : null, b = b && b.Port(1) && b.Enclenche(1) ? Cle(b.Port(1).transform) : null }; }
    public static void Remettre(Fil f, CableSouple c) { Main.Bras.Remove(c); c.memoire = f.points; c.memPos = f.pos; c.memRot = f.rot; c.memAngle = f.angle; c.Reposer(); }
}
