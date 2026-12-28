using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PlaneVisibility : MonoBehaviour
{
    [SerializeField] ARPlaneManager planeManager;
    [SerializeField] bool showWhileBlueBuilds = true;   // untick for the final recording

    float next;

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.5f;

        // dots are useful before the match and while Blue places devices; hidden otherwise
        bool visible = showWhileBlueBuilds &&
                       (!GameActions.InGame || (GameActions.IsBlue && GameActions.Phase == "build"));
        planeManager.SetTrackablesActive(visible);
    }
}