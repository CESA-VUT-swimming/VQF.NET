#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Roman Ondráček <Roman.Ondracek@vutbr.cz>
#
# SPDX-License-Identifier: MIT
"""Generates reference_data.npz for the C# tests using the C++ implementation (vqf.VQF, vqf.BasicVQF, vqf.offlineVQF).

Usage (with the vqf Python package built from the external/vqf submodule installed):

    pip install ./external/vqf
    python Vqf.Tests/generate_reference.py

The file is not committed. It is generated in CI from the C++ code of the pinned upstream version (external/vqf
submodule) so that updating the submodule makes the C# tests detect any C++ fix that has not been ported yet.
"""
from pathlib import Path

import numpy as np

from vqf import VQF, BasicVQF, offlineVQF

HERE = Path(__file__).resolve().parent
IMU_DATA = HERE.parent / 'external' / 'vqf' / 'tests' / 'imu_data.npz'
OUTPUT = HERE / 'reference_data.npz'

# must match the configurations in ImplementationComparisonTests.cs
CONFIGS = {
    'default': dict(params={}, mag=True),
    'default_6d': dict(params={}, mag=False),
    'basic': dict(params=dict(motionBiasEstEnabled=False, restBiasEstEnabled=False, magDistRejectionEnabled=False),
                  mag=True),
    'no_motion_bias': dict(params=dict(motionBiasEstEnabled=False), mag=True),
    'no_rest_bias': dict(params=dict(restBiasEstEnabled=False), mag=True),
    'no_mag_dist_rejection': dict(params=dict(magDistRejectionEnabled=False), mag=True),
    'no_mag_current_tau': dict(params=dict(magCurrentTau=-1.0), mag=True),
    'custom_tau': dict(params=dict(tauAcc=1.0, tauMag=2.0, restFilterTau=0.2), mag=True),
    # tauAcc is changed to 1.0 after half of the samples using setTauAcc
    'set_tau_acc': dict(params={}, mag=True, setTauAcc=1.0),
    'mag_disturbance': dict(params={}, mag='disturbed'),
}

OFFLINE_CONFIGS = {
    'offline_default': dict(params={}, mag=True),
    'offline_default_6d': dict(params={}, mag=False),
    'offline_no_mag_dist_rejection': dict(params=dict(magDistRejectionEnabled=False), mag=True),
    'offline_custom_tau': dict(params=dict(tauAcc=1.0, tauMag=2.0, biasSigmaInit=1.0), mag=True),
    'offline_mag_disturbance': dict(params={}, mag='disturbed'),
}


# outputs of the C++ basic version, which the C# full version must reproduce with bias estimation and magnetic
# disturbance rejection disabled
BASIC_CONFIGS = {
    'basicvqf_default': dict(params={}, mag=True),
    'basicvqf_6d': dict(params={}, mag=False),
    'basicvqf_custom_tau': dict(params=dict(tauAcc=1.0, tauMag=2.0), mag=True),
}

# sample-wise updates via updateGyr/updateAcc/updateMag (must match SampleWiseConfigs in ImplementationComparisonTests.cs)
# accEvery/magEvery: acc and mag are only updated every n-th sample (with accTs = accEvery*Ts and magTs = magEvery*Ts)
# events: setter calls applied before the update of the given sample index
SAMPLEWISE_CONFIGS = {
    'multirate': dict(params={}, mag=True, accEvery=2, magEvery=4, events={}),
    'setters': dict(params={}, mag='disturbed', accEvery=2, magEvery=4, events={
        2000: [('setTauMag', 5.0), ('setRestDetectionThresholds', 3.0, 0.8)],
        5000: [('setMagRef', 44.0, 1.2)],  # after the reference has been established, before the disturbance
        7000: [('setMotionBiasEstEnabled', False), ('setRestBiasEstEnabled', False),
               ('setMagDistRejectionEnabled', False)],
        8500: [('setMotionBiasEstEnabled', True), ('setRestBiasEstEnabled', True),
               ('setMagDistRejectionEnabled', True)],
        10000: [('setBiasEstimate', np.array([0.01, -0.02, 0.005]), 0.3), ('setTauAcc', 2.0)],
        12500: [('resetState',)],
    }),
}


def runSampleWise(gyr, acc, mag, Ts, config):
    """Runs the sample-wise updates and records all outputs after every sample."""
    accEvery, magEvery = config['accEvery'], config['magEvery']
    vqf = VQF(Ts, accEvery * Ts, magEvery * Ts, **config['params'])
    keys = ['quat3D', 'quat6D', 'quat9D', 'delta', 'bias', 'biasSigma', 'restDetected', 'magDistDetected',
            'relativeRestDeviations', 'magRefNorm', 'magRefDip']
    res = {k: [] for k in keys}
    for i in range(gyr.shape[0]):
        for name, *args in config['events'].get(i, []):
            getattr(vqf, name)(*args)
        vqf.updateGyr(gyr[i])
        if i % accEvery == 0:
            vqf.updateAcc(acc[i])
        if mag is not None and i % magEvery == 0:
            vqf.updateMag(mag[i])
        bias, sigma = vqf.getBiasEstimate()
        for key, value in [('quat3D', vqf.getQuat3D()), ('quat6D', vqf.getQuat6D()), ('quat9D', vqf.getQuat9D()),
                           ('delta', vqf.getDelta()), ('bias', bias), ('biasSigma', sigma),
                           ('restDetected', vqf.getRestDetected()), ('magDistDetected', vqf.getMagDistDetected()),
                           ('relativeRestDeviations', vqf.getRelativeRestDeviations()),
                           ('magRefNorm', vqf.getMagRefNorm()), ('magRefDip', vqf.getMagRefDip())]:
            res[key].append(np.atleast_1d(np.asarray(value, dtype=np.float64)))
    return {k: np.concatenate(v) for k, v in res.items()}, vqf


def disturbMag(mag):
    """Adds a synthetic magnetic disturbance (see TestData.DisturbedMag).

    It starts after the magnetic reference has been established (around sample 4500), so that the detection of a new
    disturbance is tested as well as the acceptance of the disturbed field as the new reference.
    """
    mag = mag.copy()
    mag[6000:12000] += [20.0, -10.0, 5.0]  # constant offset in the sensor frame, e.g. caused by a nearby magnet
    return mag


def selectMag(mag, config):
    if config['mag'] == 'disturbed':
        return disturbMag(mag)
    return mag if config['mag'] else None


def main():
    data = np.load(IMU_DATA)
    gyr = np.ascontiguousarray(data['gyr'], dtype=np.float64)
    acc = np.ascontiguousarray(data['acc'], dtype=np.float64)
    mag = np.ascontiguousarray(data['mag'], dtype=np.float64)
    Ts = 1 / float(data['sampling_rate'])
    N = gyr.shape[0]

    out = {}
    for name, config in CONFIGS.items():
        vqf = VQF(Ts, **config['params'])
        m = selectMag(mag, config)
        if 'setTauAcc' in config:
            half = N // 2
            first = vqf.updateBatch(gyr[:half], acc[:half], m[:half] if m is not None else None)
            vqf.setTauAcc(config['setTauAcc'])
            second = vqf.updateBatch(gyr[half:], acc[half:], m[half:] if m is not None else None)
            res = {k: np.concatenate([first[k], second[k]]) for k in first}
        else:
            res = vqf.updateBatch(gyr, acc, m)

        for key, value in res.items():
            out[f'{name}__{key}'] = np.asarray(value, dtype=np.float64)
        for key, value in vqf.state.items():
            out[f'{name}__state__{key}'] = np.atleast_1d(np.asarray(value, dtype=np.float64))

    for name, config in SAMPLEWISE_CONFIGS.items():
        res, vqf = runSampleWise(gyr, acc, selectMag(mag, config), Ts, config)
        for key, value in res.items():
            out[f'{name}__{key}'] = value
        for key, value in vqf.state.items():
            out[f'{name}__state__{key}'] = np.atleast_1d(np.asarray(value, dtype=np.float64))

    for name, config in BASIC_CONFIGS.items():
        res = BasicVQF(Ts, **config['params']).updateBatch(gyr, acc, selectMag(mag, config))
        for key, value in res.items():
            out[f'{name}__{key}'] = np.asarray(value, dtype=np.float64)

    for name, config in OFFLINE_CONFIGS.items():
        res = offlineVQF(gyr, acc, selectMag(mag, config), Ts, config['params'])
        for key, value in res.items():
            out[f'{name}__{key}'] = np.asarray(value, dtype=np.float64)

    np.savez_compressed(OUTPUT, **out)
    print(f'wrote {OUTPUT} ({OUTPUT.stat().st_size} bytes)')


if __name__ == '__main__':
    main()
