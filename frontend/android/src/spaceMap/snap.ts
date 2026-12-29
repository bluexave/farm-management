import {CaptureResult} from '../location/types';
import {distanceM, toMetres} from '../shared/projection';
import {SpaceMap} from './types';

export interface NearPoint {
  index: number;
  gapM: number;
  thresholdM: number;
  canClose: boolean;
}

export function snapThresholdM(a: number, b: number): number {
  return Math.min(8, Math.max(2, 1.5 * Math.hypot(a, b)));
}

/**
 * The nearest existing point within the error margin of a new reading. Points
 * that would make a loop of at least three are preferred over recent ones.
 */
export function findNearPoint(map: SpaceMap, reading: CaptureResult): NearPoint | null {
  const near = map.points
    .map((point, index) => ({
      index,
      gapM: distanceM(toMetres(point, reading), {east: 0, north: 0}),
      thresholdM: snapThresholdM(point.uncertaintyM, reading.uncertaintyM),
      canClose: index <= map.points.length - 3,
    }))
    .filter(candidate => candidate.gapM <= candidate.thresholdM)
    .sort((a, b) => Number(b.canClose) - Number(a.canClose) || a.gapM - b.gapM);
  return near[0] ?? null;
}
