using UnityEngine;
using Reusable.RotationPlayback;
public class RotationTimelineExample : MonoBehaviour
{
    AngularRotationTimeline timeline;
    System.Numerics.Quaternion initial;
    float elapsed;
    void Start()
    {
        var q = transform.rotation;
        initial = new System.Numerics.Quaternion(q.x,q.y,q.z,q.w);
        var omega = new AngularVelocity(0,0,System.Math.PI);
        timeline = new AngularRotationTimeline(new[]{new AngularVelocitySegment(0,2,omega,omega)},2);
    }
    void Update()
    {
        elapsed += Time.deltaTime;
        var q = timeline.Evaluate(Mathf.Clamp(elapsed,0,2), initial);
        transform.rotation = new Quaternion(q.X,q.Y,q.Z,q.W);
    }
}
