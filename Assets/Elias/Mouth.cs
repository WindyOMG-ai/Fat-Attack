using System.Collections;
using UnityEngine;

public class Mouth : MonoBehaviour
{
    [Header("References")]
    public FatTracker fatTracker;
    public ParticleSystem munchPartSys;

    [Header("Audio")]
    public AudioClip[] munchSounds; // Lista där du kan dra in flera ljud!
    public AudioSource audioSource;

    [Header("Squash & Stretch")]
    public Transform visualToSquash;
    public float squashDuration = 0.25f;
    public Vector3 stretchScale = new Vector3(1.35f, 0.7f, 1.35f);

    private Vector3 originalScale;
    private Coroutine squashCoroutine;

    private void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null && munchPartSys != null)
            audioSource = munchPartSys.GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (visualToSquash == null)
            visualToSquash = transform;

        originalScale = visualToSquash.localScale;
    }

    private void OnTriggerEnter(Collider other)
    {
        Food food = other.GetComponent<Food>();
        if (food != null)
        {
            if (fatTracker != null)
                fatTracker.AddCalories(food.calories);

            PlayRandomMunchSound();

            if (munchPartSys != null)
            {
                munchPartSys.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                munchPartSys.Play();
            }

            if (squashCoroutine != null)
                StopCoroutine(squashCoroutine);
            squashCoroutine = StartCoroutine(SquashAndStretch());

            Destroy(food.gameObject);
        }
    }

    private void PlayRandomMunchSound()
    {
        if (audioSource == null) return;

        if (munchSounds != null && munchSounds.Length > 0)
        {
            AudioClip clip = munchSounds[Random.Range(0, munchSounds.Length)];
            if (clip != null)
                audioSource.PlayOneShot(clip);
        }
        else
        {
            audioSource.Play();
        }
    }

    private IEnumerator SquashAndStretch()
    {
        float halfTime = squashDuration * 0.5f;
        float elapsed = 0f;

        Vector3 targetScale = Vector3.Scale(originalScale, stretchScale);

        // Fas 1: Squash/Stretch utåt
        while (elapsed < halfTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfTime;
            visualToSquash.localScale = Vector3.Lerp(originalScale, targetScale, t);
            yield return null;
        }

        elapsed = 0f;

        // Fas 2: Studsa tillbaka till originalstorlek
        while (elapsed < halfTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfTime;
            visualToSquash.localScale = Vector3.Lerp(targetScale, originalScale, t);
            yield return null;
        }

        visualToSquash.localScale = originalScale;
        squashCoroutine = null;
    }
}