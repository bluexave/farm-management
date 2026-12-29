import React from 'react';
import {ActivityIndicator, StyleSheet} from 'react-native';
import {SafeAreaProvider, SafeAreaView} from 'react-native-safe-area-context';
import {EnrollmentScreen} from './src/enrollment/EnrollmentScreen';
import {useEnrollment} from './src/enrollment/useEnrollment';
import {SpaceMapScreen} from './src/spaceMap/SpaceMapScreen';
import {mapStore} from './src/spaceMap/store';

function App() {
  const {enrolled, loading, error, reset, completed} = useEnrollment();

  return (
    <SafeAreaProvider>
      <SafeAreaView style={styles.safeArea}>
        {loading ? <ActivityIndicator /> : enrolled ? (
          <SpaceMapScreen error={error} onReset={() => reset(mapStore.clear)} />
        ) : (
          <EnrollmentScreen initialError={error} onEnrolled={completed} />
        )}
      </SafeAreaView>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  safeArea: {flex: 1},
});

export default App;
