// SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
//
// SPDX-License-Identifier: MIT

namespace VqfNet;

/// <summary>
/// Parameters of the <see cref="VQF"/> class.
/// </summary>
/// <remarks>
/// <para>
/// A newly created instance contains the default values of all parameters. The parameters are immutable; use an
/// object initializer (<c>new VQFParams { TauAcc = 1.0 }</c>), a <c>with</c> expression, or the constructor with
/// named arguments (<c>new VQFParams(tauAcc: 1.0)</c>, also usable from C# versions before 9) to set them. The
/// parameters <see cref="MotionBiasEstEnabled"/>, <see cref="RestBiasEstEnabled"/>, and
/// <see cref="MagDistRejectionEnabled"/> can be used to enable/disable the main features of the VQF algorithm. The
/// time constants <see cref="TauAcc"/> and <see cref="TauMag"/> can be tuned to change the trust on the accelerometer
/// and magnetometer measurements, respectively. The remaining parameters influence bias estimation and magnetometer
/// rejection.
/// </para>
/// <para>
/// Invalid values (e.g. NaN, infinite or negative values where they are not meaningful) are rejected with an
/// <see cref="ArgumentOutOfRangeException"/> when the parameters are passed to <see cref="VQF"/> or
/// <see cref="OfflineVQF"/>.
/// </para>
/// </remarks>
public sealed record VQFParams
{
    /// <summary>
    /// Time constant τ_acc for accelerometer low-pass filtering in seconds.
    /// </summary>
    /// <remarks>
    /// Small values imply trust on the accelerometer measurements, while large values imply trust on the gyroscope
    /// measurements. The time constant corresponds to the cutoff frequency f_c = √2 / (2π τ_acc) of the second-order
    /// Butterworth low-pass filter. Must be positive. Default value: 3.0 s.
    /// </remarks>
    public double TauAcc { get; init; } = 3.0;

    /// <summary>
    /// Time constant τ_mag for magnetometer update in seconds.
    /// </summary>
    /// <remarks>
    /// Small values imply trust on the magnetometer measurements, while large values imply trust on the gyroscope
    /// measurements. The time constant corresponds to the cutoff frequency f_c = 1 / (2π τ_mag) of the first-order
    /// low-pass filter for the heading correction. Set to a negative value to disable the magnetometer-based heading
    /// correction or to 0 to apply it without filtering. Must not be NaN. Default value: 9.0 s.
    /// </remarks>
    public double TauMag { get; init; } = 9.0;

    /// <summary>
    /// Enables gyroscope bias estimation during motion phases.
    /// </summary>
    /// <remarks>
    /// If set to true (default), gyroscope bias is estimated based on the inclination correction only, i.e.
    /// without using magnetometer measurements.
    /// </remarks>
    public bool MotionBiasEstEnabled { get; init; } = true;

    /// <summary>
    /// Enables rest detection and gyroscope bias estimation during rest phases.
    /// </summary>
    /// <remarks>
    /// If set to true (default), phases in which the IMU is at rest are detected. During rest, the gyroscope bias is
    /// estimated from the low-pass filtered gyroscope readings.
    /// </remarks>
    public bool RestBiasEstEnabled { get; init; } = true;

    /// <summary>
    /// Enables magnetic disturbance detection and magnetic disturbance rejection.
    /// </summary>
    /// <remarks>
    /// If set to true (default), the magnetic field is analyzed. For short disturbed phases, the magnetometer-based
    /// correction is disabled totally. If the magnetic field is always regarded as disturbed or if the duration of
    /// the disturbances exceeds <see cref="MagMaxRejectionTime"/>, magnetometer-based updates are performed, but
    /// with an increased time constant.
    /// </remarks>
    public bool MagDistRejectionEnabled { get; init; } = true;

    /// <summary>
    /// Standard deviation of the initial bias estimation uncertainty (in degrees per second).
    /// Default value: 0.5 °/s.
    /// </summary>
    public double BiasSigmaInit { get; init; } = 0.5;

    /// <summary>
    /// Time in which the bias estimation uncertainty increases from 0 °/s to 0.1 °/s (in seconds).
    /// This value determines the system noise assumed by the Kalman filter. Default value: 100.0 s.
    /// </summary>
    public double BiasForgettingTime { get; init; } = 100.0;

    /// <summary>
    /// Maximum expected gyroscope bias (in degrees per second).
    /// </summary>
    /// <remarks>
    /// This value is used to clip the bias estimate and the measurement error in the bias estimation update step.
    /// It is further used by the rest detection algorithm in order to not regard measurements with a large but
    /// constant angular rate as rest. Default value: 2.0 °/s.
    /// </remarks>
    public double BiasClip { get; init; } = 2.0;

    /// <summary>
    /// Standard deviation of the converged bias estimation uncertainty during motion (in degrees per second).
    /// This value determines the trust on motion bias estimation updates. A small value leads to fast convergence.
    /// Default value: 0.1 °/s.
    /// </summary>
    public double BiasSigmaMotion { get; init; } = 0.1;

    /// <summary>
    /// Forgetting factor for unobservable bias in vertical direction during motion.
    /// </summary>
    /// <remarks>
    /// As magnetometer measurements are deliberately not used during motion bias estimation, gyroscope bias is not
    /// observable in vertical direction. This value is the relative weight of an artificial zero measurement that
    /// ensures that the bias estimate in the unobservable direction will eventually decay to zero.
    /// Default value: 0.0001.
    /// </remarks>
    public double BiasVerticalForgettingFactor { get; init; } = 0.0001;

    /// <summary>
    /// Standard deviation of the converged bias estimation uncertainty during rest (in degrees per second).
    /// This value determines the trust on rest bias estimation updates. A small value leads to fast convergence.
    /// Default value: 0.03 °/s.
    /// </summary>
    public double BiasSigmaRest { get; init; } = 0.03;

    /// <summary>
    /// Time threshold for rest detection (in seconds).
    /// Rest is detected when the measurements have been close to the low-pass filtered reference for the given
    /// time. Default value: 1.5 s.
    /// </summary>
    public double RestMinT { get; init; } = 1.5;

    /// <summary>
    /// Time constant for the low-pass filter used in rest detection (in seconds).
    /// This time constant characterizes a second-order Butterworth low-pass filter used to obtain the reference
    /// for rest detection. Must be positive. Default value: 0.5 s.
    /// </summary>
    public double RestFilterTau { get; init; } = 0.5;

    /// <summary>
    /// Angular velocity threshold for rest detection (in °/s).
    /// </summary>
    /// <remarks>
    /// For rest to be detected, the norm of the deviation between measurement and reference must be below the
    /// given threshold. (Furthermore, the absolute value of each component must be below <see cref="BiasClip"/>.)
    /// Default value: 2.0 °/s.
    /// </remarks>
    public double RestThGyr { get; init; } = 2.0;

    /// <summary>
    /// Acceleration threshold for rest detection (in m/s²).
    /// For rest to be detected, the norm of the deviation between measurement and reference must be below the
    /// given threshold. Default value: 0.5 m/s².
    /// </summary>
    public double RestThAcc { get; init; } = 0.5;

    /// <summary>
    /// Time constant for current norm/dip value in magnetic disturbance detection (in seconds).
    /// </summary>
    /// <remarks>
    /// This (very fast) low-pass filter is intended to provide additional robustness when the magnetometer
    /// measurements are noisy or not sampled perfectly in sync with the gyroscope measurements. Set to -1 to
    /// disable the low-pass filter and directly use the magnetometer measurements. Must not be NaN. Default value:
    /// 0.05 s.
    /// </remarks>
    public double MagCurrentTau { get; init; } = 0.05;

    /// <summary>
    /// Time constant for the adjustment of the magnetic field reference (in seconds).
    /// This adjustment allows the reference estimate to converge to the observed undisturbed field. Set to a negative
    /// value to disable the adjustment. Must not be NaN. Default value: 20.0 s.
    /// </summary>
    public double MagRefTau { get; init; } = 20.0;

    /// <summary>
    /// Relative threshold for the magnetic field strength for magnetic disturbance detection.
    /// This value is relative to the reference norm. Default value: 0.1 (10 %).
    /// </summary>
    public double MagNormTh { get; init; } = 0.1;

    /// <summary>
    /// Threshold for the magnetic field dip angle for magnetic disturbance detection (in degrees).
    /// Default value: 10 °.
    /// </summary>
    public double MagDipTh { get; init; } = 10.0;

    /// <summary>
    /// Duration after which to accept a different homogeneous magnetic field (in seconds).
    /// </summary>
    /// <remarks>
    /// A different magnetic field reference is accepted as the new field when the measurements are within the
    /// thresholds <see cref="MagNormTh"/> and <see cref="MagDipTh"/> for the given time. Additionally, only phases
    /// with sufficient movement, specified by <see cref="MagNewMinGyr"/>, count. Default value: 20.0 s.
    /// </remarks>
    public double MagNewTime { get; init; } = 20.0;

    /// <summary>
    /// Duration after which to accept a homogeneous magnetic field for the first time (in seconds).
    /// This value is used instead of <see cref="MagNewTime"/> when there is no current estimate in order to allow
    /// for the initial magnetic field reference to be obtained faster. Default value: 5.0 s.
    /// </summary>
    public double MagNewFirstTime { get; init; } = 5.0;

    /// <summary>
    /// Minimum angular velocity needed in order to count time for new magnetic field acceptance (in °/s).
    /// Durations for which the angular velocity norm is below this threshold do not count towards reaching
    /// <see cref="MagNewTime"/>. Default value: 20.0 °/s.
    /// </summary>
    public double MagNewMinGyr { get; init; } = 20.0;

    /// <summary>
    /// Minimum duration within thresholds after which to regard the field as undisturbed again (in seconds).
    /// Default value: 0.5 s.
    /// </summary>
    public double MagMinUndisturbedTime { get; init; } = 0.5;

    /// <summary>
    /// Maximum duration of full magnetic disturbance rejection (in seconds).
    /// </summary>
    /// <remarks>
    /// For magnetic disturbances up to this duration, heading correction is fully disabled and heading changes are
    /// tracked by gyroscope only. After this duration (or for many small disturbed phases without sufficient time
    /// in the undisturbed field in between), the heading correction is performed with an increased time constant
    /// (see <see cref="MagRejectionFactor"/>). Default value: 60.0 s.
    /// </remarks>
    public double MagMaxRejectionTime { get; init; } = 60.0;

    /// <summary>
    /// Factor by which to slow the heading correction during long disturbed phases.
    /// </summary>
    /// <remarks>
    /// After <see cref="MagMaxRejectionTime"/> of full magnetic disturbance rejection, heading correction is
    /// performed with an increased time constant. This parameter (approximately) specifies the factor of the
    /// increase. Furthermore, after spending <see cref="MagMaxRejectionTime"/>/<see cref="MagRejectionFactor"/>
    /// seconds in an undisturbed magnetic field, the time is reset and full magnetic disturbance rejection will be
    /// performed for up to <see cref="MagMaxRejectionTime"/> again. Default value: 2.0.
    /// </remarks>
    public double MagRejectionFactor { get; init; } = 2.0;

    /// <summary>
    /// Creates parameters with the default values.
    /// </summary>
    public VQFParams()
    {
    }

    /// <summary>
    /// Creates parameters with the given values; parameters that are not given (null) keep their default values.
    /// </summary>
    /// <remarks>
    /// This constructor is intended for named arguments (<c>new VQFParams(tauAcc: 1.0)</c>) and can also be used from
    /// C# versions before 9 (e.g. in .NET Framework projects), which do not support init-only properties.
    /// </remarks>
    /// <param name="tauAcc"><see cref="TauAcc"/></param>
    /// <param name="tauMag"><see cref="TauMag"/></param>
    /// <param name="motionBiasEstEnabled"><see cref="MotionBiasEstEnabled"/></param>
    /// <param name="restBiasEstEnabled"><see cref="RestBiasEstEnabled"/></param>
    /// <param name="magDistRejectionEnabled"><see cref="MagDistRejectionEnabled"/></param>
    /// <param name="biasSigmaInit"><see cref="BiasSigmaInit"/></param>
    /// <param name="biasForgettingTime"><see cref="BiasForgettingTime"/></param>
    /// <param name="biasClip"><see cref="BiasClip"/></param>
    /// <param name="biasSigmaMotion"><see cref="BiasSigmaMotion"/></param>
    /// <param name="biasVerticalForgettingFactor"><see cref="BiasVerticalForgettingFactor"/></param>
    /// <param name="biasSigmaRest"><see cref="BiasSigmaRest"/></param>
    /// <param name="restMinT"><see cref="RestMinT"/></param>
    /// <param name="restFilterTau"><see cref="RestFilterTau"/></param>
    /// <param name="restThGyr"><see cref="RestThGyr"/></param>
    /// <param name="restThAcc"><see cref="RestThAcc"/></param>
    /// <param name="magCurrentTau"><see cref="MagCurrentTau"/></param>
    /// <param name="magRefTau"><see cref="MagRefTau"/></param>
    /// <param name="magNormTh"><see cref="MagNormTh"/></param>
    /// <param name="magDipTh"><see cref="MagDipTh"/></param>
    /// <param name="magNewTime"><see cref="MagNewTime"/></param>
    /// <param name="magNewFirstTime"><see cref="MagNewFirstTime"/></param>
    /// <param name="magNewMinGyr"><see cref="MagNewMinGyr"/></param>
    /// <param name="magMinUndisturbedTime"><see cref="MagMinUndisturbedTime"/></param>
    /// <param name="magMaxRejectionTime"><see cref="MagMaxRejectionTime"/></param>
    /// <param name="magRejectionFactor"><see cref="MagRejectionFactor"/></param>
    public VQFParams(
        double? tauAcc = null,
        double? tauMag = null,
        bool? motionBiasEstEnabled = null,
        bool? restBiasEstEnabled = null,
        bool? magDistRejectionEnabled = null,
        double? biasSigmaInit = null,
        double? biasForgettingTime = null,
        double? biasClip = null,
        double? biasSigmaMotion = null,
        double? biasVerticalForgettingFactor = null,
        double? biasSigmaRest = null,
        double? restMinT = null,
        double? restFilterTau = null,
        double? restThGyr = null,
        double? restThAcc = null,
        double? magCurrentTau = null,
        double? magRefTau = null,
        double? magNormTh = null,
        double? magDipTh = null,
        double? magNewTime = null,
        double? magNewFirstTime = null,
        double? magNewMinGyr = null,
        double? magMinUndisturbedTime = null,
        double? magMaxRejectionTime = null,
        double? magRejectionFactor = null)
    {
        TauAcc = tauAcc ?? TauAcc;
        TauMag = tauMag ?? TauMag;
        MotionBiasEstEnabled = motionBiasEstEnabled ?? MotionBiasEstEnabled;
        RestBiasEstEnabled = restBiasEstEnabled ?? RestBiasEstEnabled;
        MagDistRejectionEnabled = magDistRejectionEnabled ?? MagDistRejectionEnabled;
        BiasSigmaInit = biasSigmaInit ?? BiasSigmaInit;
        BiasForgettingTime = biasForgettingTime ?? BiasForgettingTime;
        BiasClip = biasClip ?? BiasClip;
        BiasSigmaMotion = biasSigmaMotion ?? BiasSigmaMotion;
        BiasVerticalForgettingFactor = biasVerticalForgettingFactor ?? BiasVerticalForgettingFactor;
        BiasSigmaRest = biasSigmaRest ?? BiasSigmaRest;
        RestMinT = restMinT ?? RestMinT;
        RestFilterTau = restFilterTau ?? RestFilterTau;
        RestThGyr = restThGyr ?? RestThGyr;
        RestThAcc = restThAcc ?? RestThAcc;
        MagCurrentTau = magCurrentTau ?? MagCurrentTau;
        MagRefTau = magRefTau ?? MagRefTau;
        MagNormTh = magNormTh ?? MagNormTh;
        MagDipTh = magDipTh ?? MagDipTh;
        MagNewTime = magNewTime ?? MagNewTime;
        MagNewFirstTime = magNewFirstTime ?? MagNewFirstTime;
        MagNewMinGyr = magNewMinGyr ?? MagNewMinGyr;
        MagMinUndisturbedTime = magMinUndisturbedTime ?? MagMinUndisturbedTime;
        MagMaxRejectionTime = magMaxRejectionTime ?? MagMaxRejectionTime;
        MagRejectionFactor = magRejectionFactor ?? MagRejectionFactor;
    }

    /// <summary>
    /// Validates the parameters.
    /// </summary>
    /// <param name="paramName">name of the argument reported in the exception</param>
    /// <exception cref="ArgumentOutOfRangeException">a parameter has an invalid value</exception>
    internal void Validate(string paramName)
    {
        ThrowHelper.ThrowIfNotPositiveFinite(TauAcc, paramName,
            $"{nameof(VQFParams)}.{nameof(TauAcc)} must be positive and finite.");
        ThrowHelper.ThrowIfNaN(TauMag, paramName,
            $"{nameof(VQFParams)}.{nameof(TauMag)} must not be NaN.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(BiasSigmaInit, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasSigmaInit)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNotPositiveFinite(BiasForgettingTime, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasForgettingTime)} must be positive and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(BiasClip, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasClip)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(BiasSigmaMotion, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasSigmaMotion)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(BiasVerticalForgettingFactor, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasVerticalForgettingFactor)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(BiasSigmaRest, paramName,
            $"{nameof(VQFParams)}.{nameof(BiasSigmaRest)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(RestMinT, paramName,
            $"{nameof(VQFParams)}.{nameof(RestMinT)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNotPositiveFinite(RestFilterTau, paramName,
            $"{nameof(VQFParams)}.{nameof(RestFilterTau)} must be positive and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(RestThGyr, paramName,
            $"{nameof(VQFParams)}.{nameof(RestThGyr)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(RestThAcc, paramName,
            $"{nameof(VQFParams)}.{nameof(RestThAcc)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNaN(MagCurrentTau, paramName,
            $"{nameof(VQFParams)}.{nameof(MagCurrentTau)} must not be NaN.");
        ThrowHelper.ThrowIfNaN(MagRefTau, paramName,
            $"{nameof(VQFParams)}.{nameof(MagRefTau)} must not be NaN.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagNormTh, paramName,
            $"{nameof(VQFParams)}.{nameof(MagNormTh)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagDipTh, paramName,
            $"{nameof(VQFParams)}.{nameof(MagDipTh)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagNewTime, paramName,
            $"{nameof(VQFParams)}.{nameof(MagNewTime)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagNewFirstTime, paramName,
            $"{nameof(VQFParams)}.{nameof(MagNewFirstTime)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagNewMinGyr, paramName,
            $"{nameof(VQFParams)}.{nameof(MagNewMinGyr)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagMinUndisturbedTime, paramName,
            $"{nameof(VQFParams)}.{nameof(MagMinUndisturbedTime)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagMaxRejectionTime, paramName,
            $"{nameof(VQFParams)}.{nameof(MagMaxRejectionTime)} must be non-negative and finite.");
        ThrowHelper.ThrowIfNegativeOrNotFinite(MagRejectionFactor, paramName,
            $"{nameof(VQFParams)}.{nameof(MagRejectionFactor)} must be non-negative and finite.");
    }
}
