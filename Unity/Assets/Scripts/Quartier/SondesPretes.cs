using System;
using UnityEngine;
using UnityEngine.Rendering;

/// La lumière des sondes est là dès la première image. Le moteur n'en charge sinon qu'une zone par image, dans l'ordre du fichier : le temps que la bonne arrive, le ciel éclaire les personnages et les meubles, et tout brille pendant une seconde.
static class SondesPretes
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Regler() => ProbeReferenceVolume.instance.loadMaxCellsPerFrame = Array.IndexOf(Environment.GetCommandLineArgs(), "-sondeslentes") < 0;
}
