import {DeviceEventEmitter, NativeModules, PermissionsAndroid} from 'react-native';
import {GpsSample} from './types';

interface LocationCaptureModule {
  start(): Promise<void>;
  stop(): Promise<void>;
}

const native = (): LocationCaptureModule => NativeModules.LocationCapture;

export async function requestLocationPermission(): Promise<boolean> {
  const {ACCESS_FINE_LOCATION, ACCESS_COARSE_LOCATION} = PermissionsAndroid.PERMISSIONS;
  const result = await PermissionsAndroid.requestMultiple([ACCESS_FINE_LOCATION, ACCESS_COARSE_LOCATION]);
  return result[ACCESS_FINE_LOCATION] === PermissionsAndroid.RESULTS.GRANTED;
}

/** Starts GPS and returns a function that stops it. */
export async function startGps(
  onSample: (sample: GpsSample) => void,
  onDisabled: () => void,
): Promise<() => void> {
  const subscriptions = [
    DeviceEventEmitter.addListener('gpsSample', onSample),
    DeviceEventEmitter.addListener('gpsDisabled', onDisabled),
  ];
  const stop = () => {
    subscriptions.forEach(subscription => subscription.remove());
    native().stop().catch(() => {});
  };
  try {
    await native().start();
  } catch (error) {
    stop();
    throw error;
  }
  return stop;
}
