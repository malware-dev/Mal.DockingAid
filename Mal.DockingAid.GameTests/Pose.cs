namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     An approach in the pilot's own frame: the station's connector stands a distance out along the ship connector's mating
    ///     axis, offset along the pilot's right, up and forward, and the ship is turned off true by a pitch, yaw and roll about
    ///     the pilot's axes, as the pilot would have flown it.
    /// </summary>
    public sealed class Pose
    {
        /// <summary>Creates the pose called <paramref name="name" />.</summary>
        public Pose(string name, double distance, double right = 0, double up = 0, double forward = 0, double noseUp = 0, double noseLeft = 0, double rollRight = 0)
        {
            Name = name;
            Distance = distance;
            Right = right;
            Up = up;
            Forward = forward;
            NoseUp = noseUp;
            NoseLeft = noseLeft;
            RollRight = rollRight;
        }

        /// <summary>The pose's name, as pictures are named.</summary>
        public string Name { get; }

        /// <summary>Metres between the mating faces along the ship connector's mating axis, before any offset or turn.</summary>
        public double Distance { get; }

        /// <summary>Metres the station stands towards the pilot's right.</summary>
        public double Right { get; }

        /// <summary>Metres the station stands towards the pilot's up.</summary>
        public double Up { get; }

        /// <summary>Metres the station stands towards the pilot's forward.</summary>
        public double Forward { get; }

        /// <summary>Degrees the ship's nose is pitched up from true.</summary>
        public double NoseUp { get; }

        /// <summary>Degrees the ship's nose is yawed left from true.</summary>
        public double NoseLeft { get; }

        /// <summary>Degrees the ship is rolled right from true.</summary>
        public double RollRight { get; }
    }
}
