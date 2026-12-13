using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Demo;
using Lightbug.CharacterControllerPro.Implementation;
using PathCreation;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.ProBuilder;

public class PlayerScript04SurfaceDetection : MonoBehaviour
{
    [Header("Surface Layer")]
    public string groundLayer = "Default";
    public LayerMask groundMask;
    public float raycastLenght = 0.95f;
    [Space(5)]
    [Header("Half Pipe Detection")]
    public ProBuilderMesh halfPipeTrayectory;
    public ProBuilderMesh secondaryTrayectory;
    private CharacterStateController stateScriptReference;

    [HideInInspector] public Vector3 groundNormal = Vector3.up;
    [HideInInspector] public MaterialController materialController; //Adjust the movement according to the surface material

    private void Awake()
    {
        materialController = GetComponent<MaterialController>();
        stateScriptReference = transform.parent.GetComponentInChildren<CharacterStateController>();
    }

    public bool DetectSurfaceNormal(CharacterActor characterActor, float maxStepDistance, out Vector3 normal)
    {
        normal = groundNormal;

        if (characterActor == null) return false;

        if (!characterActor.IsGrounded && characterActor.NotGroundedTime > 0.1f) return false;

        Vector3 up = characterActor.Up;

        Vector3 bodySize = characterActor.BodySize;
        float radius = bodySize.x * 0.5f * 0.95f;
        float height = bodySize.y;

        Vector3 p1 = transform.position + up * (radius + 0.05f);
        Vector3 p2 = transform.position + up * (height - radius);

        RaycastHit hit;

        if (Physics.CapsuleCast(p1, p2, radius, -up, out hit, raycastLenght + maxStepDistance, groundMask, QueryTriggerInteraction.Ignore))
        { groundNormal = hit.normal; groundLayer = LayerMask.LayerToName(hit.collider.gameObject.layer); normal = groundNormal; return true;}

        return false;
    }

    public float GetMaterialSpeedMultiplier()
    {
        if (materialController == null) return 1f;
        return materialController.CurrentSurface.speedMultiplier * materialController.CurrentVolume.speedMultiplier;
    }

    private void OnTriggerStay(Collider other)
    {
        if (((1 << other.gameObject.layer) & groundMask) != 0)
        { groundLayer = LayerMask.LayerToName(other.gameObject.layer);}

        Scr_HalfPipe halfPipe = other.GetComponentInParent<Scr_HalfPipe>();
        if (halfPipe != null && halfPipe.CompareTag("Half Pipe"))
        {
            halfPipeTrayectory = halfPipe.halfPipeTrayectory;
            if (halfPipe.pipeTransfer) { secondaryTrayectory = halfPipe.secondaryTrayectory; }
        }

        //Deactivate when not in Half Pipe
        bool notInHalfPipe = groundLayer != "Half Pipe" && groundLayer != "Default";
        if (notInHalfPipe) { DeactivateHalfPipe(); }
    }

    public void DeactivateHalfPipe()
    {
        halfPipeTrayectory = null;
        secondaryTrayectory = null;
    }

}