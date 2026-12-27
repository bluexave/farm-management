import React, {useEffect, useState} from 'react';
import {ActivityIndicator, Alert, Button, NativeModules, ScrollView, StyleSheet, Text, TextInput} from 'react-native';
import {SafeAreaProvider, SafeAreaView} from 'react-native-safe-area-context';

interface DeviceModule {
  scan(): Promise<string>;
  getPublicKey(): Promise<string>;
  sign(payload: string): Promise<string>;
  fingerprint(): Promise<string>;
  isEnrolled(): Promise<boolean>;
  saveEnrollment(deviceKeyId: number): Promise<void>;
  resetEnrollment(): Promise<void>;
}

const device: DeviceModule = NativeModules.WorkerDevice;

export function validApiAddress(value: string): boolean {
  const match = /^https:\/\/([a-z0-9.-]+)(?::([0-9]{1,5}))?\/?$/i.exec(value);
  if (!match || (match[2] && Number(match[2]) > 65535)) return false;
  return match[1].split('.').every(label =>
    /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/i.test(label) && label.length <= 63,
  );
}

function App() {
  const [enrolled, setEnrolled] = useState(false);
  const [loading, setLoading] = useState(true);
  const [api, setApi] = useState('');
  const [confirmed, setConfirmed] = useState(false);
  const [code, setCode] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    device.isEnrolled()
      .then(setEnrolled)
      .catch(() => setError('Could not read the device key. Contact admin.'))
      .finally(() => setLoading(false));
  }, []);

  async function scan() {
    setError('');
    try {
      const scanned = await device.scan();
      if (!validApiAddress(scanned)) {
        setError('Invalid QR code. Scan the HTTPS address from the trusted backoffice.');
        return;
      }
      setApi(scanned.replace(/\/$/, ''));
      setConfirmed(false);
    } catch {
      setError('QR scan cancelled or camera unavailable. Allow camera access and retry.');
    }
  }

  async function enroll() {
    if (!confirmed || !/^[0-9]{4}$/.test(code)) {
      setError('Confirm the trusted address and enter the four-digit code.');
      return;
    }
    setLoading(true);
    setError('');
    try {
      const publicKey = await device.getPublicKey();
      const signature = await device.sign(`sylvalens-enrollment-v1:${code}`);
      const response = await fetch(`${api}/api/auth/worker/enroll`, {
        method: 'POST',
        headers: {'Content-Type': 'application/json'},
        body: JSON.stringify({code, publicKey, signature}),
      });
      if (response.status === 423) {
        const fingerprint = await device.fingerprint();
        setError(`Device blocked. Contact admin to unblock.\nFingerprint: ${fingerprint}`);
        return;
      }
      if (response.status === 401) {
        setError('Enrollment failed. Check the code or contact admin for a new code.');
        return;
      }
      if (!response.ok) {
        setError('Enrollment failed. Contact admin before retrying.');
        return;
      }
      const result: {deviceKeyId?: unknown} = await response.json();
      if (typeof result.deviceKeyId !== 'number' || !Number.isInteger(result.deviceKeyId) || result.deviceKeyId <= 0) {
        throw new Error('Invalid enrollment response');
      }
      await device.saveEnrollment(result.deviceKeyId);
      setCode('');
      setEnrolled(true);
    } catch {
      setError('Enrollment could not be completed. If the code was used, ask admin to restart enrollment before retrying.');
    } finally {
      setLoading(false);
    }
  }

  function reset() {
    Alert.alert('Reset enrollment?', 'Ask your admin to restart enrollment first. This removes the local device key.', [
      {text: 'Cancel', style: 'cancel'},
      {text: 'Reset', style: 'destructive', onPress: () => {
        device.resetEnrollment().then(() => {
          setEnrolled(false);
          setApi('');
          setConfirmed(false);
          setError('');
        }).catch(() => setError('Could not reset the device. Contact admin.'));
      }},
    ]);
  }

  return (
    <SafeAreaProvider>
      <SafeAreaView style={styles.safeArea}>
        <ScrollView contentContainerStyle={styles.content}>
          {loading ? <ActivityIndicator /> : enrolled ? (
            <>
              <Text accessibilityRole="header">Hello world</Text>
              <Button title="Reset enrollment" onPress={reset} />
              {error !== '' && <Text accessibilityRole="alert">{error}</Text>}
            </>
          ) : (
            <>
              <Text accessibilityRole="header">Enroll this device</Text>
              <Text>Open the trusted backoffice link on another screen and select labor device enrollment.</Text>
              <Text>If your key was lost or the server restarted, ask admin for a new enrollment code.</Text>
              <Button title="Scan QR code" onPress={scan} />
              {api !== '' && (
                <>
                  <Text>API address: {api}</Text>
                  <Text>Only continue if this is the address provided by your administrator.</Text>
                  <Button title={confirmed ? 'Address confirmed' : 'Confirm trusted address'} onPress={() => setConfirmed(true)} />
                  <TextInput
                    accessibilityLabel="Four-digit enrollment code"
                    keyboardType="number-pad"
                    maxLength={4}
                    value={code}
                    onChangeText={setCode}
                    placeholder="Four-digit code"
                    secureTextEntry
                  />
                  <Button title="Enroll" onPress={enroll} />
                </>
              )}
              {error !== '' && <Text accessibilityRole="alert">{error}</Text>}
            </>
          )}
        </ScrollView>
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  safeArea: {flex: 1},
  content: {padding: 24, gap: 16},
});

export default App;
