using UnityEngine;

public sealed class ImitatedAnimatorTrackingControl : ImitatedStateBehaviour
{
    public enum TrackingType { NoChange, Tracking, Animation }
    public enum Part { Head, LeftHand, RightHand, Hip, LeftFoot, RightFoot, LeftFingers, RightFingers, Eyes, Mouth }

    public TrackingType trackingHead;
    public TrackingType trackingLeftHand;
    public TrackingType trackingRightHand;
    public TrackingType trackingHip;
    public TrackingType trackingLeftFoot;
    public TrackingType trackingRightFoot;
    public TrackingType trackingLeftFingers;
    public TrackingType trackingRightFingers;
    public TrackingType trackingEyes;
    public TrackingType trackingMouth;

    protected override void Apply(ImitatedDescriptor descriptor, AnimatorStateInfo state)
    {
        descriptor.SetTracking(Part.Head, trackingHead);
        descriptor.SetTracking(Part.LeftHand, trackingLeftHand);
        descriptor.SetTracking(Part.RightHand, trackingRightHand);
        descriptor.SetTracking(Part.Hip, trackingHip);
        descriptor.SetTracking(Part.LeftFoot, trackingLeftFoot);
        descriptor.SetTracking(Part.RightFoot, trackingRightFoot);
        descriptor.SetTracking(Part.LeftFingers, trackingLeftFingers);
        descriptor.SetTracking(Part.RightFingers, trackingRightFingers);
        descriptor.SetTracking(Part.Eyes, trackingEyes);
        descriptor.SetTracking(Part.Mouth, trackingMouth);
    }
}
