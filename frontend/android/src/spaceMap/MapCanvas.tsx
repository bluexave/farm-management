import React, {useState} from 'react';
import {Pressable, StyleSheet, View} from 'react-native';
import Svg, {Circle, Line, Text as SvgText} from 'react-native-svg';
import {layout, segmentLabel, segments} from './geometry';
import {SpaceMap} from './types';
import {fitViewport, nearestIndex, scaleBarM} from './viewport';

interface Props {
  map: SpaceMap;
  onSelect: (pointId: string) => void;
}

export function MapCanvas({map, onSelect}: Props) {
  const [size, setSize] = useState({width: 0, height: 0});
  const positions = map.points.length ? layout(map).positions : [];
  const {pixelsPerMetre, toScreen} = fitViewport(positions, size.width, size.height, 48);
  const screen = positions.map(toScreen);
  const barM = pixelsPerMetre > 0 ? scaleBarM(pixelsPerMetre, size.width / 3) : 0;

  return (
    <Pressable
      testID="map-canvas"
      style={styles.canvas}
      onLayout={event => setSize(event.nativeEvent.layout)}
      onPress={event => {
        const {locationX: x, locationY: y} = event.nativeEvent;
        const index = nearestIndex(screen, {x, y}, 32);
        if (index !== null) onSelect(map.points[index].id);
      }}>
      <View pointerEvents="none" style={StyleSheet.absoluteFill}>
        <Svg width={size.width} height={size.height}>
          {map.points.map((point, i) => (
            <Circle key={`error-${point.id}`} cx={screen[i].x} cy={screen[i].y}
              r={point.uncertaintyM * pixelsPerMetre} fill="#1e88e5" fillOpacity={0.1} />
          ))}
          {segments(map, positions).map(segment => {
            const a = screen[segment.from];
            const b = screen[segment.to];
            return (
              <React.Fragment key={`${segment.from}-${segment.to}`}>
                <Line x1={a.x} y1={a.y} x2={b.x} y2={b.y} stroke="#333" strokeWidth={2} />
                <SvgText x={(a.x + b.x) / 2} y={(a.y + b.y) / 2 - 4} fontSize={12} fill="#000" textAnchor="middle">
                  {segmentLabel(segment)}
                </SvgText>
              </React.Fragment>
            );
          })}
          {map.points.map((point, i) => (
            <React.Fragment key={point.id}>
              <Circle cx={screen[i].x} cy={screen[i].y} r={7} fill="#1e88e5" />
              <SvgText x={screen[i].x + 10} y={screen[i].y + 16} fontSize={13} fill="#0d47a1">{point.name}</SvgText>
            </React.Fragment>
          ))}
          {barM > 0 && (
            <>
              <Line x1={12} y1={size.height - 12} x2={12 + barM * pixelsPerMetre} y2={size.height - 12}
                stroke="#000" strokeWidth={4} />
              <SvgText x={12} y={size.height - 20} fontSize={12} fill="#000">{`${barM} m`}</SvgText>
              <SvgText x={size.width - 12} y={20} fontSize={14} fill="#000" textAnchor="end">↑ N</SvgText>
            </>
          )}
        </Svg>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  canvas: {flex: 1, minHeight: 200, backgroundColor: '#fff', borderWidth: 1, borderColor: '#999', overflow: 'hidden'},
});
