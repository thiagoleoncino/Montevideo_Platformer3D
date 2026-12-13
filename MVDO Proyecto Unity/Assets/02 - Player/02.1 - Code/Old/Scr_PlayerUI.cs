using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;


public class Scr_PlayerUI : MonoBehaviour
{
    public static Scr_PlayerUI instance;
    [Space] //Coin UI
    public int currentCoins;
    public TMP_Text coinNumberUI;
    [Space]//Health UI
    public int currentHealthAmount = 100;
    public Image healthImageUI;
    [Space]//Life UI
    public int currentLifeAmount;
    public TMP_Text lifeNumberUI;
    [Space]//Phone UI [Nothing yet]
    public bool isUsingPhone;
    public RectTransform phoneMenuTransform;
    [Space]//Pause and Menu UI
    public bool isGamePaused;
    public RectTransform pauseMenuTransform;
    [Space]//Player Inputs
    public InputActionAsset playerInput;

    private void Awake()
    {
        instance = this;
    }

    private void Update()
    {
        UpdateLifeColor();
        lifeNumberUI.text = currentLifeAmount.ToString();
        coinNumberUI.text = "X" + currentCoins.ToString();

        PauseMenu();
        PhoneMenu();
    }

    //Increase coin number when collecting
    public void IncreaseCoins(int amount)
    {
        currentCoins += amount;
        coinNumberUI.text = "X" + currentCoins.ToString();
    }
    
    //Change life color depending of the amount
    private void UpdateLifeColor()
    {
        Color32 green = new Color32(36, 255, 0, 255);   // #24FF00
        Color32 yellow = new Color32(255, 251, 0, 255); // #FFFB00
        Color32 red = new Color32(255, 38, 0, 255);     // #FF2600

        float lifePercent = Mathf.Clamp01(currentHealthAmount / 100f);

        if (lifePercent > 0.5f)
        {
            // De verde a amarillo
            float t = (lifePercent - 0.5f) / 0.5f; // Normaliza a 0-1 en este rango
            healthImageUI.color = Color.Lerp(yellow, green, t);
        }
        else
        {
            // De rojo a amarillo
            float t = lifePercent / 0.5f; // Normaliza a 0-1 en este rango
            healthImageUI.color = Color.Lerp(red, yellow, t);
        }
    }

    //Display pause menu
    private void PauseMenu()
    {
        if (playerInput != null)
        {
            InputAction pauseAction = playerInput.FindAction("Pause");

            if (pauseAction.triggered)
            {
                isGamePaused = !isGamePaused;
            }
        }

        if (isGamePaused)
        {
            pauseMenuTransform.anchoredPosition = new Vector2(0, 745);
            Time.timeScale = 0f;
        }
        else
        {
            pauseMenuTransform.anchoredPosition = new Vector2(0, 0);
            Time.timeScale = 1f;
        }
    }

    //Display phone menu
    private void PhoneMenu()
    {
        if (playerInput != null)
        {
            InputAction selectAction = playerInput.FindAction("Select");

            if (selectAction.triggered)
            {
                isUsingPhone = !isUsingPhone;
            }
        }

        if (isUsingPhone)
        {
            phoneMenuTransform.anchoredPosition = new Vector2(0, -245);
            phoneMenuTransform.localScale = new Vector2(15, 20);
        }
        else
        {
            phoneMenuTransform.anchoredPosition = new Vector2(795, -470);
            phoneMenuTransform.localScale = new Vector2(5, 5);
        }
    }

}