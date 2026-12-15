
using UnityEngine;

public class TriggerEffect : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] soundEffects;
    public ParticleSystem particleEffect;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Pick a random sound
            if (soundEffects.Length > 0)
            {
                int randomIndex = Random.Range(0, soundEffects.Length);

                audioSource.PlayOneShot(soundEffects[randomIndex]);
            }

            // Play particle effect
            particleEffect.Play();
        }
    }
}
