using Godot;
using NVector3 = System.Numerics.Vector3;

namespace RpgWowlike.Game;

/// <summary>
/// Converts between Godot's Vector3 and System.Numerics.Vector3, which the Core rules use
/// so they do not depend on Godot.
/// </summary>
public static class VectorExtensions
{
    public static NVector3 ToNumerics(this Vector3 v) => new(v.X, v.Y, v.Z);

    public static Vector3 ToGodot(this NVector3 v) => new(v.X, v.Y, v.Z);
}
