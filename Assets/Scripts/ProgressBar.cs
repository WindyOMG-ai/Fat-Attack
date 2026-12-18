using UnityEngine;
using UnityEngine.UI;

public class ProgressBar : MonoBehaviour
{
    public Image bar;
    public FatTracker fatTracker;

    private void Awake()
    {
        if (bar == null)
            bar = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (fatTracker != null)
            fatTracker.OnCaloriesChanged += UpdateBar;
    }

    private void OnDisable()
    {
        if (fatTracker != null)
            fatTracker.OnCaloriesChanged -= UpdateBar;
    }

    private void Start()
    {
        if (fatTracker != null)
            UpdateBar(fatTracker.CurrentCalories);
    }

    private void UpdateBar(float currentCalories)
    {
        if (bar == null || fatTracker == null || fatTracker.caloriesForDeath <= 0f)
            return;

        bar.fillAmount = Mathf.Clamp01(currentCalories / fatTracker.caloriesForDeath);
    }
}