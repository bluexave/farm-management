/** Starting values, to be tuned from field tests. */
export const captureConfig = {
  durationMs: 15000,
  fixTimeoutMs: 60000,
  expectedSamples: 15,
  minSamples: 10,
  maxAccuracyM: 10,
  maxAgeMs: 2000,
  minOutlierRadiusM: 1,
  outlierMads: 3,
  minConfidence: 70,
  retakesBeforeKeepLow: 2,
  // [value scoring 100%, value scoring 0%, weight]
  score: {
    accuracyM: [3, 10, 40],
    spreadM: [0.5, 3, 25],
    keptShare: [1, 0.5, 20],
    driftM: [0.5, 2, 15],
  },
} as const;
