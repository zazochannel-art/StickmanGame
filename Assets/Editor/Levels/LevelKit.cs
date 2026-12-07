using EchoRun.Gameplay;
using EchoRun.Levels;
using UnityEngine;

namespace EchoRun.EditorTools
{
    /// <summary>Shared building blocks for the hand-built levels (materials and common pieces).</summary>
    internal sealed class LevelKit
    {
        public readonly Milestone3Setup.LevelMaterials M = Milestone3Setup.CreateMaterials();
        public readonly Material MovingPlatform = Milestone1Setup.LoadOrCreateMaterial("M_MovingPlatform", new Color(0.95f, 0.6f, 0.15f), 0.3f);
        public readonly Material Wall = Milestone1Setup.LoadOrCreateMaterial("M_Wall", new Color(0.35f, 0.38f, 0.45f), 0.15f);
        public readonly Material CheckpointIdle = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointIdle", new Color(0.55f, 0.58f, 0.62f), 0.3f);
        public readonly Material CheckpointActive = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointActive", new Color(0.2f, 0.9f, 1f), 0.5f);

        private readonly Transform _root;

        public LevelKit(Transform levelRoot) => _root = levelRoot;

        /// <summary>Box with its top face at <paramref name="topY"/>.</summary>
        public void Platform(string name, Vector3 centerXZ, Vector2 sizeXZ, float topY = 0f, float thickness = 1f, Material material = null)
        {
            Milestone1Setup.Block(_root, name, new Vector3(centerXZ.x, topY - thickness * 0.5f, centerXZ.z),
                new Vector3(sizeXZ.x, thickness, sizeXZ.y), material != null ? material : M.Platform);
        }

        /// <summary>
        /// A door across a 4 m wide corridor plus walls out to x = +/-12 on both sides, 5 m tall
        /// (too wide to go around over the void, too tall to double jump over).
        /// </summary>
        public ActivatableDoor DoorWithWalls(string name, float z)
        {
            ActivatableDoor door = Milestone3Setup.CreateDoor(_root, new Vector3(0f, 0f, z), M);
            door.name = name;
            Milestone1Setup.Block(_root, name + "WallLeft", new Vector3(-8f, 2.5f, z), new Vector3(8f, 5f, 0.6f), Wall);
            Milestone1Setup.Block(_root, name + "WallRight", new Vector3(8f, 2.5f, z), new Vector3(8f, 5f, 0.6f), Wall);
            return door;
        }

        public PressurePlate Plate(string name, Vector3 position, bool echoOnly, bool latch, params MonoBehaviour[] targets)
        {
            PressurePlate plate = Milestone3Setup.CreatePlate(_root, position, M, acceptPlayer: !echoOnly, latch: latch, targets);
            plate.name = name;
            return plate;
        }

        public ActivatableBridge Bridge(string name, Vector3 start, float length)
        {
            ActivatableBridge bridge = Milestone3Setup.CreateBridge(_root, start, length, 2.4f, M);
            bridge.name = name;
            return bridge;
        }

        public MovingPlatform Mover(string name, Vector3 centerXZ, Vector3 travel, float travelTime, float waitTime, float phase = 0f)
        {
            // 3 x 0.5 x 3 slab with its top at y = 0.
            return Milestone6Content.CreateMovingPlatform(_root, name, new Vector3(centerXZ.x, -0.25f, centerXZ.z),
                new Vector3(3f, 0.5f, 3f), travel, travelTime, waitTime, phase, MovingPlatform);
        }

        public Checkpoint Checkpoint(int index, Vector3 position, float width, float depth = 1f)
        {
            return Milestone4Setup.CreateCheckpoint(_root, index, position, new Vector2(width, depth), CheckpointIdle, CheckpointActive);
        }
    }
}
