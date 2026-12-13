using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScrSpring : MonoBehaviour
{
    public float springForce = 10f;
    public Vector3 springDir => Quaternion.Euler(0f, 0f, 0f) * transform.forward;

    private void OnDrawGizmos()
    {
        //Direction Line
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + springDir.normalized * springForce);
    }
}
