export interface LatLon {
  latitude: number;
  longitude: number;
}

export interface Metres {
  east: number;
  north: number;
}

/** WGS84 local tangent approximation, accurate for farm-sized distances. */
export function toMetres(point: LatLon, origin: LatLon): Metres {
  const phi = (origin.latitude * Math.PI) / 180;
  const perDegreeLat =
    111132.92 - 559.82 * Math.cos(2 * phi) + 1.175 * Math.cos(4 * phi) - 0.0023 * Math.cos(6 * phi);
  const perDegreeLon =
    111412.84 * Math.cos(phi) - 93.5 * Math.cos(3 * phi) + 0.118 * Math.cos(5 * phi);
  return {
    east: (point.longitude - origin.longitude) * perDegreeLon,
    north: (point.latitude - origin.latitude) * perDegreeLat,
  };
}

export function distanceM(a: Metres, b: Metres): number {
  return Math.hypot(b.east - a.east, b.north - a.north);
}

/** Degrees clockwise from true north. */
export function bearingDeg(from: Metres, to: Metres): number {
  const degrees = (Math.atan2(to.east - from.east, to.north - from.north) * 180) / Math.PI;
  return (degrees + 360) % 360;
}
