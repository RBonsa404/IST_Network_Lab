using UnityEngine;

/// Horloge murale : les aiguilles suivent l'heure de l'histoire ; la trotteuse avance par bonds d'une seconde.
public class Horloge : MonoBehaviour
{
    public Transform heures, minutes, secondes;
    public void Placer(float m) { float s = Mathf.Floor(m * 60 % 60); heures.localRotation = Quaternion.Euler(0, 0, m / 60 % 12 * 30); minutes.localRotation = Quaternion.Euler(0, 0, m % 60 * 6); secondes.localRotation = Quaternion.Euler(0, 0, s * 6); }
    void Update() => Placer(HeureJeu.Minutes);
}
