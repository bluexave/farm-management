import React, {useState} from 'react';
import {ActivityIndicator, Button, ScrollView, StyleSheet, Text, TextInput} from 'react-native';
import {qrScanner} from './deviceModules';
import {enrollDevice} from './enrollDevice';
import {validApiAddress} from './validApiAddress';

interface Props {
  initialError: string;
  onEnrolled: () => void;
}

export function EnrollmentScreen({initialError, onEnrolled}: Props) {
  const [loading, setLoading] = useState(false);
  const [api, setApi] = useState('');
  const [confirmed, setConfirmed] = useState(false);
  const [code, setCode] = useState('');
  const [error, setError] = useState(initialError);

  async function scan() {
    setError('');
    try {
      const scanned = await qrScanner.scan();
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
      const refusal = await enrollDevice(api, code);
      if (refusal) setError(refusal);
      else onEnrolled();
    } catch {
      setError('Enrollment could not be completed. If the code was used, ask admin to restart enrollment before retrying.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <ScrollView contentContainerStyle={styles.content}>
      {loading ? <ActivityIndicator /> : (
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
  );
}

const styles = StyleSheet.create({
  content: {padding: 24, gap: 16},
});
