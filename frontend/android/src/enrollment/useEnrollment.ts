import {useEffect, useState} from 'react';
import {Alert} from 'react-native';
import {workerDevice} from './deviceModules';

export function useEnrollment() {
  const [enrolled, setEnrolled] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    workerDevice.isEnrolled()
      .then(setEnrolled)
      .catch(() => setError('Could not read the device key. Contact admin.'))
      .finally(() => setLoading(false));
  }, []);

  function reset(onReset: () => void) {
    Alert.alert('Reset enrollment?', 'Ask your admin to restart enrollment first. This removes the local device key and any maps.', [
      {text: 'Cancel', style: 'cancel'},
      {text: 'Reset', style: 'destructive', onPress: () => {
        workerDevice.resetEnrollment().then(() => {
          onReset();
          setEnrolled(false);
          setError('');
        }).catch(() => setError('Could not reset the device. Contact admin.'));
      }},
    ]);
  }

  function completed() {
    setError('');
    setEnrolled(true);
  }

  return {enrolled, loading, error, reset, completed};
}
