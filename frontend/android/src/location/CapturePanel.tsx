import React from 'react';
import {Button, StyleSheet, Text, View} from 'react-native';
import {useCapture} from './useCapture';

interface Props {
  capture: ReturnType<typeof useCapture>;
  disabled: boolean;
}

export function CapturePanel({capture, disabled}: Props) {
  const {state} = capture;
  if (state.phase === 'measuring') {
    const latest = state.latest;
    return (
      <View style={styles.panel}>
        <Text>
          {state.hasFix ? `Stand still: ${state.secondsLeft}s` : 'Waiting for a good GPS fix'}
        </Text>
        <Text>
          Readings {state.count} · accuracy {latest?.accuracyM?.toFixed(1) ?? '?'} m · satellites {latest?.satellites ?? 0}
          {latest?.mocked ? ' · MOCK LOCATION (ignored)' : ''}
        </Text>
        <Button title="Cancel" onPress={capture.cancel} />
      </View>
    );
  }
  if (state.phase === 'retake') {
    return (
      <View style={styles.panel}>
        <Text accessibilityRole="alert">{state.message}</Text>
        <Button title="Measure again" onPress={capture.start} />
        {state.keep && <Button title="Keep as low confidence" onPress={capture.keepLow} />}
        <Button title="Cancel" onPress={capture.cancel} />
      </View>
    );
  }
  return (
    <View style={styles.panel}>
      {state.message !== '' && <Text accessibilityRole="alert">{state.message}</Text>}
      <Button title="Add point" onPress={capture.start} disabled={disabled} />
    </View>
  );
}

const styles = StyleSheet.create({
  panel: {gap: 8},
});
