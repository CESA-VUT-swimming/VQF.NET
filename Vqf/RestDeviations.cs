// SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
//
// SPDX-License-Identifier: MIT

namespace VqfNet;

/// <summary>
/// Deviations used in rest detection, relative to the thresholds (see <see cref="VQF.RelativeRestDeviations"/>).
/// </summary>
/// <remarks>
/// In order for rest to be detected, both values must stay below 1.
/// </remarks>
/// <param name="Gyr">relative deviation of the gyroscope measurements from the low-pass filtered reference</param>
/// <param name="Acc">relative deviation of the accelerometer measurements from the low-pass filtered reference</param>
public readonly record struct RestDeviations(double Gyr, double Acc);
