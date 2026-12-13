using UnityEngine;

public class EndTrick : StateMachineBehaviour
{
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        Debug.Log("Tricks: OnStateExit ejecutado");
        PlayerController04Tricks tricks = animator.transform.root.GetComponentInChildren<PlayerController04Tricks>(true);
        if (tricks != null) {  tricks.EndTrick(); }
    }
}