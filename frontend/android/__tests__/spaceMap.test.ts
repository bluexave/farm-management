import {layout, segmentLabel, segments} from '../src/spaceMap/geometry';
import {findNearPoint, snapThresholdM} from '../src/spaceMap/snap';
import {mapStore} from '../src/spaceMap/store';
import {fitViewport, nearestIndex, scaleBarM} from '../src/spaceMap/viewport';
import {reading} from '../testSupport/samples';

const map = () => mapStore.get().current;

beforeEach(() => {
  mapStore.clear();
  [[0, 0], [20, 0], [20, 20], [0, 20]].forEach(([east, north], i) =>
    mapStore.addPoint(reading(east, north, i * 1000)));
});

test('lines carry distance and bearing from north', () => {
  const labels = segments(map(), layout(map()).positions).map(segmentLabel);
  expect(labels).toEqual(['20.1 m · 090°', '19.9 m · 000°', '20.1 m · 270°']);
});

test('a square stays square on a wide canvas, centred and to scale', () => {
  const {toScreen} = fitViewport(layout(map()).positions, 600, 300, 20);
  const [a, b, c] = layout(map()).positions.map(toScreen);
  expect((b.x - a.x) / (b.y - c.y)).toBeCloseTo(20.04 / 19.9, 2);
  expect((a.x + c.x) / 2).toBeCloseTo(300);
  expect((a.y + c.y) / 2).toBeCloseTo(150);
});

test('nearly coincident points are not zoomed past the minimum span', () => {
  expect(fitViewport([{east: 0, north: 0}], 300, 300, 0).pixelsPerMetre).toBe(30);
  expect(scaleBarM(30, 100)).toBe(2);
});

test('a tap selects only a point within reach', () => {
  const points = [{x: 0, y: 0}, {x: 40, y: 0}];
  expect(nearestIndex(points, {x: 30, y: 0}, 32)).toBe(1);
  expect(nearestIndex(points, {x: 200, y: 0}, 32)).toBeNull();
});

test('snap margin follows uncertainty within limits', () => {
  expect(snapThresholdM(0.5, 0.5)).toBe(2);
  expect(snapThresholdM(3, 4)).toBe(7.5);
  expect(snapThresholdM(10, 10)).toBe(8);
});

test('returning to the start offers closing, but the previous point does not', () => {
  expect(findNearPoint(map(), reading(2, 1))).toMatchObject({index: 0, canClose: true});
  expect(findNearPoint(map(), reading(1, 20))).toMatchObject({index: 3, canClose: false});
  expect(findNearPoint(map(), reading(10, 10))).toBeNull();
});

test('closing spreads the gap over time and undo restores the measured shape', () => {
  const measured = layout(map()).positions;
  mapStore.close(map().points[0].id, reading(4, 0, 4000));
  const closed = layout(map());
  expect(closed.misclosureM).toBeCloseTo(4.01, 1);
  expect(closed.positions[0]).toEqual(measured[0]);
  expect(closed.positions[2].east).toBeCloseTo(measured[2].east - closed.misclosureM / 2, 5);
  expect(closed.maxShiftM).toBeCloseTo(closed.misclosureM * 0.75, 5);
  expect(segments(map(), closed.positions)).toHaveLength(4);

  mapStore.undo();
  expect(layout(map()).positions).toEqual(measured);
  expect(map().points).toHaveLength(4);
});

test('a saved map is unaffected by later edits and can be reopened', () => {
  mapStore.save();
  const id = map().id;
  mapStore.startNew();
  mapStore.open(id);
  mapStore.editPoint(map().points[0].id, {name: 'Gate', description: 'North gate'});
  expect(mapStore.get().saved[0].points[0].name).toBe('P1');
  expect(map().points[0].name).toBe('Gate');
});
