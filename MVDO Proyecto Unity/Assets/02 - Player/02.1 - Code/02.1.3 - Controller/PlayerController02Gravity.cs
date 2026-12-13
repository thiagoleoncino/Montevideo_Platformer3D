using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;
using Lightbug.Utilities;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.ProBuilder;


namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerController02Gravity : MonoBehaviour
    {
        private CharacterActor characterActor;
        [HideInInspector] public MaterialController materialController;

        [Space] [Header("Gravity Parameters")] //Current player variables
        public float currentPlayerVerticalForce;
        public gravityParameters playerGravity = new gravityParameters();

        [Space] [Header("Jumps Parameters")] //Current player variables
        public int currentPlayerAvailableJumps;
        public jumpParameters playerJump = new jumpParameters();

        private float tapJumpDuration = 0.15f;
        private float tapJumpTimer = 0f;
        private InputSystemHandler inputHandler;
        private InputActionAsset inputActions;
        private InputAction jumpButton;

        private void Awake()
        { 
          materialController = GetComponentInChildren<MaterialController>();
          inputHandler = transform.parent.GetComponentInChildren<InputSystemHandler>();
          inputActions = inputHandler.inputActionsAsset;
        }

        public void Initialize( CharacterActor actor, MaterialController material)
        { characterActor = actor; materialController = material; }

        //Normal State Gravity
        public void ApplyBasicGravity(float dt)
        {
            float gravityMultiplier = 1f;

            if (materialController != null) { gravityMultiplier = characterActor.LocalVelocity.y >= 0 ? materialController.CurrentVolume.gravityAscendingMultiplier : materialController.CurrentVolume.gravityDescendingMultiplier; }

            float finalGravity = playerGravity.gravityForce * gravityMultiplier;
            if (!characterActor.IsStable) { characterActor.VerticalVelocity += -characterActor.Up * finalGravity * dt; }
        }

        //Intertia Gravity
        public void ApplyInertiaGravity(float stickForce, Vector3 groundNormal, float dt)
        {
            float gravityMultiplier = 1f;

            if (materialController != null && materialController.CurrentVolume != null)
            { gravityMultiplier = characterActor.LocalVelocity.y >= 0 ? materialController.CurrentVolume.gravityAscendingMultiplier : materialController.CurrentVolume.gravityDescendingMultiplier;}

            Vector3 globalGravity = -characterActor.Up * (playerGravity.gravityForce * gravityMultiplier);

            if (characterActor.IsStable)
            {
                characterActor.Velocity += -groundNormal * stickForce * dt;

                Vector3 slopeParallel = Vector3.ProjectOnPlane(globalGravity, groundNormal);

                if (Vector3.Dot(groundNormal, characterActor.Up) < 0.1f)
                    characterActor.Velocity += globalGravity * dt;
                else
                    characterActor.Velocity += slopeParallel * dt;
            }
            else { characterActor.Velocity += globalGravity * dt; }
        }

        //Handle character teleportation and resets the direction is looking 
        private void OnEnable()
        {
            //Jump button 
            jumpButton = inputActions.FindAction("Jump", true);
            jumpButton.Enable();
            jumpButton.performed += JumpButtonPerformed;
            jumpButton.canceled += JumpButtonCanceled;
        }

        private void OnDisable()
        {
            jumpButton.Disable();
            jumpButton.performed -= JumpButtonPerformed;
            jumpButton.canceled -= JumpButtonCanceled;
        }

        private void Update()
        {
            //Tap Jump Input
            if (playerJump.tapJumpInput)
            {
                tapJumpTimer -= Time.deltaTime;
                if (tapJumpTimer <= 0f) { playerJump.tapJumpInput = false; }
            }
            else { tapJumpTimer = tapJumpDuration; }
        }

        //Jump Input
        private void JumpButtonPerformed(InputAction.CallbackContext ctx)
        {
            if (ctx.interaction is HoldInteraction)
            {
                playerJump.holdJumpInput = true;
                playerJump.tapJumpInput = false;
            }
            else if (ctx.interaction is TapInteraction)
            {
                playerJump.tapJumpInput = true;
                playerJump.holdJumpInput = false;
            }
        }
        private void JumpButtonCanceled(InputAction.CallbackContext ctx)
        {
            playerJump.holdJumpInput = false;
            // tapJumpInput = false;
        }
    }
}