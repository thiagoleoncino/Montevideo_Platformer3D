using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Implementation;
using OLDLightbug.CharacterControllerPro.Demo;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState03Attacks : CharacterState
    {
        //Script Variables
        #region

        [Header("Attack")]
        //[SerializeField] float attackBrake = 25f;
        Vector3 brakeVelocity;
        public bool animationEnded;
        [SerializeField] PlayerHitbox attackHitbox;
        public bool ataqueExitoso;

        private CharacterState previousState;
        private SharedParameters sharedVariables;

        //Movment variables
        [SerializeField] float attackDrag = 6f;          // Qué tanto frena el ataque
        [SerializeField] float redirectionStrength = 8f; // Qué tan fuerte redirige el joystick

        Vector3 attackVelocity;

        #endregion

        //Subscriptions to events or objects
        #region

        //Awake is called first
        protected override void Awake()
        { base.Awake(); }

        #endregion

        //Enter and Exit State
        #region

        //Character Behaviour for entering the State
        public override void EnterBehaviour(float dt, CharacterState fromState)
        {
            attackHitbox.ResetHit();
            animationEnded = false;
            previousState = fromState;
            attackVelocity = CharacterActor.PlanarVelocity;
        }

        //Conditions for exiting this State
        public override void CheckExitTransition()
        {
            if (!animationEnded)
                return;

            if (previousState is PlayerState02InertiaMovement)
            {
                CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>();
            }
            else
            {
                // Por defecto vuelve a movimiento normal
                CharacterStateController.EnqueueTransition<PlayerState01NormalMovement>();
            }

            animationEnded = false;
        }

        #endregion

        //Update and Bridge functions
        #region

        //Update is called every frame
        public override void UpdateBehaviour(float dt)
        {
            Animator animator = CharacterActor.Animator;
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime >= 1f && !animator.IsInTransition(0))
            {
                animationEnded = true;
            }

            ataqueExitoso = attackHitbox.ataqueExitoso;
            CharacterActor.Animator.SetBool("Contact", ataqueExitoso);

            ButtonFunction(() => CharacterActions.action.Started, "Button1");
            ButtonFunction(() => CharacterActions.interaction.Started, "Button2");

        }

        //Button detection function
        public void ButtonFunction(System.Func<bool> condition, string buttonName)
        {
            if (condition())
            {
                CharacterActor.Animator.SetBool(buttonName, true);
                attackHitbox.ResetHit();
            }
            else
            {
                CharacterActor.Animator.SetBool(buttonName, false);
            }
        }
        #endregion

        //Update animator variables
        #region

        public override void PreCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid())
                return;

            Vector2 input = CharacterActions.movement.value;

            //ROTACIÓN según el stick
            if (input.sqrMagnitude > 0.01f)
            {
                Vector3 lookDirection =
                    Vector3.ProjectOnPlane(
                        CharacterActor.transform.forward * input.y +
                        CharacterActor.transform.right * input.x,
                        CharacterActor.Up
                    ).normalized;

                CharacterActor.Forward = Vector3.Slerp(
                    CharacterActor.Forward,
                    lookDirection,
                    0.5f * dt
                );
            }

            //El momentum sigue hacia donde mira
            attackVelocity = CharacterActor.Forward * attackVelocity.magnitude;

            //Frenado (peso)
            attackVelocity = Vector3.MoveTowards(
                attackVelocity,
                Vector3.zero,
                attackDrag * dt
            );

            CharacterActor.PlanarVelocity = attackVelocity;
        }



        public override void PostCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid())
                return;
        }
        #endregion

    }
}