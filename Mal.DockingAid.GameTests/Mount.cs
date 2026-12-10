using VRageMath;

namespace Mal.DockingAid.GameTests
{
    /// <summary>Where on the test ship its docking connector sits, relative to the pilot's seat, and which way it mates.</summary>
    public sealed class Mount
    {
        /// <summary>Creates the mount called <paramref name="name" />.</summary>
        public Mount(string name, Vector3I cell, Base6Directions.Direction forward, Base6Directions.Direction up)
        {
            Name = name;
            Cell = cell;
            Forward = forward;
            Up = up;
        }

        /// <summary>The mount's name, as pictures are named.</summary>
        public string Name { get; }

        /// <summary>The connector's cell on the ship, the seat at (0, 0, 0) facing forward.</summary>
        public Vector3I Cell { get; }

        /// <summary>The ship's direction the connector mates towards.</summary>
        public Base6Directions.Direction Forward { get; }

        /// <summary>The ship's direction the connector's up points.</summary>
        public Base6Directions.Direction Up { get; }

        /// <summary>The connector ahead of the seat.</summary>
        public static readonly Mount Front = new Mount("front", new Vector3I(0, 0, -1), Base6Directions.Direction.Forward, Base6Directions.Direction.Up);

        /// <summary>The connector behind the seat, mating backwards.</summary>
        public static readonly Mount Aft = new Mount("aft", new Vector3I(0, 0, 1), Base6Directions.Direction.Backward, Base6Directions.Direction.Up);

        /// <summary>The connector above the seat, mating up.</summary>
        public static readonly Mount Top = new Mount("top", new Vector3I(0, 1, 0), Base6Directions.Direction.Up, Base6Directions.Direction.Backward);

        /// <summary>The connector below the seat, mating down.</summary>
        public static readonly Mount Bottom = new Mount("bottom", new Vector3I(0, -1, 0), Base6Directions.Direction.Down, Base6Directions.Direction.Forward);

        /// <summary>The connector left of the seat, mating left.</summary>
        public static readonly Mount Left = new Mount("left", new Vector3I(-1, 0, 0), Base6Directions.Direction.Left, Base6Directions.Direction.Up);

        /// <summary>The connector right of the seat, ahead of the battery, mating right.</summary>
        public static readonly Mount Right = new Mount("right", new Vector3I(1, 0, -1), Base6Directions.Direction.Right, Base6Directions.Direction.Up);
    }
}
