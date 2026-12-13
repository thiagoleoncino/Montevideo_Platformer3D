using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Implementation;
using OLDLightbug.CharacterControllerPro.Demo;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState05Fail : CharacterState
    {
        //Script Variables
        #region

        //Action States
        enum NormalAction
        {
            None,
            StumbBackwards
        }
        [SerializeField]
        [Space(5)] private NormalAction stateAction;

        //Reference to the script that stores the variables
        private PlayerController01Velocity velocityController;
        private PlayerController02Gravity gravityController;
        private PlayerController03Attacks actionController;
        private PlayerController05Interactions interactionController;

        public bool root;
        public bool end;
        public Animator characterAnimator;

        public float failAnim;
        public float recoveryAnim;

        public float rotationSpeed = 3f;
        private Transform characterTransform;
        #endregion

        //Subscriptions to events or objects
        #region

        //Awake is called first
        protected override void Awake()
        {
            base.Awake();
            velocityController = GetComponent<PlayerController01Velocity>();
            gravityController = GetComponent<PlayerController02Gravity>();
            actionController = GetComponent<PlayerController03Attacks>();
            interactionController = GetComponent<PlayerController05Interactions>();
            characterTransform = CharacterActor.transform;
        }

        private void Update()
        {
           root = CharacterStateController.UseRootMotion;
        }
        #endregion

        //Enter and Exit State
        #region

        //Character Behaviour for entering the State
        public override void EnterBehaviour(float dt, CharacterState fromState)
        {   
            CharacterActor.SetUpRootMotion(true, CharacterActor.RootMotionVelocityType.SetPlanarVelocity, true, CharacterActor.RootMotionRotationType.AddRotation);
            CharacterStateController.UseRootMotion = true;
            CharacterActor.PlanarVelocity = Vector3.zero;
            
            if(CharacterActor.IsGrounded) 
            { 
                failAnim = 1f;
                recoveryAnim = 1f;
            }
            else 
            { 
                failAnim = 2f;
                recoveryAnim = 2f;
            } 
        }

        public override void ExitBehaviour(float dt, CharacterState toState)
        {
            CharacterStateController.UseRootMotion = false;
        }

        public override void CheckExitTransition()
        {
            //if (end)

            AnimatorStateInfo stateInfo = characterAnimator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.IsName("Recovery") && stateInfo.normalizedTime >= 1f)
            {
                CharacterStateController.EnqueueTransition<PlayerState01NormalMovement>();
            }
        }

        #endregion

        //Update and Bridge functions
        #region

        //Update is called every frame
        public override void UpdateBehaviour(float dt)
        {
            ProcessVerticalMovement(dt);
            ResetRotation(dt);
        }

        void ResetRotation(float dt)
        {
            Vector3 currentRotation = characterTransform.eulerAngles;

            Quaternion targetRotation = Quaternion.Euler(
                0f,
                currentRotation.y,
                0f
            );

            characterTransform.rotation = Quaternion.Slerp(
                characterTransform.rotation,
                targetRotation,
                rotationSpeed * dt
            );
        }

        void ProcessVerticalMovement(float dt)
        {
            gravityController.ApplyBasicGravity(dt);
        }

        #endregion

        //Rotation Movement Code
        #region

        #endregion

        //Horizontal Movement Code
        #region

        #endregion

        //Vertical Movement Code
        #region

        #endregion

        //Update animator variables
        #region
        public override void PreCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetBool("Grounded", CharacterActor.IsGrounded);
        }

        public override void PostCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetFloat("FailAnim", failAnim);
            CharacterStateController.Animator.SetFloat("FailAnim", recoveryAnim);
        }
        #endregion
    }
}