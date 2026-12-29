using System;
using System.Linq;
using UnityEngine;

/// Progression des niveaux. Pendant un essai automatique, tout s'écrit sous un autre nom : la progression du joueur n'est ni lue ni touchée, même s'il joue au même moment.
public static class Prefs
{
    static readonly string p = Environment.GetCommandLineArgs().Any(a => a is "-ascenseur" or "-visite" or "-essai" or "-mesure" or "-calme" or "-prologue" or "-ecrans" or "-niveaux" or "-manette" or "-salle" or "-aventure" or "-tournee" or "-profil" or "-film") ? "essai." : "";
    public static int GetInt(string k, int d = 0) => PlayerPrefs.GetInt(p + k, d);
    public static void SetInt(string k, int v) => PlayerPrefs.SetInt(p + k, v);
    public static string GetString(string k, string d = "") => PlayerPrefs.GetString(p + k, d);
    public static void SetString(string k, string v) => PlayerPrefs.SetString(p + k, v);
    public static void DeleteKey(string k) => PlayerPrefs.DeleteKey(p + k);
    public static void Save() => PlayerPrefs.Save();
}
