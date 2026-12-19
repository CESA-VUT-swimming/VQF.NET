// SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
//
// SPDX-License-Identifier: MIT

namespace VqfNet.Tests;

/// <summary>
/// Compares the C# implementation with reference outputs of the C++ implementation (see generate_reference.py).
/// </summary>
[TestClass]
public sealed class ImplementationComparisonTests
{
    private enum MagInput
    {
        None,
        Normal,
        Disturbed,
    }

    // must match CONFIGS in generate_reference.py
    private static readonly Dictionary<string, (Func<VQFParams, VQFParams> Configure, MagInput Mag, double? SetTauAcc)>
        Configs = new()
        {
            ["default"] = (p => p, MagInput.Normal, null),
            ["default_6d"] = (p => p, MagInput.None, null),
            ["basic"] = (p => p with
            {
                MotionBiasEstEnabled = false,
                RestBiasEstEnabled = false,
                MagDistRejectionEnabled = false,
            }, MagInput.Normal, null),
            ["no_motion_bias"] = (p => p with { MotionBiasEstEnabled = false }, MagInput.Normal, null),
            ["no_rest_bias"] = (p => p with { RestBiasEstEnabled = false }, MagInput.Normal, null),
            ["no_mag_dist_rejection"] = (p => p with { MagDistRejectionEnabled = false }, MagInput.Normal, null),
            ["no_mag_current_tau"] = (p => p with { MagCurrentTau = -1.0 }, MagInput.Normal, null),
            ["custom_tau"] = (p => p with { TauAcc = 1.0, TauMag = 2.0, RestFilterTau = 0.2 }, MagInput.Normal, null),
            ["set_tau_acc"] = (p => p, MagInput.Normal, 1.0),
            ["mag_disturbance"] = (p => p, MagInput.Disturbed, null),
        };

    // must match OFFLINE_CONFIGS in generate_reference.py
    private static readonly Dictionary<string, (Func<VQFParams, VQFParams> Configure, MagInput Mag)> OfflineConfigs =
        new()
        {
            ["offline_default"] = (p => p, MagInput.Normal),
            ["offline_default_6d"] = (p => p, MagInput.None),
            ["offline_no_mag_dist_rejection"] = (p => p with { MagDistRejectionEnabled = false }, MagInput.Normal),
            ["offline_custom_tau"] = (p => p with { TauAcc = 1.0, TauMag = 2.0, BiasSigmaInit = 1.0 }, MagInput.Normal),
            ["offline_mag_disturbance"] = (p => p, MagInput.Disturbed),
        };

    // must match BASIC_CONFIGS in generate_reference.py
    private static readonly Dictionary<string, (Func<VQFParams, VQFParams> Configure, MagInput Mag)> BasicConfigs =
        new()
        {
            ["basicvqf_default"] = (p => p, MagInput.Normal),
            ["basicvqf_6d"] = (p => p, MagInput.None),
            ["basicvqf_custom_tau"] = (p => p with { TauAcc = 1.0, TauMag = 2.0 }, MagInput.Normal),
        };

    // must match SAMPLEWISE_CONFIGS in generate_reference.py (events are applied before the update of the sample)
    private static readonly Dictionary<string, (MagInput Mag, int AccEvery, int MagEvery,
        Dictionary<int, Action<VQF>> Events)> SampleWiseConfigs = new()
        {
            ["multirate"] = (MagInput.Normal, 2, 4, []),
            ["setters"] = (MagInput.Disturbed, 2, 4, new Dictionary<int, Action<VQF>>
            {
                [2000] = v =>
                {
                    v.SetTauMag(5.0);
                    v.SetRestDetectionThresholds(3.0, 0.8);
                },
                // after the reference has been established, before the disturbance
                [5000] = v => v.SetMagRef(44.0, 1.2),
                [7000] = v =>
                {
                    v.SetMotionBiasEstEnabled(false);
                    v.SetRestBiasEstEnabled(false);
                    v.SetMagDistRejectionEnabled(false);
                },
                [8500] = v =>
                {
                    v.SetMotionBiasEstEnabled(true);
                    v.SetRestBiasEstEnabled(true);
                    v.SetMagDistRejectionEnabled(true);
                },
                [10000] = v =>
                {
                    v.SetBiasEstimate(new Vector3D(0.01, -0.02, 0.005), 0.3);
                    v.SetTauAcc(2.0);
                },
                [12500] = v => v.ResetState(),
            }),
        };

    public static IEnumerable<object[]> ConfigNames => Configs.Keys.Select(name => new object[] { name });

    public static IEnumerable<object[]> OfflineConfigNames => OfflineConfigs.Keys.Select(name => new object[] { name });

    [TestMethod]
    [DynamicData(nameof(ConfigNames))]
    public void UpdateBatchMatchesCpp(string name)
    {
        (Func<VQFParams, VQFParams> configure, MagInput magInput, double? setTauAcc) = Configs[name];
        var vqf = new VQF(configure(new VQFParams()), TestData.Ts);

        Vector3D[] gyr = TestData.Gyr;
        Vector3D[] acc = TestData.Acc;
        Vector3D[]? mag = SelectMag(magInput);

        Dictionary<string, double[]> result;
        if (setTauAcc.HasValue)
        {
            int half = gyr.Length / 2;
            Dictionary<string, double[]> first = TestData.Flatten(
                vqf.UpdateBatch(gyr.AsSpan(0, half), acc.AsSpan(0, half), mag.AsSpan(0, half)));
            vqf.SetTauAcc(setTauAcc.Value);
            Dictionary<string, double[]> second = TestData.Flatten(
                vqf.UpdateBatch(gyr.AsSpan(half), acc.AsSpan(half), mag.AsSpan(half)));
            result = first.ToDictionary(e => e.Key, e => e.Value.Concat(second[e.Key]).ToArray());
        }
        else
        {
            result = TestData.Flatten(vqf.UpdateBatch(gyr, acc, mag));
        }

        AssertBatchResult(name, result, mag is not null);
        AssertState(name, vqf.GetState());
    }

    public static IEnumerable<object[]> SampleWiseConfigNames =>
        SampleWiseConfigs.Keys.Select(name => new object[] { name });

    /// <summary>
    /// Compares sample-wise updates with different sampling rates and setter calls during the run with C++.
    /// </summary>
    [TestMethod]
    [DynamicData(nameof(SampleWiseConfigNames))]
    public void SampleWiseUpdatesMatchCpp(string name)
    {
        (MagInput magInput, int accEvery, int magEvery, Dictionary<int, Action<VQF>> events) = SampleWiseConfigs[name];
        double ts = TestData.Ts;
        var vqf = new VQF(ts, accEvery * ts, magEvery * ts);
        Vector3D[] gyr = TestData.Gyr;
        Vector3D[] acc = TestData.Acc;
        Vector3D[]? mag = SelectMag(magInput);

        var result = new Dictionary<string, List<double>>();
        void Add(string key, params double[] values)
        {
            if (!result.TryGetValue(key, out List<double>? list))
            {
                result[key] = list = [];
            }
            list.AddRange(values);
        }

        for (int i = 0; i < gyr.Length; i++)
        {
            if (events.TryGetValue(i, out Action<VQF>? apply))
            {
                apply(vqf);
            }
            vqf.UpdateGyr(gyr[i]);
            if (i % accEvery == 0)
            {
                vqf.UpdateAcc(acc[i]);
            }
            if (mag is not null && i % magEvery == 0)
            {
                vqf.UpdateMag(mag[i]);
            }

            Add("quat3D", vqf.Quat3D.ToArray());
            Add("quat6D", vqf.Quat6D.ToArray());
            Add("quat9D", vqf.Quat9D.ToArray());
            Add("delta", vqf.Delta);
            Add("bias", vqf.BiasEstimate.ToArray());
            Add("biasSigma", vqf.BiasSigma);
            Add("restDetected", vqf.RestDetected ? 1.0 : 0.0);
            Add("magDistDetected", vqf.MagDistDetected ? 1.0 : 0.0);
            (double restGyr, double restAcc) = vqf.RelativeRestDeviations;
            Add("relativeRestDeviations", restGyr, restAcc);
            Add("magRefNorm", vqf.MagRefNorm);
            Add("magRefDip", vqf.MagRefDip);
        }

        AssertSameKeys(ReferenceOutputKeys(name), result.Keys, $"{name}: outputs");
        foreach (KeyValuePair<string, List<double>> entry in result)
        {
            TestData.AssertClose(TestData.Reference[$"{name}__{entry.Key}"], [.. entry.Value], $"{name}: {entry.Key}");
        }
        AssertState(name, vqf.GetState());
    }

    public static IEnumerable<object[]> BasicConfigNames => BasicConfigs.Keys.Select(name => new object[] { name });

    /// <summary>
    /// The full version with bias estimation and magnetic disturbance rejection disabled must be equivalent to the
    /// basic version (C++ BasicVQF), which is therefore not ported separately.
    /// </summary>
    [TestMethod]
    [DynamicData(nameof(BasicConfigNames))]
    public void FullVersionWithoutBiasAndRejectionMatchesCppBasicVQF(string name)
    {
        (Func<VQFParams, VQFParams> configure, MagInput magInput) = BasicConfigs[name];
        VQFParams parameters = configure(new VQFParams
        {
            MotionBiasEstEnabled = false,
            RestBiasEstEnabled = false,
            MagDistRejectionEnabled = false,
        });
        Vector3D[]? mag = SelectMag(magInput);
        Dictionary<string, double[]> result = TestData.Flatten(
            new VQF(parameters, TestData.Ts).UpdateBatch(TestData.Gyr, TestData.Acc, mag));

        string[] keys = mag is null ? ["quat6D"] : ["quat6D", "quat9D", "delta"];
        AssertSameKeys(ReferenceOutputKeys(name), keys, $"{name}: outputs");
        foreach (string key in keys)
        {
            TestData.AssertClose(TestData.Reference[$"{name}__{key}"], result[key], $"{name}: {key}");
        }
    }

    [TestMethod]
    [DynamicData(nameof(OfflineConfigNames))]
    public void OfflineMatchesCpp(string name)
    {
        (Func<VQFParams, VQFParams> configure, MagInput magInput) = OfflineConfigs[name];
        VQFParams parameters = configure(new VQFParams());

        Vector3D[]? mag = SelectMag(magInput);
        Dictionary<string, double[]> result = TestData.Flatten(mag is null
            ? OfflineVQF.Run(TestData.Gyr, TestData.Acc, TestData.Ts, parameters)
            : OfflineVQF.Run(TestData.Gyr, TestData.Acc, mag, TestData.Ts, parameters));

        AssertBatchResult(name, result, mag is not null);
    }

    /// <summary>
    /// Every configuration in the reference data must be compared, so that a configuration added only to
    /// generate_reference.py is not silently ignored.
    /// </summary>
    [TestMethod]
    public void AllReferenceConfigsAreCompared()
    {
        string[] referenceConfigs = [.. TestData.Reference.Keys
            .Select(key => key[..key.IndexOf("__", StringComparison.Ordinal)])
            .Distinct()];
        string[] configs = [.. Configs.Keys, .. OfflineConfigs.Keys, .. BasicConfigs.Keys, .. SampleWiseConfigs.Keys];
        AssertSameKeys(referenceConfigs, configs, "configurations");
    }

    private static void AssertSameKeys(IEnumerable<string> expected, IEnumerable<string> actual, string message) =>
        Assert.AreSequenceEqual(
            [.. expected.OrderBy(k => k, StringComparer.Ordinal)],
            [.. actual.OrderBy(k => k, StringComparer.Ordinal)],
            message);

    /// <summary>
    /// Returns the output names (without the final state) of a configuration in the reference data.
    /// </summary>
    private static string[] ReferenceOutputKeys(string name)
    {
        string prefix = $"{name}__";
        return [.. TestData.Reference.Keys
            .Where(key => key.StartsWith(prefix, StringComparison.Ordinal)
                && !key.StartsWith($"{prefix}state__", StringComparison.Ordinal))
            .Select(key => key[prefix.Length..])];
    }

    private static Vector3D[]? SelectMag(MagInput magInput) => magInput switch
    {
        MagInput.Normal => TestData.Mag,
        MagInput.Disturbed => TestData.DisturbedMag,
        _ => null,
    };

    private static void AssertBatchResult(string name, Dictionary<string, double[]> result, bool useMag)
    {
        string[] keys = useMag
            ? ["quat6D", "bias", "biasSigma", "restDetected", "quat9D", "delta", "magDistDetected"]
            : ["quat6D", "bias", "biasSigma", "restDetected"];
        string[] actualKeys = [.. result.Keys];
        AssertSameKeys(keys, actualKeys, $"{name}: outputs");
        AssertSameKeys(ReferenceOutputKeys(name), keys, $"{name}: reference outputs");
        foreach (string key in keys)
        {
            TestData.AssertClose(TestData.Reference[$"{name}__{key}"], result[key], $"{name}: {key}");
        }
    }

    private static void AssertState(string name, VQFState state)
    {
        string prefix = $"{name}__state__";
        int comparedCount = 0;
        foreach (KeyValuePair<string, double[]> entry in TestData.Reference.Where(
            e => e.Key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            string key = entry.Key[prefix.Length..];
            string propertyName = char.ToUpperInvariant(key[0]) + key[1..];
            System.Reflection.PropertyInfo? property = typeof(VQFState).GetProperty(propertyName);
            Assert.IsNotNull(property, $"VQFState has no property {propertyName}");
            double[] actual = property.GetValue(state) switch
            {
                double[] array => array,
                double scalar => [scalar],
                bool flag => [flag ? 1.0 : 0.0],
                _ => throw new InvalidOperationException($"Unexpected type of {propertyName}"),
            };
            TestData.AssertClose(entry.Value, actual, $"{name}: state.{propertyName}");
            comparedCount++;
        }
        Assert.AreEqual(typeof(VQFState).GetProperties().Length, comparedCount,
            "Not all state properties have been compared.");
    }
}
