import {CaptureResult, GpsSample} from '../src/location/types';

export const metre = 1 / 111000; // roughly one metre in degrees near the equator

export function sample(i: number, change: Partial<GpsSample> = {}): GpsSample {
  return {
    latitude: 1, longitude: 103, accuracyM: 3, speedMps: 0, timeMs: i * 1000,
    ageMs: 100, mocked: false, satellites: 9, ...change,
  };
}

export function reading(east: number, north: number, atMs = 0): CaptureResult {
  return {
    latitude: north * metre, longitude: east * metre, capturedAtMs: atMs, uncertaintyM: 3,
    confidence: 90, spreadM: 0, driftM: 0, keptCount: 15, samples: [],
  };
}
