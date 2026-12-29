import React from 'react';
import ReactTestRenderer from 'react-test-renderer';
import {Alert, Button, DeviceEventEmitter, NativeModules, PermissionsAndroid} from 'react-native';
import {SpaceMapScreen} from '../src/spaceMap/SpaceMapScreen';
import {mapStore} from '../src/spaceMap/store';
import {sample} from '../testSupport/samples';

const gps = {start: jest.fn(), stop: jest.fn()};
let tree: ReactTestRenderer.ReactTestRenderer;

beforeEach(async () => {
  jest.useFakeTimers();
  mapStore.clear();
  NativeModules.LocationCapture = gps;
  gps.start.mockReset().mockResolvedValue(undefined);
  gps.stop.mockReset().mockResolvedValue(undefined);
  jest.spyOn(PermissionsAndroid, 'requestMultiple').mockResolvedValue(
    {'android.permission.ACCESS_FINE_LOCATION': 'granted'} as never,
  );
  await ReactTestRenderer.act(async () => {
    tree = ReactTestRenderer.create(<SpaceMapScreen error="" onReset={() => {}} />);
  });
});

afterEach(() => {
  ReactTestRenderer.act(() => tree.unmount());
  jest.useRealTimers();
});

async function press(title: string) {
  const button = tree.root.findAllByType(Button).find(item => item.props.title === title);
  await ReactTestRenderer.act(async () => { button!.props.onPress(); });
}

function measure(count: number, accuracyM = 3) {
  ReactTestRenderer.act(() => {
    for (let i = 0; i < count; i++) {
      DeviceEventEmitter.emit('gpsSample', sample(i, {accuracyM}));
      jest.advanceTimersByTime(1000);
    }
    jest.advanceTimersByTime(15000 - count * 1000);
  });
}

test('a 15 second measurement adds a point and stops GPS', async () => {
  await press('Add point');
  measure(15);
  expect(mapStore.get().current.points).toHaveLength(1);
  expect(gps.stop).toHaveBeenCalled();
});

test('low confidence asks to measure again, then allows keeping it', async () => {
  await press('Add point');
  measure(15, 10);
  await press('Measure again');
  measure(15, 10);
  await press('Measure again');
  measure(15, 10);
  expect(mapStore.get().current.points).toHaveLength(0);
  await press('Keep as low confidence');
  expect(mapStore.get().current.points).toHaveLength(1);
});

test('a second reading at the same spot asks before adding it', async () => {
  const alert = jest.spyOn(Alert, 'alert').mockImplementation(() => {});
  await press('Add point');
  measure(15);
  await press('Add point');
  measure(15);
  expect(alert.mock.calls[0][0]).toBe('Possible duplicate point');
  expect(mapStore.get().current.points).toHaveLength(1);
});

test('cancelling stops GPS and ignores later readings', async () => {
  await press('Add point');
  await press('Cancel');
  measure(15);
  expect(gps.stop).toHaveBeenCalled();
  expect(mapStore.get().current.points).toHaveLength(0);
});
