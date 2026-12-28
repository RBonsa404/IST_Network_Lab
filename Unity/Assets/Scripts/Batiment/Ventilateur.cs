using UnityEngine;

/// Ventilateur de plafond : 370 tr/min au plus fort (fiche Havells Xpress HS). Le variateur mural est laissé au milieu, sinon les papiers volent.
public class Ventilateur : MonoBehaviour
{
    public const float PleinRegime = 370; public Transform tourne; [Range(0, 1)] public float allure = .5f; // hypothèse : milieu de course
    float tr; AudioSource son; static AudioClip souffle;
    void Start()
    {
        tr = PleinRegime * allure; tourne.localRotation = Quaternion.Euler(0, Random.value * 360, 0); if (!souffle) { var d = Sons.Calculer("ventilateur"); souffle = AudioClip.Create("ventilateur", d.Length, 1, 44100, false); souffle.SetData(d, 0); }
        son = gameObject.AddComponent<AudioSource>(); son.clip = souffle; son.loop = true; son.spatialBlend = 1; son.minDistance = .8f; son.maxDistance = 7; son.rolloffMode = AudioRolloffMode.Linear; son.dopplerLevel = 0; son.pitch = Random.Range(.95f, 1.05f); son.volume = 0; son.Play(); son.time = Random.value * souffle.length * .9f;
    }
    void Update()
    {
        tr = Mathf.MoveTowards(tr, PleinRegime * allure, 60 * Time.deltaTime); tourne.Rotate(0, tr * 6 * Time.deltaTime, 0, Space.Self); // un gros moteur met quelques secondes à changer d'allure
        son.volume = .22f * tr / PleinRegime * Reglages.A.ambiance;
    }
}
