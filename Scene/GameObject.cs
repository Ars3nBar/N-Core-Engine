using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Serialization;
using Raylib_cs;

namespace NCoreEngine.Scene
{
    public enum EntityRole
    {
        StaticMesh,       // Обычный меш / модель из Blender
        PlayerController, // Персонаж игрока (камера от 1-го лица + физика + фонарик)
        CameraNode,       // Отдельная камера (статичная или следящая)
        InteractiveDoor,  // Дверь / крышка с плавным поворотом по петле
        PointLight,       // Источник света
        TriggerZone       // Невидимая зона срабатывания события
    }

    public enum MeshShape
    {
        Cube,
        Sphere,
        Cylinder,
        Cone,
        Plane,
        CustomModel
    }

    public class GameObject
    {
        public string Id { get; set; } = System.Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = "Object";
        public string Tag { get; set; } = "Untagged";
        public bool IsActive { get; set; } = true;

        public EntityRole Role { get; set; } = EntityRole.StaticMesh;
        public MeshShape Shape { get; set; } = MeshShape.Cube;
        public string ModelFileName { get; set; } = "";

        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale = Vector3.One;

        public byte ColorR { get; set; } = 210;
        public byte ColorG { get; set; } = 215;
        public byte ColorB { get; set; } = 225;

        // Физика и свойства
        public bool HasCollider { get; set; } = true;
        public bool UseGravity { get; set; } = false;
        public float Mass { get; set; } = 1.0f;

        // Параметры камеры и персонажа
        public float Fov { get; set; } = 65f;
        public float MoveSpeed { get; set; } = 5.2f;
        public float JumpForce { get; set; } = 6.5f;
        public bool HasFlashlight { get; set; } = true;

        // Привязанные скрипты и визуальные узлы
        public string AttachedScriptFile { get; set; } = "";
        public List<string> VisualNodesData { get; set; } = new();

        // Служебные поля времени выполнения
        [JsonIgnore] public Vector3 Velocity;
        [JsonIgnore] public bool IsGrounded;
        [JsonIgnore] public bool IsOpenState;
        [JsonIgnore] public float CurrentAngleY;
        [JsonIgnore] public float TargetAngleY;
        [JsonIgnore] public Model? LoadedModel;

        [JsonIgnore] private Vector3 _backupPos, _backupRot, _backupScale;
        [JsonIgnore] private byte _bR, _bG, _bB;

        public Color GetColor() => new(ColorR, ColorG, ColorB, (byte)255);

        public BoundingBox GetWorldBounds()
        {
            Vector3 half = new(
                System.MathF.Abs(Scale.X) * 0.5f,
                System.MathF.Abs(Scale.Y) * 0.5f,
                System.MathF.Abs(Scale.Z) * 0.5f
            );
            return new BoundingBox(Position - half, Position + half);
        }

        public void SavePlayBackup()
        {
            _backupPos = Position;
            _backupRot = Rotation;
            _backupScale = Scale;
            _bR = ColorR; _bG = ColorG; _bB = ColorB;
            Velocity = Vector3.Zero;
            IsOpenState = false;
            CurrentAngleY = Rotation.Y;
            TargetAngleY = Rotation.Y;
        }

        public void RestorePlayBackup()
        {
            Position = _backupPos;
            Rotation = _backupRot;
            Scale = _backupScale;
            ColorR = _bR; ColorG = _bG; ColorB = _bB;
            Velocity = Vector3.Zero;
            IsOpenState = false;
        }
    }
}
