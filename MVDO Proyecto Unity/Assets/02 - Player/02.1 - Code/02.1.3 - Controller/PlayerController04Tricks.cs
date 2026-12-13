using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;

using UnityEngine;

public class PlayerController04Tricks : MonoBehaviour
{
    enum TrickActions
    {
        None,
        QuickTrick1,
        InputTrick1,
        SpecialTrick1
    }

    //Components
    private PlayerScript06TrickInputReader trickInput;
    private PlayerController01Velocity velocity;
    private PlayerController08Animations animationController;

    [Header("Trick Type")]
    [SerializeField] private TrickActions trickAction;
    [Space][Header("Trick bool")]
    public bool playerCanTrick = true;
    public bool playerIsTricking;
    public bool failTrick;

    // Neutral = 0
    // Up = 1, UpRight = 2, Right = 3, DownRight = 4
    // Down = 5, DownLeft = 6, Left = 7, UpLeft = 8
    readonly int[] patternT1 = { 1 };
    readonly int[] patternT2 = {1, 5};
    readonly int[] patternT3 = { 1, 2, 3, 4, 5, 6, 7, 8 };

    void OnEnable()
    {
        if (trickInput == null) return;

        trickInput.SetPatterns(new int[][] {patternT1, patternT2, patternT3 });

        trickInput.OnPatternDetected += OnPatternDetected;
        trickInput.OnCircleDetected += OnCircleDetected;
    }

    void OnDisable()
    {
        if (trickInput == null) return;

        trickInput.OnPatternDetected -= OnPatternDetected;
        trickInput.OnCircleDetected -= OnCircleDetected;
    }

    private void Awake()
    {
        velocity = GetComponent<PlayerController01Velocity>();
        animationController = transform.parent.GetComponentInChildren<PlayerController08Animations>();
        trickInput = transform.parent.GetComponentInChildren<PlayerScript06TrickInputReader>();
    }

    void Update()
    {
        if (animationController.playerAnimator != null)
        {
            animationController.playerAnimator.SetBool("isTricking", playerIsTricking);
            animationController.playerAnimator.SetFloat("TrickId", (float)trickAction);
        }
    }

    void OnPatternDetected(int patternIndex)
    {
        if (!CanExecuteTrick()) return;

        switch (patternIndex)
        {
            case 0: ExecuteTrick(TrickActions.QuickTrick1); break;
            case 1: ExecuteTrick(TrickActions.InputTrick1); break;
            case 2: ExecuteTrick(TrickActions.SpecialTrick1); break;
        }
    }

    void OnCircleDetected()
    {
        if (!CanExecuteTrick()) return;
        ExecuteTrick(TrickActions.SpecialTrick1);
    }

    bool CanExecuteTrick()
    {
        if (!playerCanTrick || playerIsTricking || velocity == null)
            return false;

        return !velocity.playerSurface.playerInTheGround;
    }

    void ExecuteTrick(TrickActions trick)
    {
        if (playerIsTricking) return;

        playerIsTricking = true;
        trickAction = trick;
    }

    public void EndTrick()
    {
        playerIsTricking = false;
        trickAction = TrickActions.None;
        failTrick = false;
    }
}