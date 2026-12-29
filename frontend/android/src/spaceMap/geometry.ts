import {bearingDeg, distanceM, Metres, toMetres} from '../shared/projection';
import {SpaceMap} from './types';

export interface Layout {
  positions: Metres[];
  misclosureM: number;
  maxShiftM: number;
}

/**
 * Positions in metres from the first point. A closed map spreads the gap between
 * the anchor and the closing reading over the loop, in proportion to time.
 */
export function layout(map: SpaceMap): Layout {
  const origin = map.points[0];
  const positions = map.points.map(point => toMetres(point, origin));
  const anchor = map.points.findIndex(point => point.id === map.closure?.anchorId);
  if (!map.closure || anchor < 0) return {positions, misclosureM: 0, maxShiftM: 0};

  const closing = toMetres(map.closure.closingReading, origin);
  const gap = {east: positions[anchor].east - closing.east, north: positions[anchor].north - closing.north};
  const misclosureM = Math.hypot(gap.east, gap.north);
  const start = map.points[anchor].capturedAtMs;
  const duration = map.closure.closingReading.capturedAtMs - start;
  let maxShiftM = 0;
  const adjusted = positions.map((position, i) => {
    if (i <= anchor) return position;
    const share = (map.points[i].capturedAtMs - start) / duration;
    maxShiftM = Math.max(maxShiftM, share * misclosureM);
    return {east: position.east + gap.east * share, north: position.north + gap.north * share};
  });
  return {positions: adjusted, misclosureM, maxShiftM};
}

export interface Segment {
  from: number;
  to: number;
  distanceM: number;
  bearingDeg: number;
}

export function segments(map: SpaceMap, positions: Metres[]): Segment[] {
  const pairs = positions.slice(1).map((_, i) => [i, i + 1]);
  const anchor = map.points.findIndex(point => point.id === map.closure?.anchorId);
  if (anchor >= 0) pairs.push([positions.length - 1, anchor]);
  return pairs.map(([from, to]) => ({
    from,
    to,
    distanceM: distanceM(positions[from], positions[to]),
    bearingDeg: bearingDeg(positions[from], positions[to]),
  }));
}

export function segmentLabel(segment: Segment): string {
  const bearing = String(Math.round(segment.bearingDeg) % 360).padStart(3, '0');
  return `${segment.distanceM.toFixed(1)} m · ${bearing}°`;
}
