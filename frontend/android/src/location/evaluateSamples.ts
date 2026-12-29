import {distanceM, Metres, toMetres} from '../shared/projection';
import {captureConfig as config} from './captureConfig';
import {CaptureResult, GpsSample} from './types';

interface Reading extends Metres {
  sample: GpsSample;
  accuracyM: number;
}

export function isUsable(sample: GpsSample): boolean {
  return !sample.mocked && sample.ageMs <= config.maxAgeMs &&
    sample.accuracyM !== null && sample.accuracyM <= config.maxAccuracyM;
}

function median(values: number[]): number {
  const sorted = [...values].sort((a, b) => a - b);
  const middle = Math.floor(sorted.length / 2);
  return sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
}

function weightedCentre(readings: Reading[]): Metres {
  let east = 0;
  let north = 0;
  let total = 0;
  for (const reading of readings) {
    // Floor the accuracy so a zero report cannot take all the weight.
    const weight = 1 / Math.max(reading.accuracyM, 0.5) ** 2;
    east += reading.east * weight;
    north += reading.north * weight;
    total += weight;
  }
  return {east: east / total, north: north / total};
}

function score(value: number, [full, zero, weight]: readonly [number, number, number]): number {
  return weight * Math.min(1, Math.max(0, (value - zero) / (full - zero)));
}

/** Returns null when too few readings survive filtering. */
export function evaluateSamples(samples: GpsSample[]): CaptureResult | null {
  const seen = new Set<number>();
  const usable = samples.filter(sample => {
    if (!isUsable(sample) || seen.has(sample.timeMs)) return false;
    seen.add(sample.timeMs);
    return true;
  });
  if (usable.length < config.minSamples) return null;

  const origin = usable[0];
  const readings: Reading[] = usable.map(sample => ({
    ...toMetres(sample, origin), sample, accuracyM: sample.accuracyM!,
  }));
  const middle = {east: median(readings.map(r => r.east)), north: median(readings.map(r => r.north))};
  const distances = readings.map(r => distanceM(middle, r));
  const typical = median(distances);
  const mad = median(distances.map(d => Math.abs(d - typical)));
  const radius = Math.max(config.minOutlierRadiusM, typical + config.outlierMads * 1.4826 * mad);
  const kept = readings.filter((_, i) => distances[i] <= radius);
  if (kept.length < config.minSamples) return null;

  const centre = weightedCentre(kept);
  const spreadM = Math.sqrt(kept.reduce((sum, r) => sum + distanceM(centre, r) ** 2, 0) / kept.length);
  const half = Math.floor(kept.length / 2);
  const driftM = distanceM(weightedCentre(kept.slice(0, half)), weightedCentre(kept.slice(half)));
  const uncertaintyM = median(kept.map(r => r.accuracyM));
  const confidence = Math.round(
    score(uncertaintyM, config.score.accuracyM) +
    score(spreadM, config.score.spreadM) +
    score(kept.length / config.expectedSamples, config.score.keptShare) +
    score(driftM, config.score.driftM),
  );

  // Invert the projection, which is linear around the origin.
  const unit = toMetres({latitude: origin.latitude + 1, longitude: origin.longitude + 1}, origin);
  return {
    latitude: origin.latitude + centre.north / unit.north,
    longitude: origin.longitude + centre.east / unit.east,
    capturedAtMs: kept.reduce((sum, r) => sum + r.sample.timeMs, 0) / kept.length,
    uncertaintyM,
    confidence,
    spreadM,
    driftM,
    keptCount: kept.length,
    samples,
  };
}
