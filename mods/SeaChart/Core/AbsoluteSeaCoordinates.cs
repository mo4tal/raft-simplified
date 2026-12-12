using System;
using System.Globalization;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Raft'ın kayan dünya merkezi (WorldShiftManager.ResetToCenter) kaymaları altında bile
/// sıfır kayma ile sabit mutlak deniz koordinatlarını (<c>double</c> hassasiyetinde metre) korur.
/// Ayrıca ChunkManager.DelayedShift (0.10 sn coroutine) penceresini güvenle telafi eder.
/// </summary>
public sealed class AbsoluteSeaCoordinates
{
    public const float ChunkShiftGuardWindowSeconds = 0.18f;

    private double _worldOriginAbsX;
    private double _worldOriginAbsZ;
    private double _lastShiftApplyTimestamp = -10.0;
    private double _lastShiftX;
    private double _lastShiftZ;

    public double WorldOriginAbsX => _worldOriginAbsX;
    public double WorldOriginAbsZ => _worldOriginAbsZ;
    public int ShiftGeneration { get; private set; }

    public void Reset()
    {
        _worldOriginAbsX = 0.0;
        _worldOriginAbsZ = 0.0;
        _lastShiftApplyTimestamp = -10.0;
        _lastShiftX = 0.0;
        _lastShiftZ = 0.0;
        ShiftGeneration = 0;
    }

    public void RestoreSavedOrigin(double absOriginX, double absOriginZ, int generation = 0)
    {
        if (double.IsNaN(absOriginX) || double.IsInfinity(absOriginX)) absOriginX = 0.0;
        if (double.IsNaN(absOriginZ) || double.IsInfinity(absOriginZ)) absOriginZ = 0.0;

        _worldOriginAbsX = absOriginX;
        _worldOriginAbsZ = absOriginZ;
        ShiftGeneration = Math.Max(0, generation);
    }

    /// <summary>
    /// WorldShiftManager.ResetToCenter(shift) tetiklendiğinde tüm sahne objeleri (-shift.x, -shift.z)
    /// kadar taşındığından, mutlak kökenimiz (+shift.x, +shift.z) kadar artar.
    /// Böylece Unity -> Mutlak: <c>abs = unity + _worldOriginAbs</c> her zaman sabit kalır.
    /// </summary>
    public void RecordWorldShift(float shiftX, float shiftZ, double unscaledTimeSeconds)
    {
        if (float.IsNaN(shiftX) || float.IsInfinity(shiftX)) shiftX = 0f;
        if (float.IsNaN(shiftZ) || float.IsInfinity(shiftZ)) shiftZ = 0f;

        _worldOriginAbsX += shiftX;
        _worldOriginAbsZ += shiftZ;
        _lastShiftX = shiftX;
        _lastShiftZ = shiftZ;
        _lastShiftApplyTimestamp = unscaledTimeSeconds;
        ShiftGeneration++;
    }

    /// <summary>
    /// ChunkManager.DelayedShift (0.10 sn) penceresinde olup olmadığımızı bildirir;
    /// bu kısa pencerede yeni ada taraması bekletilerek geçici çift sayım/zıplama engellenir.
    /// </summary>
    public bool IsInsideChunkDelayedShiftWindow(double unscaledTimeSeconds)
    {
        double elapsed = unscaledTimeSeconds - _lastShiftApplyTimestamp;
        return elapsed >= 0.0 && elapsed <= ChunkShiftGuardWindowSeconds;
    }

    public void UnityToAbsolute(float unityX, float unityZ, out double absX, out double absZ)
    {
        if (float.IsNaN(unityX) || float.IsInfinity(unityX)) unityX = 0f;
        if (float.IsNaN(unityZ) || float.IsInfinity(unityZ)) unityZ = 0f;
        absX = _worldOriginAbsX + unityX;
        absZ = _worldOriginAbsZ + unityZ;
    }

    public void AbsoluteToUnity(double absX, double absZ, out float unityX, out float unityZ)
    {
        if (double.IsNaN(absX) || double.IsInfinity(absX)) absX = _worldOriginAbsX;
        if (double.IsNaN(absZ) || double.IsInfinity(absZ)) absZ = _worldOriginAbsZ;
        unityX = (float)(absX - _worldOriginAbsX);
        unityZ = (float)(absZ - _worldOriginAbsZ);
    }

    public static double Distance2D(double ax, double az, double bx, double bz)
    {
        double dx = bx - ax;
        double dz = bz - az;
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    /// <summary>
    /// Okunaklı denizci koordinat dizgesi üretir (ör. "245D • 120K" / "1.2km B • 0.4km G").
    /// </summary>
    public static string FormatNauticalCoordinate(double absX, double absZ, bool turkish = true)
    {
        string eastWest = FormatAxis(absX, turkish ? "D" : "E", turkish ? "B" : "W");
        string northSouth = FormatAxis(absZ, turkish ? "K" : "N", turkish ? "G" : "S");
        return $"{eastWest}  {northSouth}";
    }

    private static string FormatAxis(double meters, string posLabel, string negLabel)
    {
        double abs = Math.Abs(meters);
        string dir = meters >= 0 ? posLabel : negLabel;
        if (abs < 1000.0)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0}{1}", Math.Round(abs), dir);
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0.0}km {1}", abs / 1000.0, dir);
    }
}
