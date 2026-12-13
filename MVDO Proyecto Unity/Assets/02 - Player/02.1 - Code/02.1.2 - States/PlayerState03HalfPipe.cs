using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;
using UnityEngine;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState03HalfPipe : CharacterState
    {
        //Script Variables
        #region

        //Action States
        enum HalfPipeAction
        {
            PipeJump,   //-- Pipe Jump
            Trick       //-- Doing tricks
        }

        [SerializeField]
        [Space(5)] private HalfPipeAction stateAction;

        //Reference to the Player Script
        private PlayerController01Velocity velocityController;
        private PlayerController02Gravity gravityController;
        private PlayerController03Attacks attackController;
        private PlayerController04Tricks trickController;
        private PlayerController05Interactions interactionController;

        //Reference to the Player State Variables
        public halfPipeParameters pipeParameters = new halfPipeParameters();

        Vector3 transferStartPos;
        Quaternion transferStartRotation;

        Vector3 flipForward;
        Vector3 flipAxis;

        Vector3 transferTargetNormal;
        Vector3 transferTargetPoint;

        #endregion

        //Subscriptions to events or objects
        #region

        //Awake is called first
        protected override void Awake()
        {
            base.Awake();

            velocityController = GetComponent<PlayerController01Velocity>();
            gravityController = GetComponent<PlayerController02Gravity>();
            attackController = GetComponent<PlayerController03Attacks>();
            trickController = GetComponent<PlayerController04Tricks>();
            interactionController = GetComponent<PlayerController05Interactions>();
        }

        #endregion

        //Enter and Exit State
        #region

        //Character Behaviour for entering the State
        public override void EnterBehaviour(float dt, CharacterState fromState)
        {
            //Debug.Log("ENTER HALF PIPE");
            stateAction = HalfPipeAction.PipeJump;
            velocityController.desiredPlayerSpeed = CharacterActor.PlanarVelocity.magnitude;
            pipeParameters.playerIsRealigning = false;
            CharacterActor.ForceNotGrounded();
        }

        public override void ExitBehaviour(float dt, CharacterState fromState)
        {
            velocityController.surfaceDetection.DeactivateHalfPipe();
            trickController.failTrick = false;
            trickController.playerIsTricking = false;
            interactionController.scriptObjectDetection.forceDashpadDirection = false;
        }

        //Conditions for exiting this State
        public override void CheckExitTransition()
        {
            bool objectInteraction = (interactionController.scriptObjectDetection.springActivated || interactionController.scriptObjectDetection.forceDashpadDirection);

            //Back to Flow
            if (CharacterActor.IsGrounded || objectInteraction)
            { CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>(); }

            //Fail state
            if (interactionController.playerHit || trickController.failTrick || interactionController.playerHurtBox.groundDetected)
            { CharacterStateController.EnqueueTransition<PlayerState05Fail>(); }
        }

        #endregion

        //Update and Bridge functions
        #region

        //Update is called every frame
        public override void UpdateBehaviour(float dt)
        {
            ResolveCombatAction();
            ResolveInteraction();        
            HandleVariables();
            AirDirection(dt);
            ProcessGravity(dt);
        }

        //Update the necessary variables
        protected virtual void HandleVariables()
        {
            //Velocity Limits
            velocityController.VelocityLimits();

            //Update groundLayer
            RaycastHit hit;

            if (Physics.Raycast(CharacterActor.Position, -CharacterActor.Up, out hit, 2f))
            { velocityController.surfaceDetection.groundLayer = LayerMask.LayerToName(hit.collider.gameObject.layer);}
            else { velocityController.surfaceDetection.groundLayer = "Default"; }

            //Fake grounded on halfpipe
            if (velocityController.surfaceDetection.groundLayer == "Half Pipe")
            { CharacterActor.ForceGrounded(); }

            attackController.playerCanGroundAttack = false;
            attackController.playerCanAirAttack = (stateAction == HalfPipeAction.PipeJump) && !trickController.playerIsTricking;

            //Turbo activation
            velocityController.AddTurbo(CharacterActor, CharacterActions.turbo.value);
            if (CharacterActions.interaction.Started) { velocityController.AddMiniTurbo(CharacterActor, velocityController.playerAcceleration.miniTurboSpeed); }
            //velocityController.HalfPipeTurbo(CharacterActor, CharacterActions.turbo.value);
        }

        void ResolveCombatAction()
        {
            //Attack
            if (attackController.playerCanAirAttack) { attackController.PlayAttackAir(CharacterActions, CharacterActor.IsGrounded); }
            
            //Rebound
            if (attackController.playerIsAttacking && attackController.successAttack)
            {
                float verticalSpeed = Vector3.Dot(CharacterActor.Velocity, CharacterActor.Up);
                float force = verticalSpeed >= 0f ? -pipeParameters.reboundForce : pipeParameters.reboundForce;
                
                //HalfPipeTurbo(CharacterActor, force);
                
                attackController.canAirRebound = false;
                Debug.Log("Ataque Half Pipe" + force);
                attackController.EndAttack();
            }
        }
        void ResolveInteraction()
        {
            //Dash Pad Interaction
            if (!interactionController.scriptObjectDetection.forceDashpadDirection)
            {
                float newSpeed = interactionController.DashPadInteraction(velocityController.desiredPlayerSpeed,CharacterActor);
                velocityController.desiredPlayerSpeed = newSpeed;
            }
        }
        #endregion

        //Direction Movement Code
        #region

        //State Air direction function
        void AirDirection(float dt)
        {
            //Halfpipe direction functions
            StickToHalfpipe(); ProcessPlanarMovement(dt);

            if (pipeParameters.playerIsRealigning) return;
            
            //Normal air direction handling
            Vector3 planarVelocity = CharacterActor.PlanarVelocity;
            if (planarVelocity.sqrMagnitude > 0.001f)
            {
                Vector3 forward = planarVelocity.normalized;
                CharacterActor.SetRotation(forward, CharacterActor.Up);
            }
        }
        
        void ProcessPlanarMovement(float dt)
        {
            // Actualizar la velocidad real.
            velocityController.currentPlayerSpeed = CharacterActor.PlanarVelocity.magnitude;

            // Obtener la dirección actual proyectada sobre el plano.
            Vector3 direction = Vector3.ProjectOnPlane(CharacterActor.PlanarVelocity, CharacterActor.Up).normalized;

            // Si no hay movimiento, utilizar el Forward del personaje.
            if (direction.sqrMagnitude < 0.001f)
            { direction = Vector3.ProjectOnPlane(CharacterActor.Forward, CharacterActor.Up).normalized; }

            if (direction.sqrMagnitude < 0.001f) return;

            // Velocidad objetivo.
            Vector3 targetPlanarVelocity = direction * velocityController.desiredPlayerSpeed;

            // Aplicar aceleración y desaceleración.
            velocityController.SetMotionValues(CharacterActor, targetPlanarVelocity);

            // Aproximar la velocidad real a la deseada.
            velocityController.ApplyVelocitySubstepped(CharacterActor, targetPlanarVelocity, velocityController.currentPlayerMotion.currentAngleMultiplier, dt);
        }

        //Stick to Half Pipe Plane
        void StickToHalfpipe()
        {
            float minHalfpipeStickSpeed = 8f;

            //Min velocity to activate the halfpipe
            if (CharacterActor.Velocity.magnitude < minHalfpipeStickSpeed) return;

            //Defines the half pipe plane
            Vector3 planeNormal = velocityController.surfaceDetection.halfPipeTrayectory.transform.up;

            Vector3 planePoint = velocityController.surfaceDetection.halfPipeTrayectory.transform.position;

            Vector3 up = CharacterActor.Up;

            //Pivot point
            float feetOffset = 0f;
            Vector3 feetPoint = CharacterActor.Position - up;

            //Distance from pivot to the plane
            float distance = Vector3.Dot(feetPoint - planePoint, planeNormal);

            //Project pivot onto the plane
            Vector3 projectedFeet = feetPoint - planeNormal * distance;

            //Rebuild pivot position
            CharacterActor.Position = projectedFeet + up * feetOffset;

            //Project velocity to the plane
            Vector3 planarVelocity = Vector3.ProjectOnPlane(CharacterActor.Velocity, planeNormal);
            CharacterActor.Velocity = planarVelocity;

            //Maintain orientation [OVERRIDE]
            CharacterActor.Up = planeNormal;
        }

        #endregion

        //Vertical Movement Code
        #region

        //Applies gravity
        public virtual void ProcessGravity(float dt)
        {
            Vector3 globalGravity = Vector3.down * gravityController.playerGravity.gravityForce;
            CharacterActor.Velocity += globalGravity * dt;
        }

        #endregion
    }
}