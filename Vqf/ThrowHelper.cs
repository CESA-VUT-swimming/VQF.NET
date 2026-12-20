// SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
//
// SPDX-License-Identifier: MIT

namespace VqfNet;

/// <summary>
/// Argument validation helpers (using the built-in throw helpers where available).
/// </summary>
internal static class ThrowHelper
{
    public static void ThrowIfNull(object? argument, string paramName)
    {
#if NET
        ArgumentNullException.ThrowIfNull(argument, paramName);
#else
        if (argument is null)
        {
            throw new ArgumentNullException(paramName);
        }
#endif
    }

    public static void CheckLength(ReadOnlySpan<double> span, int length, string paramName)
    {
        if (span.Length < length)
        {
            throw new ArgumentException($"At least {length} elements are required.", paramName);
        }
    }

    /// <summary>
    /// Validates the inputs of the batch methods: all spans must have the same length (mag may be empty).
    /// </summary>
    public static void ValidateBatchArguments(ReadOnlySpan<Vector3D> gyr, ReadOnlySpan<Vector3D> acc,
        ReadOnlySpan<Vector3D> mag)
    {
        if (acc.Length != gyr.Length)
        {
            throw new ArgumentException("Gyroscope and accelerometer data must have the same length.", nameof(acc));
        }
        if (!mag.IsEmpty && mag.Length != gyr.Length)
        {
            throw new ArgumentException(
                "Magnetometer data must be empty or have the same length as the gyroscope data.", nameof(mag));
        }
    }

    /// <summary>
    /// Throws if the value is not positive and finite (rejects zero, negative values, NaN and infinity).
    /// </summary>
    public static void ThrowIfNotPositiveFinite(double value, string paramName, string message)
    {
        if (!(value > 0) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, message);
        }
    }

    /// <summary>
    /// Throws if the value is negative or not finite (rejects negative values, NaN and infinity).
    /// </summary>
    public static void ThrowIfNegativeOrNotFinite(double value, string paramName, string message)
    {
        if (!(value >= 0) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, message);
        }
    }

    /// <summary>
    /// Throws if the value is not finite (rejects NaN and infinity).
    /// </summary>
    public static void ThrowIfNotFinite(double value, string paramName, string message)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, message);
        }
    }

    /// <summary>
    /// Throws if the value is NaN.
    /// </summary>
    public static void ThrowIfNaN(double value, string paramName, string message)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, message);
        }
    }

    /// <summary>
    /// Validates a sampling time (positive and finite).
    /// </summary>
    public static void ValidateSamplingTime(double ts, string paramName) =>
        ThrowIfNotPositiveFinite(ts, paramName, "Sampling time must be positive and finite.");
}
