namespace Mal.DockingAid
{
    /// <summary>The target's mating ring measured in the screen frame, in metres, before projection to pixels.</summary>
    public struct RingGeometry
    {
        /// <summary>How far ahead of the source's mating face the target's is, along the source's mating axis.</summary>
        public double Depth;

        /// <summary>How far toward screen right the target's mating face is.</summary>
        public double Right;

        /// <summary>How far toward screen up the target's mating face is.</summary>
        public double Up;

        /// <summary>The target ring's radius.</summary>
        public double RadiusMetres;

        /// <summary>The cosine of the angle between the two mating axes, off anti-parallel; 1 when face on.</summary>
        public double CosTilt;

        /// <summary>The screen-right part of the axis the target is tilted about.</summary>
        public double TiltAxisRight;

        /// <summary>The screen-up part of the axis the target is tilted about.</summary>
        public double TiltAxisUp;
    }
}
