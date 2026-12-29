import {CaptureResult} from '../location/types';

export interface MapPoint extends CaptureResult {
  id: string;
  name: string;
  description: string;
}

export interface Closure {
  anchorId: string;
  closingReading: CaptureResult;
}

export interface SpaceMap {
  id: string;
  name: string;
  points: MapPoint[]; // in capture order
  closure?: Closure;
}
