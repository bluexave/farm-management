import {useEffect, useRef, useState} from 'react';
import {AppState} from 'react-native';
import {captureConfig as config} from './captureConfig';
import {evaluateSamples, isUsable} from './evaluateSamples';
import {requestLocationPermission, startGps} from './locationModule';
import {CaptureResult, GpsSample} from './types';

export type CaptureState =
  | {phase: 'idle'; message: string}
  | Measuring
  | {phase: 'retake'; message: string; keep: CaptureResult | null};

interface Measuring {
  phase: 'measuring';
  hasFix: boolean;
  count: number;
  secondsLeft: number;
  latest: GpsSample | null;
}

export function useCapture(onCaptured: (result: CaptureResult) => void) {
  const [state, setState] = useState<CaptureState>({phase: 'idle', message: ''});
  const cleanup = useRef<(() => void) | null>(null);
  const retakes = useRef(0);
  const run = useRef(0);
  const captured = useRef(onCaptured);
  captured.current = onCaptured;

  function end() {
    run.current++;
    cleanup.current?.();
    cleanup.current = null;
  }

  useEffect(() => end, []);

  function fail(message: string) {
    end();
    setState({phase: 'idle', message});
  }

  async function start() {
    end();
    const id = run.current;
    let samples: GpsSample[] = [];
    let startedAt: number | null = null;
    let fixTimeout: ReturnType<typeof setTimeout> | undefined;
    let windowEnd: ReturnType<typeof setTimeout> | undefined;
    let ticker: ReturnType<typeof setInterval> | undefined;
    let stopGps: (() => void) | undefined;

    const appState = AppState.addEventListener('change', next => {
      // The permission dialog also backgrounds the app, so only cancel once GPS runs.
      if (next === 'background' && stopGps) fail('Measurement cancelled because the app was hidden.');
    });
    cleanup.current = () => {
      clearTimeout(fixTimeout);
      clearTimeout(windowEnd);
      clearInterval(ticker);
      appState.remove();
      stopGps?.();
    };

    const show = () => setState({
      phase: 'measuring',
      hasFix: startedAt !== null,
      count: samples.length,
      secondsLeft: startedAt === null
        ? config.durationMs / 1000
        : Math.max(0, Math.ceil((startedAt + config.durationMs - Date.now()) / 1000)),
      latest: samples[samples.length - 1] ?? null,
    });

    function finish() {
      end();
      const result = evaluateSamples(samples);
      if (result && result.confidence >= config.minConfidence) {
        retakes.current = 0;
        setState({phase: 'idle', message: ''});
        captured.current(result);
        return;
      }
      const canKeep = retakes.current >= config.retakesBeforeKeepLow;
      retakes.current++;
      setState({
        phase: 'retake',
        message: result
          ? `Low confidence (${result.confidence}). Stand still and measure again.`
          : `Not enough good readings (${samples.length} received). Move to open sky and measure again.`,
        keep: canKeep ? result : null,
      });
    }

    show();
    try {
      const granted = await requestLocationPermission();
      if (id !== run.current) return;
      if (!granted) {
        fail('Precise location permission is required. Allow it in the phone settings.');
        return;
      }
      const stop = await startGps(sample => {
        if (id !== run.current) return;
        if (startedAt === null && isUsable(sample)) {
          // Readings from before the first good fix are not part of the measurement.
          samples = [];
          startedAt = Date.now();
          clearTimeout(fixTimeout);
          windowEnd = setTimeout(finish, config.durationMs);
          ticker = setInterval(show, 1000);
        }
        samples = [...samples, sample];
        show();
      }, () => fail('GPS was turned off.'));
      if (id !== run.current) {
        stop();
        return;
      }
      stopGps = stop;
      if (startedAt === null) {
        fixTimeout = setTimeout(() => fail('No good GPS fix. Move to open sky and try again.'), config.fixTimeoutMs);
      }
    } catch (error) {
      if (id === run.current) fail(error instanceof Error ? error.message : 'Could not start GPS.');
    }
  }

  return {
    state,
    start,
    cancel() {
      retakes.current = 0;
      fail('');
    },
    keepLow() {
      if (state.phase !== 'retake' || !state.keep) return;
      retakes.current = 0;
      setState({phase: 'idle', message: ''});
      captured.current(state.keep);
    },
  };
}
