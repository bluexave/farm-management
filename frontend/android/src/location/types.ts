export interface GpsSample {
  latitude: number;
  longitude: number;
  accuracyM: number | null;
  speedMps: number | null;
  timeMs: number; // monotonic
  ageMs: number;
  mocked: boolean;
  satellites: number;
}

export interface CaptureResult {
  latitude: number;
  longitude: number;
  capturedAtMs: number;
  uncertaintyM: number;
  confidence: number;
  spreadM: number;
  driftM: number;
  keptCount: number;
  samples: GpsSample[];
}
