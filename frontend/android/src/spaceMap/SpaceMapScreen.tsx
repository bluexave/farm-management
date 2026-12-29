import React, {useState} from 'react';
import {Alert, Button, ScrollView, StyleSheet, Text, View} from 'react-native';
import {CapturePanel} from '../location/CapturePanel';
import {useCapture} from '../location/useCapture';
import {addReading} from './addReading';
import {layout} from './geometry';
import {MapCanvas} from './MapCanvas';
import {PointEditor} from './PointEditor';
import {mapStore, useMapState} from './store';

interface Props {
  error: string;
  onReset: () => void;
}

export function SpaceMapScreen({error, onReset}: Props) {
  const {current, saved} = useMapState();
  const [selected, setSelected] = useState<string | null>(null);
  const capture = useCapture(reading => addReading(reading, () => capture.start()));
  const point = current.points.find(p => p.id === selected);
  const closed = current.closure ? layout(current) : null;
  const busy = capture.state.phase === 'measuring';
  const unsaved = current.points.length > 0 && !saved.includes(current);

  function replaceMap(replace: () => void) {
    const go = () => {
      capture.cancel();
      replace();
    };
    if (!unsaved) go();
    else Alert.alert('Discard unsaved changes?', current.name, [
      {text: 'Keep editing', style: 'cancel'},
      {text: 'Discard', style: 'destructive', onPress: go},
    ]);
  }

  return (
    <View style={styles.screen}>
      <Text accessibilityRole="header">
        {current.name} · {current.points.length} points{unsaved ? ' · unsaved' : ''}
      </Text>
      <Text>Saved maps are lost when the app closes.</Text>
      {closed && (
        <Text>
          Closed. Gap before correction {closed.misclosureM.toFixed(2)} m · largest shift {closed.maxShiftM.toFixed(2)} m
        </Text>
      )}
      <MapCanvas map={current} onSelect={setSelected} />
      <CapturePanel capture={capture} disabled={current.closure !== undefined} />
      <View style={styles.row}>
        <Button title={current.closure ? 'Undo close' : 'Undo point'} disabled={busy || current.points.length === 0}
          onPress={mapStore.undo} />
        <Button title="Save" disabled={!unsaved} onPress={mapStore.save} />
        <Button title="New map" onPress={() => replaceMap(mapStore.startNew)} />
        <Button title="Reset enrollment" onPress={onReset} />
      </View>
      {saved.length > 0 && (
        <ScrollView horizontal style={styles.saved} contentContainerStyle={styles.row}>
          {saved.map(map => (
            <Button key={map.id} title={`Open ${map.name}`} onPress={() => replaceMap(() => mapStore.open(map.id))} />
          ))}
        </ScrollView>
      )}
      {error !== '' && <Text accessibilityRole="alert">{error}</Text>}
      {point && <PointEditor point={point} onClose={() => setSelected(null)} />}
    </View>
  );
}

const styles = StyleSheet.create({
  screen: {flex: 1, padding: 12, gap: 8},
  row: {flexDirection: 'row', flexWrap: 'wrap', gap: 8},
  saved: {flexGrow: 0},
});
