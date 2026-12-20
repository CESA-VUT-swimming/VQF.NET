// SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
//
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;

namespace VqfNet;

/// <summary>
/// A quaternion [w, x, y, z] in double precision, e.g. an orientation estimate.
/// </summary>
/// <remarks>
/// <para>
/// The name avoids a clash with <c>System.Numerics.Quaternion</c>, which uses single precision.
/// </para>
/// <para>
/// The struct has a sequential layout without padding ([w, x, y, z]), so that arrays can be reinterpreted as
/// arrays of doubles. The layout is part of the contract: do not add fields or change their order.
/// </para>
/// </remarks>
/// <param name="W">real part</param>
/// <param name="X">first imaginary part</param>
/// <param name="Y">second imaginary part</param>
/// <param name="Z">third imaginary part</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct QuaternionD(double W, double X, double Y, double Z)
{
    /// <summary>The identity quaternion [1, 0, 0, 0].</summary>
    public static QuaternionD Identity => new(1, 0, 0, 0);

    /// <summary>Returns the conjugate quaternion [w, -x, -y, -z].</summary>
    public QuaternionD Conjugate() => new(W, -X, -Y, -Z);

    /// <summary>
    /// Quaternion multiplication (Hamilton product).
    /// </summary>
    public static QuaternionD operator *(QuaternionD q1, QuaternionD q2) => new(
        (q1.W * q2.W) - (q1.X * q2.X) - (q1.Y * q2.Y) - (q1.Z * q2.Z),
        (q1.W * q2.X) + (q1.X * q2.W) + (q1.Y * q2.Z) - (q1.Z * q2.Y),
        (q1.W * q2.Y) - (q1.X * q2.Z) + (q1.Y * q2.W) + (q1.Z * q2.X),
        (q1.W * q2.Z) + (q1.X * q2.Y) - (q1.Y * q2.X) + (q1.Z * q2.W));

    /// <summary>
    /// Quaternion multiplication (Hamilton product), named alternative to the <c>*</c> operator.
    /// </summary>
    public static QuaternionD Multiply(QuaternionD q1, QuaternionD q2) => q1 * q2;

    /// <summary>
    /// Rotates a vector with this quaternion ([0 v_out] = q ⊗ [0 v] ⊗ q*).
    /// </summary>
    /// <remarks>The quaternion must be a unit quaternion (as all orientation estimates of <see cref="VQF"/> are);
    /// the result is not scaled for quaternions with a different norm.</remarks>
    /// <param name="v">vector to rotate</param>
    /// <returns>the rotated vector</returns>
    public Vector3D Rotate(Vector3D v)
    {
        Span<double> q = stackalloc double[] { W, X, Y, Z };
        Span<double> vec = stackalloc double[] { v.X, v.Y, v.Z };
        VQF.QuatRotate(q, vec, vec);
        return new Vector3D(vec[0], vec[1], vec[2]);
    }

    /// <summary>
    /// Creates a quaternion from the first four elements [w, x, y, z] of a span.
    /// </summary>
    /// <param name="values">span with at least four elements [w, x, y, z]</param>
    /// <returns>the quaternion</returns>
    /// <exception cref="ArgumentException"><paramref name="values"/> has less than four elements</exception>
    public static QuaternionD FromSpan(ReadOnlySpan<double> values)
    {
        ThrowHelper.CheckLength(values, 4, nameof(values));
        return new QuaternionD(values[0], values[1], values[2], values[3]);
    }

    /// <summary>
    /// Copies the components [w, x, y, z] into a span.
    /// </summary>
    /// <param name="destination">span with at least four elements</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> has less than four elements</exception>
    public void CopyTo(Span<double> destination)
    {
        ThrowHelper.CheckLength(destination, 4, nameof(destination));
        destination[0] = W;
        destination[1] = X;
        destination[2] = Y;
        destination[3] = Z;
    }

    /// <summary>
    /// Returns the components as a new array [w, x, y, z].
    /// </summary>
    public double[] ToArray() => [W, X, Y, Z];
}
