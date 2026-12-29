import {NativeModules} from 'react-native';

interface WorkerDeviceModule {
  getPublicKey(): Promise<string>;
  sign(payload: string): Promise<string>;
  fingerprint(): Promise<string>;
  isEnrolled(): Promise<boolean>;
  saveEnrollment(deviceKeyId: number): Promise<void>;
  resetEnrollment(): Promise<void>;
}

interface QrScannerModule {
  scan(): Promise<string>;
}

export const workerDevice: WorkerDeviceModule = NativeModules.WorkerDevice;
export const qrScanner: QrScannerModule = NativeModules.QrScanner;
