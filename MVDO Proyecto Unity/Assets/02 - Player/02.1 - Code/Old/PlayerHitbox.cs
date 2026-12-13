using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHitbox : MonoBehaviour
{
    public bool ataqueExitoso;
    public List<string> tagsValidos = new List<string>()
    {
        "Enemy",
        "Box"
    };


    private void OnTriggerEnter(Collider other)
    {
        if (ataqueExitoso) return;

        if (tagsValidos.Contains(other.tag))
        {
            ataqueExitoso = true;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (ataqueExitoso) return;

        if (tagsValidos.Contains(other.tag))
        {
            ataqueExitoso = true;
        }
    }

    public void ResetHit()
    {
        ataqueExitoso = false;
    }

}
