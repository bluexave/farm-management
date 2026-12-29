import React from 'react';
import ReactTestRenderer from 'react-test-renderer';
import {Button, NativeModules, TextInput} from 'react-native';
import App from '../App';
import {validApiAddress} from '../src/enrollment/validApiAddress';

jest.mock('react-native', () => {
  const actual = jest.requireActual('react-native');
  actual.NativeModules.QrScanner = {scan: jest.fn()};
  actual.NativeModules.WorkerDevice = {
    isEnrolled: jest.fn(),
    getPublicKey: jest.fn(),
    sign: jest.fn(),
    saveEnrollment: jest.fn(),
    fingerprint: jest.fn(),
    resetEnrollment: jest.fn(),
  };
  return actual;
});

jest.mock('react-native-safe-area-context', () => {
  return {
    SafeAreaProvider: ({children}: {children: React.ReactNode}) => children,
    SafeAreaView: ({children}: {children: React.ReactNode}) => children,
  };
});

const device = NativeModules.WorkerDevice;
const scanner = NativeModules.QrScanner;

test('only accepts HTTPS addresses without credentials or query', () => {
  expect(validApiAddress('https://farm.example')).toBe(true);
  expect(validApiAddress('http://farm.example')).toBe(false);
  expect(validApiAddress('https://user@farm.example')).toBe(false);
  expect(validApiAddress('https://farm.example/?code=1234')).toBe(false);
});

test('shows the space map only when enrollment is available locally', async () => {
  device.isEnrolled.mockResolvedValue(true);
  let tree: ReactTestRenderer.ReactTestRenderer;
  await ReactTestRenderer.act(async () => { tree = ReactTestRenderer.create(<App />); });
  expect(JSON.stringify(tree!.toJSON())).toContain('Add point');
});

test('shows setup rather than the space map when not enrolled', async () => {
  device.isEnrolled.mockResolvedValue(false);
  let tree: ReactTestRenderer.ReactTestRenderer;
  await ReactTestRenderer.act(async () => { tree = ReactTestRenderer.create(<App />); });
  expect(JSON.stringify(tree!.toJSON())).toContain('Enroll this device');
  expect(JSON.stringify(tree!.toJSON())).not.toContain('Add point');
});

test('enrollment displays the space map only after the server and local save succeed', async () => {
  device.isEnrolled.mockResolvedValue(false);
  scanner.scan.mockResolvedValue('https://farm.example');
  device.getPublicKey.mockResolvedValue('public-key');
  device.sign.mockResolvedValue('signature');
  device.saveEnrollment.mockResolvedValue(undefined);
  globalThis.fetch = jest.fn().mockResolvedValue({
    ok: true, status: 200, json: async () => ({deviceKeyId: 7}),
  });
  let tree: ReactTestRenderer.ReactTestRenderer;
  await ReactTestRenderer.act(async () => { tree = ReactTestRenderer.create(<App />); });
  const press = async (title: string) => {
    const button = tree!.root.findAllByType(Button).find(item => item.props.title === title);
    await ReactTestRenderer.act(async () => { button!.props.onPress(); });
  };
  await press('Scan QR code');
  await press('Confirm trusted address');
  await ReactTestRenderer.act(async () => {
    tree!.root.findByType(TextInput).props.onChangeText('1234');
  });
  await press('Enroll');
  expect(device.sign).toHaveBeenCalledWith('sylvalens-enrollment-v1:1234');
  expect(device.saveEnrollment).toHaveBeenCalledWith(7);
  expect(JSON.stringify(tree!.toJSON())).toContain('Add point');
});

test('a blocked device displays its fingerprint without enrolling', async () => {
  device.isEnrolled.mockResolvedValue(false);
  scanner.scan.mockResolvedValue('https://farm.example');
  device.getPublicKey.mockResolvedValue('public-key');
  device.sign.mockResolvedValue('signature');
  device.fingerprint.mockResolvedValue('ABC123');
  device.saveEnrollment.mockClear();
  globalThis.fetch = jest.fn().mockResolvedValue({ok: false, status: 423});
  let tree: ReactTestRenderer.ReactTestRenderer;
  await ReactTestRenderer.act(async () => { tree = ReactTestRenderer.create(<App />); });
  const press = async (title: string) => {
    const button = tree!.root.findAllByType(Button).find(item => item.props.title === title);
    await ReactTestRenderer.act(async () => { button!.props.onPress(); });
  };
  await press('Scan QR code');
  await press('Confirm trusted address');
  await ReactTestRenderer.act(async () => {
    tree!.root.findByType(TextInput).props.onChangeText('1234');
  });
  await press('Enroll');
  expect(JSON.stringify(tree!.toJSON())).toContain('ABC123');
  expect(JSON.stringify(tree!.toJSON())).not.toContain('Add point');
  expect(device.saveEnrollment).not.toHaveBeenCalled();
});
