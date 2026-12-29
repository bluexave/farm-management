import {useSyncExternalStore} from 'react';
import {CaptureResult} from '../location/types';
import {MapPoint, SpaceMap} from './types';

export interface MapState {
  current: SpaceMap;
  saved: SpaceMap[];
}

let nextId = 1;
let mapNumber = 1;
const newMap = (): SpaceMap => ({id: String(nextId++), name: `Map ${mapNumber++}`, points: []});

// Held outside React so it survives screen recreation; lost when the process ends.
let state: MapState = {current: newMap(), saved: []};
const listeners = new Set<() => void>();

function update(next: Partial<MapState>) {
  state = {...state, ...next};
  listeners.forEach(listener => listener());
}

const updateCurrent = (change: Partial<SpaceMap>) => update({current: {...state.current, ...change}});

export const mapStore = {
  get: () => state,
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
  },
  addPoint(reading: CaptureResult) {
    const {points, closure} = state.current;
    if (closure) return;
    const point: MapPoint = {...reading, id: String(nextId++), name: `P${points.length + 1}`, description: ''};
    updateCurrent({points: [...points, point]});
  },
  editPoint(id: string, change: Pick<MapPoint, 'name' | 'description'>) {
    updateCurrent({points: state.current.points.map(p => (p.id === id ? {...p, ...change} : p))});
  },
  close(anchorId: string, closingReading: CaptureResult) {
    updateCurrent({closure: {anchorId, closingReading}});
  },
  /** Removes the closure first, then points. */
  undo() {
    if (state.current.closure) updateCurrent({closure: undefined});
    else updateCurrent({points: state.current.points.slice(0, -1)});
  },
  save() {
    const {current, saved} = state;
    update({saved: [...saved.filter(map => map.id !== current.id), current]});
  },
  open(id: string) {
    const map = state.saved.find(item => item.id === id);
    if (map) update({current: map});
  },
  startNew() {
    update({current: newMap()});
  },
  clear() {
    update({current: newMap(), saved: []});
  },
};

export const useMapState = () => useSyncExternalStore(mapStore.subscribe, mapStore.get);
