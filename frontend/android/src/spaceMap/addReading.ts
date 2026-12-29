import {Alert} from 'react-native';
import {CaptureResult} from '../location/types';
import {findNearPoint} from './snap';
import {mapStore} from './store';

/** Adds the reading, asking first when it is close to an existing point. */
export function addReading(reading: CaptureResult, retake: () => void) {
  const map = mapStore.get().current;
  const near = findNearPoint(map, reading);
  if (!near) {
    mapStore.addPoint(reading);
    return;
  }
  const point = map.points[near.index];
  Alert.alert(
    near.canClose ? 'Close the shape?' : 'Possible duplicate point',
    `${near.gapM.toFixed(1)} m from ${point.name} (error margin ${near.thresholdM.toFixed(1)} m).`,
    [
      {text: 'Retake', onPress: retake},
      {text: 'Keep separate', onPress: () => mapStore.addPoint(reading)},
      ...(near.canClose ? [{text: 'Close shape', onPress: () => mapStore.close(point.id, reading)}] : []),
    ],
    {cancelable: false},
  );
}
