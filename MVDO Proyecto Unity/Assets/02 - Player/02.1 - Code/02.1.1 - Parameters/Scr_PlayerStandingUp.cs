using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Scr_PlayerStandingUp : StateMachineBehaviour
{
    private PlayerScript03HurtBox hurtBox;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // Buscar la HurtBox en el Player
        if (hurtBox == null)
        {
            Transform root = animator.transform.root;
            hurtBox = root.GetComponentInChildren<PlayerScript03HurtBox>();
        }

        if (hurtBox != null)
        {
            hurtBox.enemyDetected = false;
        }
    }
}
