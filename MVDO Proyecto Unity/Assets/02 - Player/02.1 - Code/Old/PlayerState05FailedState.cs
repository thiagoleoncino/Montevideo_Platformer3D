using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Implementation;
using OLDLightbug.CharacterControllerPro.Demo;
using System;
using System.Collections.Generic;
using UnityEngine.TextCore.Text;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;
using PathCreation;
using Unity.VisualScripting;
using UnityEditor;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState05FailedState : CharacterState
    {
        public bool animationEnded;

        public normalVerticalParameters basicVerticalMovementParameters = new normalVerticalParameters();
        private PlayerController02Gravity gravityController;

        protected override void Awake()
        {
            base.Awake();
        }
        public override bool CheckEnterTransition(CharacterState fromState)
        {
            animationEnded = false;

            // Detener completamente el movimiento al entrar
            CharacterActor.Velocity = Vector3.zero;

            return base.CheckEnterTransition(fromState);
        }

        public override void CheckExitTransition()
        {
            if (animationEnded)
            {
                CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>();
            }
        }

        public override void UpdateBehaviour(float dt)
        {
            ProcessGravity(dt);

            Animator animator = CharacterActor.Animator;
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.normalizedTime >= 1f && !animator.IsInTransition(0))
            {
                animationEnded = true;
            }
        }

        protected virtual void ProcessGravity(float dt)
        {
            //Updates the internal values ​​of the jump and gravity systems
            //gravityController.UpdateJumpParameters();
            float gravityMultiplier = 1f;

            //Calculates the gravity by multiplying the base gravity by the multiplier
            float gravity = gravityMultiplier * gravityController.playerGravity.gravityForce;

            //Gravity is applied downwards
            if (!CharacterActor.IsStable)
                CharacterActor.VerticalVelocity += CustomUtilities.Multiply(-CharacterActor.Up, gravity, dt);
        }

    }

}