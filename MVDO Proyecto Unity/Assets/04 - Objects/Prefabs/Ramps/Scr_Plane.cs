using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Scr_Plane : MonoBehaviour
{
    private Scr_HalfPipe scr_HalfPipe;
    public bool planeDetected;
    private Coroutine turnOffCoroutine;

    // Start is called before the first frame update
    void Start()
    {
        scr_HalfPipe = GetComponentInParent<Scr_HalfPipe>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            planeDetected = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            planeDetected = false;
        }
    }

    private IEnumerator TurnOffAfterDelay()
    {
        yield return new WaitForSeconds(0.5f);
        scr_HalfPipe.TurnOffPlane();
    }
}
