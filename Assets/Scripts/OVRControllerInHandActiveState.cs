using Oculus.Interaction;
using UnityEngine;

public sealed class OVRControllerInHandActiveState : MonoBehaviour, IActiveState
{
    [SerializeField] private OVRInput.Hand hand = OVRInput.Hand.HandRight;
    [SerializeField] private bool logChanges = true;

    private bool _hasLast;
    private bool _lastActive;
    private OVRInput.ControllerInHandState _lastState;

    public bool Active
    {
        get
        {
            OVRInput.ControllerInHandState state =
                OVRInput.GetControllerIsInHandState(hand);

            bool active =
                state == OVRInput.ControllerInHandState.ControllerInHand;

            if (logChanges && (!_hasLast || active != _lastActive || state != _lastState))
            {
                _hasLast = true;
                _lastActive = active;
                _lastState = state;

                Debug.Log(
                    $"[OVRControllerInHandActiveState] hand={hand}, " +
                    $"state={state}, active={active}, t={Time.time:0.000}"
                );
            }

            return active;
        }
    }
}