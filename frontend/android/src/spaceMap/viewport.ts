import {Metres} from '../shared/projection';

export const minSpanM = 10;

export interface ScreenPoint {
  x: number;
  y: number;
}

/** Centres the points and uses one scale for both axes, north up. */
export function fitViewport(positions: Metres[], width: number, height: number, padding: number) {
  const easts = positions.length ? positions.map(p => p.east) : [0];
  const norths = positions.length ? positions.map(p => p.north) : [0];
  const [minE, maxE, minN, maxN] = [Math.min(...easts), Math.max(...easts), Math.min(...norths), Math.max(...norths)];
  const pixelsPerMetre = Math.max(0, Math.min(
    (width - 2 * padding) / Math.max(maxE - minE, minSpanM),
    (height - 2 * padding) / Math.max(maxN - minN, minSpanM),
  ));
  const toScreen = (p: Metres): ScreenPoint => ({
    x: width / 2 + (p.east - (minE + maxE) / 2) * pixelsPerMetre,
    y: height / 2 - (p.north - (minN + maxN) / 2) * pixelsPerMetre,
  });
  return {pixelsPerMetre, toScreen};
}

/** The largest 1, 2 or 5 × 10ⁿ metres that fits in maxPixels. */
export function scaleBarM(pixelsPerMetre: number, maxPixels: number): number {
  const limit = maxPixels / pixelsPerMetre;
  const power = 10 ** Math.floor(Math.log10(limit));
  return ([5, 2, 1].find(step => step * power <= limit) ?? 1) * power;
}

export function nearestIndex(points: ScreenPoint[], tap: ScreenPoint, radius: number): number | null {
  let best: number | null = null;
  let bestDistance = radius;
  points.forEach((point, i) => {
    const distance = Math.hypot(point.x - tap.x, point.y - tap.y);
    if (distance <= bestDistance) {
      best = i;
      bestDistance = distance;
    }
  });
  return best;
}
