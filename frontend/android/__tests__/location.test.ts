import {evaluateSamples} from '../src/location/evaluateSamples';
import {metre, sample} from '../testSupport/samples';

const fifteen = Array.from({length: 15}, (_, i) => sample(i));

test('steady readings give a confident average', () => {
  const result = evaluateSamples(fifteen)!;
  expect(result.latitude).toBeCloseTo(1, 7);
  expect(result.longitude).toBeCloseTo(103, 7);
  expect(result.confidence).toBe(100);
});

test('an outlier is dropped from the average', () => {
  const result = evaluateSamples([...fifteen.slice(0, 14), sample(14, {latitude: 1 + 20 * metre})])!;
  expect(result.keptCount).toBe(14);
  expect(result.latitude).toBeCloseTo(1, 7);
});

test('mocked, stale, inaccurate and duplicate readings do not count', () => {
  const bad = [
    sample(9, {mocked: true}),
    sample(10, {ageMs: 5000}),
    sample(11, {accuracyM: 25}),
    sample(12, {accuracyM: null}),
    sample(0),
  ];
  expect(evaluateSamples([...fifteen.slice(0, 9), ...bad])).toBeNull();
});

test('poor accuracy and drifting readings lower confidence below the retake threshold', () => {
  const drifting = fifteen.map((_, i) => sample(i, {accuracyM: 9, latitude: 1 + i * 0.5 * metre}));
  expect(evaluateSamples(drifting)!.confidence).toBeLessThan(70);
});
