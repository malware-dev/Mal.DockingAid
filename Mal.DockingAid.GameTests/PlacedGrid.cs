using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace Mal.DockingAid.GameTests
{
    /// <summary>Static large grids a test places, from object builders, with the blocks Docking Aid works with.</summary>
    public static class PlacedGrid
    {
        /// <summary>
        ///     A large inset connector, the connector Mal recommends, at <paramref name="min" />, its mating face towards
        ///     <paramref name="forward" /> of the grid.
        /// </summary>
        public static MyObjectBuilder_CubeBlock Connector(string name, Vector3I min, Base6Directions.Direction forward, Base6Directions.Direction up) =>
            At(new MyObjectBuilder_ShipConnector
            {
                SubtypeName = "LargeBlockInsetConnector",
                CustomName = name
            }, min, forward, up);

        /// <summary>A charged large battery at <paramref name="min" />.</summary>
        public static MyObjectBuilder_CubeBlock Battery(Vector3I min) => At(new MyObjectBuilder_BatteryBlock
        {
            SubtypeName = "LargeBlockBatteryBlock",
            CurrentStoredPower = 3f
        }, min, Base6Directions.Direction.Forward, Base6Directions.Direction.Up);

        /// <summary>A broadcasting compact antenna, three cells tall, standing on <paramref name="min" />.</summary>
        public static MyObjectBuilder_CubeBlock Antenna(string name, Vector3I min) => At(new MyObjectBuilder_RadioAntenna
        {
            SubtypeName = "LargeBlockCompactRadioAntenna",
            CustomName = name,
            BroadcastRadius = 500f,
            EnableBroadcasting = true
        }, min, Base6Directions.Direction.Forward, Base6Directions.Direction.Up);

        /// <summary>A large piston base at <paramref name="min" />, extending towards <paramref name="up" /> of the grid.</summary>
        public static MyObjectBuilder_CubeBlock Piston(Vector3I min, Base6Directions.Direction forward, Base6Directions.Direction up) =>
            At(new MyObjectBuilder_ExtendedPistonBase { SubtypeName = "LargePistonBase" }, min, forward, up);

        /// <summary>A large rotor base at <paramref name="min" />, its head towards <paramref name="up" /> of the grid.</summary>
        public static MyObjectBuilder_CubeBlock Rotor(Vector3I min, Base6Directions.Direction forward, Base6Directions.Direction up) =>
            At(new MyObjectBuilder_MotorStator { SubtypeName = "LargeStator" }, min, forward, up);

        /// <summary>The game's large open cockpit at <paramref name="min" />, facing the grid's forward.</summary>
        public static MyObjectBuilder_CubeBlock Seat(Vector3I min) => At(new MyObjectBuilder_Cockpit
        {
            SubtypeName = "LargeBlockCockpitSeat",
            CustomName = "Pilot Seat"
        }, min, Base6Directions.Direction.Forward, Base6Directions.Direction.Up);

        /// <summary>
        ///     A full-block inset LCD, the screen Mal recommends, at <paramref name="min" /> running Docking Aid's screen app,
        ///     its screen towards the grid's right.
        /// </summary>
        public static MyObjectBuilder_CubeBlock DockingLcd(Vector3I min) => At(new MyObjectBuilder_TextPanel
        {
            SubtypeName = "LargeFullBlockLCDPanel",
            CustomName = "Docking LCD",
            ContentType = ContentType.SCRIPT,
            SelectedScript = "Mal_DockingAid"
        }, min, Base6Directions.Direction.Forward, Base6Directions.Direction.Up);

        /// <summary>
        ///     Places a static large grid of <paramref name="blocks" /> with its cell (0, 0, 0) at <paramref name="position" />,
        ///     its forward and up along <paramref name="forward" /> and <paramref name="up" />, and answers it, or null where it was
        ///     not placed.
        /// </summary>
        public static IMyCubeGrid Place(string name, Vector3D position, Vector3 forward, Vector3 up, params MyObjectBuilder_CubeBlock[] blocks)
        {
            var grid = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large,
                IsStatic = true,
                DisplayName = name,
                PersistentFlags = MyPersistentEntityFlags2.InScene,
                PositionAndOrientation = new MyPositionAndOrientation(position, forward, up),
                CubeBlocks = new List<MyObjectBuilder_CubeBlock>(blocks)
            };
            MyAPIGateway.Entities.RemapObjectBuilder(grid);
            return MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(grid) as IMyCubeGrid;
        }

        /// <summary>The first block of type <typeparamref name="T" /> on <paramref name="grid" />, or null.</summary>
        public static T Find<T>(IMyCubeGrid grid) where T : class
        {
            var blocks = new List<IMySlimBlock>();
            grid?.GetBlocks(blocks, slim => slim.FatBlock is T);
            return blocks.Count > 0 ? blocks[0].FatBlock as T : null;
        }

        /// <summary>How many blocks <paramref name="grid" /> holds, 0 where it is null.</summary>
        public static int Count(IMyCubeGrid grid)
        {
            var blocks = new List<IMySlimBlock>();
            grid?.GetBlocks(blocks);
            return blocks.Count;
        }

        static MyObjectBuilder_CubeBlock At(MyObjectBuilder_CubeBlock block, Vector3I min, Base6Directions.Direction forward, Base6Directions.Direction up)
        {
            block.Min = new SerializableVector3I(min.X, min.Y, min.Z);
            block.BlockOrientation = new SerializableBlockOrientation(forward, up);
            return block;
        }
    }
}
