using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

public class PlayerController03Attacks : MonoBehaviour
{
    //Attack Action Enumeration
    enum AttackActions
    {
        None,       // 0
        Attack1,    // 1
        Attack2,    // 2
        Attack3,    // 3
        Attack4,    // 4
        AirAttack1, // 5
    }
    
    [Header("Hitbox")] //Components
    public PlayerHitbox attackHitbox;
    private PlayerController08Animations animationController;

    [Space] [Header("Attack Type")]
    [SerializeField] private AttackActions attackAction;
    [Space][Header("Attack Bools")]
    public bool playerCanGroundAttack;
    public bool playerCanAirAttack;
    [Space]
    public bool playerIsAttacking;
    public bool successAttack;
    [Space]
    public bool canCombo;
    public bool canGroundRebound;
    public bool canAirRebound;



    private void Awake()
    {
        animationController = transform.parent.GetComponentInChildren<PlayerController08Animations>();
    }

    //Update is called every frame
    private void Update()
    {
        //Animator variable
        animationController.playerAnimator.SetBool("isAttacking", playerIsAttacking);
        //currentAnimator.SetBool("isTricking", playerIsTricking);

        //Execute update only if player isnt attacking
        if (!playerIsAttacking) return; 

        //Success attack depends on the hitbox
        successAttack = attackHitbox.ataqueExitoso;

        //Executes EndAttack at the end of the attack animation
        AnimatorStateInfo stateInfo = animationController.playerAnimator.GetCurrentAnimatorStateInfo(0);
        if (!animationController.playerAnimator.IsInTransition(0) && stateInfo.normalizedTime >= 1f) { EndAttack(); }
    }

    //Player attack function
    public void PlayAttackGround(CharacterActions charAction)
    {
        //Corresponding attack
        switch (attackAction)
        {
            case AttackActions.None: if (charAction.action.Started)  ExecuteAttack(AttackActions.Attack1); break;
            case AttackActions.Attack1: if (successAttack && charAction.action.Started) ExecuteAttack(AttackActions.Attack2); break;         
            case AttackActions.Attack2: 
                if (successAttack && charAction.action.Started) ExecuteAttack(AttackActions.Attack3);
                else if (successAttack && charAction.jump.Started) ExecuteAttack(AttackActions.Attack4); break;
        }
    }

    public void PlayAttackAir(CharacterActions charAction, bool grounded)
    {
        if (grounded)
        {
            EndAttack();
            return;
        }

        //Corresponding attack
        switch (attackAction)
        {
            case AttackActions.None: if (charAction.action.Started) ExecuteAttack(AttackActions.AirAttack1); break;
        }
    }

    //Execute the attack function
    private void ExecuteAttack(AttackActions attack)
    {
        //Restart animation and Hitbox
        animationController.playerAnimator.Play(animationController.playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash, 0, 0f);
        attackHitbox.ataqueExitoso = false;
        canGroundRebound = true; canAirRebound = true;

        //Set attack flag, action and animator id
        playerIsAttacking = true;
        attackAction = attack; animationController.playerAnimator.SetFloat("AttackId", (int)attack);
    }

    //End attack function
    public void EndAttack()
    {
        //Remove attack flags, Action and Id
        attackHitbox.ataqueExitoso = false; playerIsAttacking = false; successAttack = false;
        canGroundRebound = false; canAirRebound = false;
        attackAction = AttackActions.None;
        animationController.playerAnimator.SetFloat("AttackId", 0);
    }

}