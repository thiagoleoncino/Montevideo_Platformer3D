using Lightbug.CharacterControllerPro.Core;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController07Meters : MonoBehaviour
{
    public static PlayerController07Meters instance;

    [Header("Life Meter")]
    public Image lifeImageUI;
    public float currentLifeAmount;
    public float maxLifeAmount = 100f;

    [Space][Header("Turbo Meter")]
    public Slider turboSlider;
    public float currentTurboAmount;
    public float maxTurboAmount;
    
    [Space] [Header("Coins")]
    public int currentCoins;
    public TMP_Text coinNumberUI;

    // Start is called before the first frame update
    void Start()
    {
        instance = this;

        currentTurboAmount = maxTurboAmount;

        turboSlider.minValue = 0f;
        turboSlider.maxValue = maxTurboAmount;
        turboSlider.value = currentTurboAmount;

        currentLifeAmount = maxLifeAmount;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        currentTurboAmount = Mathf.Clamp(currentTurboAmount, 0f, maxTurboAmount);
        turboSlider.value = currentTurboAmount;
        UpdateLifeColor();
    }

    private void UpdateLifeColor()
    {
        Color32 green = new Color32(36, 255, 0, 255);   // #24FF00
        Color32 yellow = new Color32(255, 251, 0, 255); // #FFFB00
        Color32 red = new Color32(255, 38, 0, 255);     // #FF2600

        float lifePercent = Mathf.Clamp01(currentLifeAmount / 100f);

        if (lifePercent > 0.5f) // De verde a amarillo
        {
            float t = (lifePercent - 0.5f) / 0.5f; // Normaliza a 0-1 en este rango
            lifeImageUI.color = Color.Lerp(yellow, green, t);
        }
        else  // De rojo a amarillo
        {
            float t = lifePercent / 0.5f; // Normaliza a 0-1 en este rango
            lifeImageUI.color = Color.Lerp(red, yellow, t);
        }
    }

    public void IncreaseCoins(int amount)
    {
        currentCoins += amount;
        coinNumberUI.text = "X" + currentCoins.ToString();
    }

    public void IncreaseTurbo(int amount)
    {
        currentTurboAmount += amount;
    }
}
