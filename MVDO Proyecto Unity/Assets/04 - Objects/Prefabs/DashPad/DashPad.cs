using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DashPad : MonoBehaviour
{
    public float dashForce = 10f;
    public enum DashPadBehavior
    {
        VeloctyAndDirection,    //If object adds velocity and changes direction
        VelocityOnly,           //If object only add velocity  
    }
    [Space(5)] public DashPadBehavior dashPadBehavior;

    public Vector3 dashpadDir => Quaternion.Euler(0f, 0f, 0f) * transform.forward;

    private void OnDrawGizmos()
    {
        //Direction Line
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + dashpadDir.normalized * dashForce);
    }
}