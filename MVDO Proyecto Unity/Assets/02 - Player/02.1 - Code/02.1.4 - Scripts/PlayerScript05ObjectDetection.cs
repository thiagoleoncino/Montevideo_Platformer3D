using Lightbug.CharacterControllerPro.Demo;
using PathCreation;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerScript05ObjectDetection : MonoBehaviour
{
    [Header("Spring Detection")]
    public bool springActivated;
    public float springForce;
    [HideInInspector] public Vector3 springDir;

    [Space(5)][Header("DashPad Detection")]
    public bool dashpadActivated;
    [HideInInspector] public Vector3 dashpadDir;
    public float dashpadForce;
    public bool forceDashpadDirection;

    [Space(5)][Header("Rail Detection")]
    public PathCreator railPathObjective;
    private PlayerState04BalanceMovement playerRailState;
    public bool isRailClosed;

    private void Awake() { playerRailState = GetComponentInParent<PlayerState04BalanceMovement>(); }

    private void OnTriggerStay(Collider other)
    {
        PathCreator path = other.GetComponentInParent<PathCreator>();
        if (path != null)
        {
            railPathObjective = path;
            isRailClosed = path.bezierPath.IsClosed;
        }

        if (other.CompareTag("SpringObject"))
        {
            ScrSpring springScript = other.GetComponent<ScrSpring>();
            springActivated = true;
            springForce = springScript.springForce;
            springDir = springScript.springDir;
        }

        if (other.CompareTag("DashObject"))
        {
            DashPad dashScript = other.GetComponent<DashPad>();
            dashpadActivated = true;
            forceDashpadDirection = dashScript.dashPadBehavior == DashPad.DashPadBehavior.VeloctyAndDirection;
            dashpadForce = dashScript.dashForce;
            
            float direction = other.transform.eulerAngles.y;
            dashpadDir = other.GetComponent<DashPad>().dashpadDir;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PathCreator path = other.GetComponentInParent<PathCreator>();
        if (path != null && !playerRailState.isRailGrinding)
        {
            railPathObjective = null;
            isRailClosed = false;
        }

        if (other.CompareTag("SpringObject"))
        { springActivated = false; }

        if (other.CompareTag("DashObject"))
        { dashpadActivated = false; }
    }

}