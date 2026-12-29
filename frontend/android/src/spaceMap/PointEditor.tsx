import React, {useState} from 'react';
import {Button, Modal, ScrollView, StyleSheet, Text, TextInput} from 'react-native';
import {mapStore} from './store';
import {MapPoint} from './types';

interface Props {
  point: MapPoint;
  onClose: () => void;
}

export function PointEditor({point, onClose}: Props) {
  const [name, setName] = useState(point.name);
  const [description, setDescription] = useState(point.description);

  return (
    <Modal onRequestClose={onClose}>
      <ScrollView contentContainerStyle={styles.content}>
        <TextInput accessibilityLabel="Point name" style={styles.input} value={name} onChangeText={setName} />
        <TextInput accessibilityLabel="Point description" style={styles.input} value={description}
          onChangeText={setDescription} placeholder="Description" multiline />
        <Text style={styles.text} selectable>Latitude {point.latitude.toFixed(7)}</Text>
        <Text style={styles.text} selectable>Longitude {point.longitude.toFixed(7)}</Text>
        <Text style={styles.text}>Accuracy {point.uncertaintyM.toFixed(1)} m · confidence {point.confidence}</Text>
        <Text style={styles.text}>
          Readings kept {point.keptCount}/{point.samples.length} · spread {point.spreadM.toFixed(2)} m · drift {point.driftM.toFixed(2)} m
        </Text>
        <Button title="Done" onPress={() => {
          mapStore.editPoint(point.id, {name: name.trim() || point.name, description});
          onClose();
        }} />
        <Button title="Cancel" onPress={onClose} />
      </ScrollView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  content: {padding: 24, gap: 12},
  input: {borderWidth: 1, borderColor: '#999', padding: 8, color: '#000'},
  text: {color: '#000'},
});
